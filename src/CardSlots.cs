using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// Creatures act like Cultist Simulator verbs: a slot opens next to the one a card is about to be played on, and the
/// card rests there while it resolves. Only the looks change; the vanilla code still decides what is targeted and played.
/// </summary>
internal static class CardSlots
{
    private const float WindowScale = 1f;
    private const float CardScale = 0.58f * WindowScale;

    private const float Gap = 14f;

    // Windows stay below the relics.
    private const float TopMargin = 196f;

    // How far intent icons reach above their container.
    private const float IntentHeight = 44f;

    // Seconds a slot stays open without a card, which covers the time between letting go of a card and it resolving.
    private const double Linger = 0.25;
    private const float OpenSpeed = 7f;

    // Match card_slot.gdshader. Measured on the window, before the table's angle flattens it.
    private static readonly Vector2 WindowSize = new Vector2(206f, 320f) * WindowScale;
    private const float CardOffset = 18f * WindowScale;
    private static readonly Rect2 TitleRect = new(-66f, -156f, 158f, 34f);

    // Room for the shadow, the corner tile and the lean of the window.
    private static readonly Vector2 WindowMargin = new(60f, 36f);

    private static readonly Color TitleColor = new("9fdfe2");
    private static readonly StringName CenterParameter = "center";

    private static readonly List<Slot> Slots = new();
    private static CardDrag? _drag;

    private sealed class Slot
    {
        public required NCreature Creature { get; init; }
        public required ColorRect Panel { get; init; }
        public required Label Title { get; init; }
        public NCard? Card { get; set; }
        public double TimeLeft { get; set; }
        public float Openness { get; set; }
    }

    /// <summary>The creature whose slot a card belongs in. Null for cards without a single place, such as area attacks.</summary>
    public static NCreature? CreatureFor(CardModel card)
    {
        Creature? creature = card.TargetType switch
        {
            TargetType.AnyEnemy or TargetType.AnyAlly or TargetType.AnyPlayer => card.CurrentTarget,
            TargetType.Self or TargetType.None => card.Owner.Creature,
            TargetType.Osty => card.Owner.Osty,
            _ => null,
        };
        return creature == null ? null : NCombatRoom.Instance?.GetCreatureNode(creature);
    }

    /// <summary>The slot of a card that is being played, or null when it keeps its vanilla place.</summary>
    public static NCreature? CreatureForPlayed(NCard? card) =>
        card?.Model is { Pile.Type: PileType.Play } model && CombatManager.Instance.IsInProgress && LocalContext.IsMine(model)
            ? CreatureFor(model)
            : null;

    /// <summary>
    /// The slot of an enemy opens above its intents, where it hides no neighbor. The slots of tall enemies and of the
    /// player's side open next to them instead, towards the middle of the screen.
    /// </summary>
    public static Vector2 CenterOf(NCreature creature)
    {
        Rect2 body = creature.Hitbox.GetGlobalRect();
        float center = body.GetCenter().X;
        float width = creature.GetViewportRect().Size.X;

        float top = Mathf.Min(body.Position.Y, creature.IntentContainer.GlobalPosition.Y - IntentHeight);
        Vector2 half = HalfSizeAt(creature, top);
        if (creature.Entity.Side == CombatSide.Enemy && top - half.Y * 2f >= TopMargin)
        {
            return new Vector2(Mathf.Clamp(center, half.X + Gap, width - half.X - Gap), top - half.Y);
        }
        half = HalfSizeAt(creature, creature.GlobalPosition.Y);
        return new Vector2(
            center > width / 2f ? body.Position.X - Gap - half.X : body.End.X + Gap + half.X,
            Mathf.Max(creature.GlobalPosition.Y - half.Y, TopMargin + half.Y));
    }

    private static Vector2 HalfSizeAt(NCreature creature, float y) =>
        WindowSize / 2f * TableView.Lying(1f, TableView.ToStage(creature, new Vector2(0f, y)).Y);

    /// <summary>Where the card lies in the window.</summary>
    public static Vector2 CardPositionOf(NCreature creature)
    {
        Vector2 center = CenterOf(creature);
        Vector2 stage = TableView.ToStage(creature, center);
        float down = CardOffset * TableView.FlatnessAt(stage.Y);
        return center + new Vector2(TableView.ShearAt(stage) * down, down);
    }

