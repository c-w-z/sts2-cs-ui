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
    public const float CardScale = 0.62f;

    private const float Gap = 6f;
    private const float TopMargin = 90f;

    // How far intent icons reach above their container.
    private const float IntentHeight = 44f;

    // Seconds a slot stays open without a card, which covers the time between letting go of a card and it resolving.
    private const double Linger = 0.25;
    private const float OpenSpeed = 7f;

    // Includes the margin the shader needs for the glow.
    private static readonly Vector2 PanelSize = new(236f, 328f);

    private static readonly List<Slot> Slots = new();
    private static CardDrag? _drag;
    private static SceneTree? _tree;

    private sealed class Slot
    {
        public required NCreature Creature { get; init; }
        public required ColorRect Panel { get; init; }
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
        Vector2 half = PanelSize / 2f;
        float center = body.GetCenter().X;
        float width = creature.GetViewportRect().Size.X;

        float top = Mathf.Min(body.Position.Y, creature.IntentContainer.GlobalPosition.Y - IntentHeight);
        if (creature.Entity.Side == CombatSide.Enemy && top - PanelSize.Y >= TopMargin)
        {
            return new Vector2(Mathf.Clamp(center, half.X, width - half.X), top - half.Y);
        }
        return new Vector2(
            center > width / 2f ? body.Position.X - Gap - half.X : body.End.X + Gap + half.X,
            Mathf.Max(creature.GlobalPosition.Y - half.Y, TopMargin + half.Y));
    }

    /// <summary>The slot, the creature and everything between them.</summary>
    public static Rect2 AreaOf(NCreature creature) =>
        new Rect2(CenterOf(creature) - PanelSize / 2f, PanelSize).Merge(creature.Hitbox.GetGlobalRect());

    public static void StartDrag(CardDrag drag)
    {
        _drag?.End();
        _drag = drag;
        StartUpdates(drag.Play);
    }

    public static CardDrag? Drag => _drag;

    /// <summary>Opens a slot, or keeps it open. Closes by itself soon after the last call.</summary>
    public static void Open(NCreature creature, NCard? card = null)
    {
        Slot? slot = Slots.Find(s => s.Creature == creature);
        if (slot == null)
        {
            ColorRect panel = new()
            {
                Material = Skin.CardSlot,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = PanelSize,
                PivotOffset = PanelSize / 2f,
                Modulate = Colors.Transparent,
            };
            Control layer = NCombatRoom.Instance!.CombatVfxContainer;
            layer.AddChild(panel);
            layer.MoveChild(panel, 0);
            slot = new Slot { Creature = creature, Panel = panel };
            Slots.Add(slot);
        }
        slot.Card = card ?? slot.Card;
        slot.TimeLeft = Linger;
        StartUpdates(creature);
    }

    private static void StartUpdates(Node node)
    {
        if (_tree == null)
        {
            _tree = node.GetTree();
            _tree.ProcessFrame += Update;
        }
    }

    private static void Update()
    {
        if (_drag != null && !_drag.Update())
        {
            _drag.End();
            _drag = null;
        }

        double delta = _tree!.Root.GetProcessDeltaTime();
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
            slot.Openness = Mathf.MoveToward(slot.Openness, slot.TimeLeft > 0 ? 1f : 0f, (float)delta * OpenSpeed);
            if (slot.Openness <= 0f && slot.TimeLeft <= 0)
            {
                slot.Panel.QueueFree();
                Slots.RemoveAt(i);
                continue;
            }
            float eased = 1f - Mathf.Pow(1f - slot.Openness, 3f);
            slot.Panel.Modulate = new Color(1f, 1f, 1f, eased);
            slot.Panel.Scale = Vector2.One * Mathf.Lerp(0.8f, 1f, eased);
            // A creature that dies leaves its slot where it was.
            if (GodotObject.IsInstanceValid(slot.Creature) && slot.Creature.IsInsideTree())
            {
                slot.Panel.GlobalPosition = CenterOf(slot.Creature) - PanelSize / 2f * slot.Panel.Scale;
            }
        }

        if (_drag == null && Slots.Count == 0)
        {
            _tree.ProcessFrame -= Update;
            _tree = null;
        }
    }
}

/// <summary>Follows one mouse drag from the moment the card may be played until it is played or cancelled.</summary>
internal sealed class CardDrag
{
    private const float HeldScale = 0.75f;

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
            if (IsCardInPlayZone(Play) && CardSlots.CreatureFor(_holder.CardModel) is { } owner)
            {
                CardSlots.Open(owner);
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
        }
        Vector2 position = creature != null ? CardSlots.CenterOf(creature) : pointer;
        if (position != _position)
        {
            _position = position;
            _holder.SetTargetPosition(position);
        }
        if (creature != _over)
        {
            _over = creature;
            _holder.SetTargetScale(Vector2.One * (creature != null ? CardSlots.CardScale : HeldScale));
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
            __result = CardSlots.CenterOf(creature) - node!.Size * 0.5f;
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
        tween?.Parallel().TweenProperty(card, "scale", Vector2.One * CardSlots.CardScale, 0.25)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }
}