    public static Vector2 CardScaleOf(NCreature creature) =>
        TableView.Lying(CardScale, TableView.ToStage(creature, CenterOf(creature)).Y);

    public static float ShearOf(NCreature creature) =>
        TableView.ShearAt(TableView.ToStage(creature, CenterOf(creature)));

    /// <summary>The slot, the creature and everything between them.</summary>
    public static Rect2 AreaOf(NCreature creature)
    {
        Vector2 center = CenterOf(creature);
        Vector2 half = HalfSizeAt(creature, center.Y);
        return new Rect2(center - half, half * 2f).Merge(creature.Hitbox.GetGlobalRect());
    }

    public static void StartDrag(CardDrag drag)
    {
        _drag?.End();
        _drag = drag;
    }

    public static CardDrag? Drag => _drag;

    /// <summary>Opens a slot, or keeps it open. Closes by itself soon after the last call.</summary>
    public static void Open(NCreature creature, NCard? card = null)
    {
        Slot? slot = Slots.Find(s => s.Creature == creature);
        if (slot == null)
        {
            slot = Create(creature);
            Slots.Add(slot);
        }
        slot.Card = card ?? slot.Card;
        slot.TimeLeft = Linger;
    }

    private static Slot Create(NCreature creature)
    {
        Vector2 size = WindowSize + WindowMargin * 2f;
        ShaderMaterial material = new() { Shader = Skin.CardSlot };
        material.SetShaderParameter("size", size);
        material.SetShaderParameter("flat_color", CreatureBases.ColorOf(creature));
        ColorRect panel = new()
        {
            Name = "CsUiSlot",
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = size,
            PivotOffset = size / 2f,
            Modulate = Colors.Transparent,
        };

        Label title = new()
        {
            Text = creature.Entity.Name,
            Size = TitleRect.Size,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        title.AddThemeFontOverride("font", creature.GetNode<Label>("%HealthBar/%NameplateLabel").GetThemeFont("font"));
        title.AddThemeFontSizeOverride("font_size", 21);
        title.AddThemeColorOverride("font_color", TitleColor);
        panel.AddChild(title);

        Control layer = NCombatRoom.Instance!.CombatVfxContainer;
        layer.AddChild(panel);
        layer.MoveChild(panel, 0);
        return new Slot { Creature = creature, Panel = panel, Title = title };
    }

    /// <summary>Forgets everything when the combat UI goes away.</summary>
    public static void Clear()
    {
        _drag = null;
        Slots.Clear();
    }

    public static void Update(float delta)
    {
        if (_drag != null && !_drag.Update())
        {
            _drag.End();
            _drag = null;
        }

        Node? played = NCombatRoom.Instance?.Ui.PlayContainer;
        for (int i = Slots.Count - 1; i >= 0; i--)
        {
            Slot slot = Slots[i];
            if (!GodotObject.IsInstanceValid(slot.Panel))
            {
                Slots.RemoveAt(i);
                continue;
            }
            if (GodotObject.IsInstanceValid(slot.Card) && played != null && slot.Card!.GetParent() == played)
            {
                slot.TimeLeft = Linger;
            }
            else
            {
                slot.Card = null;
                slot.TimeLeft -= delta;
            }
            slot.Openness = Mathf.MoveToward(slot.Openness, slot.TimeLeft > 0 ? 1f : 0f, delta * OpenSpeed);
            if (slot.Openness <= 0f && slot.TimeLeft <= 0)
            {
                slot.Panel.QueueFree();
                Slots.RemoveAt(i);
                continue;
            }
            Draw(slot);
        }
    }

    private static void Draw(Slot slot)
    {
        float eased = 1f - Mathf.Pow(1f - slot.Openness, 3f);
        slot.Panel.Modulate = new Color(1f, 1f, 1f, eased);
        slot.Panel.Scale = Vector2.One * Mathf.Lerp(0.8f, 1f, eased);
        // A creature that dies leaves its slot where it was.
        if (!GodotObject.IsInstanceValid(slot.Creature) || !slot.Creature.IsInsideTree())
        {
            return;
        }
        Vector2 center = CenterOf(slot.Creature);
        Vector2 stage = TableView.ToStage(slot.Creature, center);
        slot.Panel.GlobalPosition = center - slot.Panel.Size / 2f * slot.Panel.Scale;
        ((ShaderMaterial)slot.Panel.Material).SetShaderParameter(CenterParameter, stage);
        slot.Title.Scale = TableView.Lying(WindowScale, stage.Y);
        slot.Title.Position = slot.Panel.Size / 2f + TitleRect.Position * slot.Title.Scale;
        float shear = TableView.ShearAt(stage);
        TableView.Shear(slot.Title, shear, -TitleRect.Position.Y);
        CardTilt.Lean(slot.Card, shear);
    }
}

/// <summary>Follows one mouse drag from the moment the card may be played until it is played or cancelled.</summary>
internal sealed class CardDrag
{
    private const float HeldScale = 0.75f;

    // What vanilla shows a card at that needs no target.
    private const float FreeScale = 1f;

    private static readonly Func<NTargetManager, Node?> HoveredNode =
        AccessTools.MethodDelegate<Func<NTargetManager, Node?>>(AccessTools.PropertyGetter(typeof(NTargetManager), "HoveredNode"));
    private static readonly Func<NMouseCardPlay, bool> IsCardInPlayZone =
        AccessTools.MethodDelegate<Func<NMouseCardPlay, bool>>(AccessTools.Method(typeof(NMouseCardPlay), "IsCardInPlayZone"));
    private static readonly Action<NCreature> Unfocus =
        AccessTools.MethodDelegate<Action<NCreature>>(AccessTools.Method(typeof(NCreature), "OnUnfocus"));

    private readonly NHandCardHolder _holder;
    private readonly bool _isTargeting;
    private NCreature? _over;
    private Vector2? _position;

    // The creature whose slot holds the card while the pointer moves freely.
    private NCreature? _snapped;

    // The pointer moved from this creature onto its slot, so the creature stays the target.
    private NCreature? _kept;
    private bool _isReleasing;

    public NMouseCardPlay Play { get; }

    public CardDrag(NMouseCardPlay play, bool isTargeting)
    {
        Play = play;
        _holder = play.Holder;
        _isTargeting = isTargeting;
        if (isTargeting)
        {
            // The card itself is what the player aims with, so it must not catch the pointer.
            _holder.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            NTargetManager.Instance.GetNode<CanvasItem>("TargetingArrow").Visible = false;
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    /// <summary>Returns false once the drag is over.</summary>
    public bool Update()
    {
        if (!GodotObject.IsInstanceValid(Play) || Play.IsQueuedForDeletion() || !Play.IsInsideTree()
            || !GodotObject.IsInstanceValid(_holder) || _holder.CardModel == null)
        {
            return false;
        }
        if (!_isTargeting)
        {
            NCreature? owner = IsCardInPlayZone(Play) ? CardSlots.CreatureFor(_holder.CardModel) : null;
            if (owner != _snapped)
            {
                _snapped = owner;
                _holder.SetTargetScale(owner != null ? CardSlots.CardScaleOf(owner) : Vector2.One * FreeScale);
            }
            if (owner != null)
            {
                CardSlots.Open(owner);
                CardTilt.Lean(_holder.CardNode, CardSlots.ShearOf(owner));
            }
            return true;
        }
        if (!NTargetManager.Instance.IsInSelection)
        {
            return false;
        }

        Vector2 pointer = Play.GetViewport().GetMousePosition();
        if (_kept != null && !(IsAlive(_kept) && CardSlots.AreaOf(_kept).HasPoint(pointer)))
        {
            Release();
        }

        NCreature? creature = HoveredNode(NTargetManager.Instance) as NCreature;
        if (creature != null)
        {
            CardSlots.Open(creature);
            CardTilt.Lean(_holder.CardNode, CardSlots.ShearOf(creature));
        }
        Vector2 position = creature != null ? CardSlots.CardPositionOf(creature) : pointer;
        if (position != _position)
        {
            _position = position;
            _holder.SetTargetPosition(position);
        }
        if (creature != _over)
        {
            _over = creature;
            _holder.SetTargetScale(creature != null ? CardSlots.CardScaleOf(creature) : Vector2.One * HeldScale);
        }
        return true;
    }

    public void End()
    {
        Release();
        if (_isTargeting && GodotObject.IsInstanceValid(_holder))
        {
            _holder.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Inherited;
        }
    }

    /// <summary>Where a card that follows the pointer should be instead, or null to let it follow.</summary>
    public Vector2? SnapPositionOf(NHandCardHolder holder) =>
        holder == _holder && _snapped != null && IsAlive(_snapped) ? CardSlots.CardPositionOf(_snapped) : null;

    /// <summary>Whether the creature keeps its focus although the pointer left its body.</summary>
    public bool Keeps(NCreature creature)
    {
        if (_isReleasing || !_isTargeting || !IsAlive(creature) || !NTargetManager.Instance.IsInSelection
            || HoveredNode(NTargetManager.Instance) != creature
            || !CardSlots.AreaOf(creature).HasPoint(Play.GetViewport().GetMousePosition()))
        {
            return false;
        }
        _kept = creature;
        return true;
    }

    public void OnFocus(NCreature creature)
    {
        if (_kept == creature)
        {
            _kept = null;
        }
        else
        {
            Release();
        }
    }

    private void Release()
    {
        NCreature? creature = _kept;
        _kept = null;
        if (creature == null || !IsAlive(creature))
        {
            return;
        }
        _isReleasing = true;
        Unfocus(creature);
        _isReleasing = false;
    }

    private static bool IsAlive(NCreature creature) => GodotObject.IsInstanceValid(creature) && creature.IsInsideTree();
}

/// <summary>Starts a <see cref="CardDrag"/> when the vanilla mouse play begins to wait for a target.</summary>
[HarmonyPatch(typeof(NMouseCardPlay))]
internal static class CardDragPatches
{
    [HarmonyPostfix]
    [HarmonyPatch("SingleCreatureTargeting")]
    private static void AfterSingleCreatureTargeting(NMouseCardPlay __instance)
    {
        if (__instance.Holder.CardModel != null && NTargetManager.Instance.IsInSelection)
        {
            CardSlots.StartDrag(new CardDrag(__instance, isTargeting: true));
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("MultiCreatureTargeting")]
    private static void AfterMultiCreatureTargeting(NMouseCardPlay __instance)
    {
        if (__instance.IsInsideTree() && !__instance.IsQueuedForDeletion())
        {
            CardSlots.StartDrag(new CardDrag(__instance, isTargeting: false));
        }
    }
}

/// <summary>Vanilla moves a card without a target to the pointer in every frame. Cards for a creature go to its slot.</summary>
[HarmonyPatch(typeof(NHandCardHolder), nameof(NHandCardHolder.SetTargetPosition))]
internal static class SnapPatch
{
    private static void Prefix(NHandCardHolder __instance, ref Vector2 position) =>
        position = CardSlots.Drag?.SnapPositionOf(__instance) ?? position;
}

/// <summary>Keeps a creature targeted while the pointer is on its slot.</summary>
[HarmonyPatch(typeof(NCreature))]
internal static class CreatureFocusPatches
{
    [HarmonyPrefix]
    [HarmonyPatch("OnFocus")]
    private static void BeforeFocus(NCreature __instance) => CardSlots.Drag?.OnFocus(__instance);

    [HarmonyPrefix]
    [HarmonyPatch("OnUnfocus")]
    private static bool BeforeUnfocus(NCreature __instance) => CardSlots.Drag?.Keeps(__instance) != true;
}

/// <summary>Sends played cards to a slot instead of the middle of the screen.</summary>
[HarmonyPatch]
internal static class PlayedCardPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PileTypeExtensions), nameof(PileTypeExtensions.GetTargetPosition))]
    private static void AfterGetTargetPosition(PileType pileType, NCard? node, ref Vector2 __result)
    {
        if (pileType == PileType.Play && CardSlots.CreatureForPlayed(node) is { } creature)
        {
            __result = CardSlots.CardPositionOf(creature) - node!.Size * 0.5f;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CardPileCmd), "AppendPileLerpTween")]
    private static void AfterAppendPileLerpTween(Tween? tween, NCard cardNode, PileType typePile)
    {
        if (typePile == PileType.Play)
        {
            RestInSlot(tween, cardNode);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCard), nameof(NCard.AnimCardToPlayPile))]
    private static void AfterAnimCardToPlayPile(NCard __instance) => RestInSlot(__instance.PlayPileTween, __instance);

    private static void RestInSlot(Tween? tween, NCard card)
    {
        if (CardSlots.CreatureForPlayed(card) is not { } creature)
        {
            return;
        }
        CardSlots.Open(creature, card);
        // Added after the vanilla scale step of the same length, so this one wins.
        tween?.Parallel().TweenProperty(card, "scale", CardSlots.CardScaleOf(creature), 0.25)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }
}
