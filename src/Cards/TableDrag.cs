using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// Follows something the player drags with the mouse until it is used or cancelled. It snaps into the window of the
/// creature it would be used on.
/// </summary>
internal abstract class TableDrag
{
    private static readonly Func<NTargetManager, Node?> HoveredNode =
        AccessTools.MethodDelegate<Func<NTargetManager, Node?>>(AccessTools.PropertyGetter(typeof(NTargetManager), "HoveredNode"));
    private static readonly Action<NCreature> Unfocus =
        AccessTools.MethodDelegate<Action<NCreature>>(AccessTools.Method(typeof(NCreature), "OnUnfocus"));

    // The pointer moved from this creature onto its window, so the creature stays the target.
    private NCreature? _kept;
    private bool _isReleasing;

    protected bool IsTargeting { get; }
    protected Control Dragged { get; }

    protected TableDrag(Control dragged, bool isTargeting)
    {
        Dragged = dragged;
        IsTargeting = isTargeting;
        if (isTargeting)
        {
            // The card itself is what the player aims with, so it must not catch the pointer.
            dragged.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            NTargetManager.Instance.GetNode<CanvasItem>("TargetingArrow").Visible = false;
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    protected abstract bool IsActive { get; }

    protected Vector2 Pointer => Dragged.GetViewport().GetMousePosition();

    /// <summary>The creature, player or merchant that the player aims at.</summary>
    public static Node? Target => HoveredNode(NTargetManager.Instance);

    protected static bool HasTarget => Target != null;

    protected static NCreature? Hovered => Target as NCreature;

    /// <summary>The card that has to be paid for, if it is one.</summary>
    protected virtual CardModel? Paying => null;

    /// <summary>The creature that a drag without a choice of targets would be used on right now.</summary>
    protected abstract NCreature? FindOwner();

    /// <summary>Moves what is dragged to the window of a creature, or to the pointer.</summary>
    protected abstract void Hold(NCreature? creature, float delta);

    /// <summary>Returns false once the drag is over.</summary>
    public virtual bool Update(float delta)
    {
        if (!GodotObject.IsInstanceValid(Dragged) || !Dragged.IsInsideTree() || !IsActive
            || (IsTargeting && !NTargetManager.Instance.IsInSelection))
        {
            return false;
        }
        if (_kept != null && !(IsAlive(_kept) && CardSlots.AreaOf(_kept).HasPoint(Pointer)))
        {
            Release();
        }
        NCreature? creature = IsTargeting ? Hovered : FindOwner();
        if (creature != null)
        {
            CardSlots.Open(creature, held: Paying);
        }
        Hold(creature, delta);
        return true;
    }

    public virtual void End()
    {
        Release();
        if (IsTargeting && GodotObject.IsInstanceValid(Dragged))
        {
            Dragged.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Inherited;
        }
    }

    /// <summary>Whether the creature keeps its focus although the pointer left its body.</summary>
    public bool Keeps(NCreature creature)
    {
        if (_isReleasing || !IsTargeting || !Dragged.IsInsideTree() || !IsAlive(creature) || !NTargetManager.Instance.IsInSelection
            || Hovered != creature || !CardSlots.AreaOf(creature).HasPoint(Pointer))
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

    protected static bool IsAlive(NCreature creature) => GodotObject.IsInstanceValid(creature) && creature.IsInsideTree();
}

/// <summary>A card from the hand, from the moment it may be played.</summary>
internal sealed class CardDrag : TableDrag
{
    /// <summary>How large a card is while the player aims with it, also in a window.</summary>
    public const float HeldScale = 0.75f;

    // What vanilla shows a card at that needs no target.
    private const float FreeScale = 1f;

    private static readonly Func<NMouseCardPlay, bool> IsCardInPlayZone =
        AccessTools.MethodDelegate<Func<NMouseCardPlay, bool>>(AccessTools.Method(typeof(NMouseCardPlay), "IsCardInPlayZone"));

    private static readonly Action<NTargetManager, bool> FinishTargeting =
        AccessTools.MethodDelegate<Action<NTargetManager, bool>>(AccessTools.Method(typeof(NTargetManager), "FinishTargeting"));

    // Seconds until the game knows what is under a card that was let go before it began to look for targets.
    private const float LandTime = 0.1f;

    private float _landing;

    private readonly NMouseCardPlay _play;
    private readonly NHandCardHolder _holder;
    private NCreature? _over;
    private Vector2? _position;

    public CardDrag(NMouseCardPlay play, bool isTargeting, bool isLetGo = false) : base(play.Holder, isTargeting)
    {
        _play = play;
        _holder = play.Holder;
        _landing = isLetGo ? LandTime : 0f;
    }

    public override bool Update(float delta)
    {
        if (_landing > 0f && NTargetManager.Instance.IsInSelection)
        {
            _landing -= delta;
            if (HasTarget)
            {
                FinishTargeting(NTargetManager.Instance, false);
            }
        }
        return base.Update(delta);
    }

    public bool IsOf(NCardPlay play) => _play == play;

    /// <summary>Whether a card is so far up that letting go of it plays it.</summary>
    public static bool IsInPlayZone(NMouseCardPlay play) => IsCardInPlayZone(play);

    protected override bool IsActive => GodotObject.IsInstanceValid(_play) && !_play.IsQueuedForDeletion()
        && _play.IsInsideTree() && _holder.CardModel != null;

    protected override CardModel? Paying => _holder.CardModel;

    protected override NCreature? FindOwner() =>
        IsCardInPlayZone(_play) ? CardSlots.CreatureFor(_holder.CardModel!) : null;

    protected override void Hold(NCreature? creature, float delta)
    {
        if (creature != _over)
        {
            _over = creature;
            _holder.SetTargetScale(creature != null
                ? CardSlots.CardScaleOf(creature)
                : Vector2.One * (IsTargeting ? HeldScale : FreeScale));
        }
        if (creature != null)
        {
            CardTilt.Lean(_holder.CardNode, CardSlots.ShearOf(creature));
        }
        // Vanilla moves cards that need no target by itself, see SnapPatch.
        Vector2 position = creature != null ? CardSlots.CardPositionOf(creature) : Pointer;
        if (IsTargeting && position != _position)
        {
            _position = position;
            _holder.SetTargetPosition(position);
        }
    }

    /// <summary>Where a card that follows the pointer should be instead, or null to let it follow.</summary>
    public Vector2? SnapPositionOf(NHandCardHolder holder) =>
        !IsTargeting && holder == _holder && _over != null && IsAlive(_over) ? CardSlots.CardPositionOf(_over) : null;
}

/// <summary>Starts a <see cref="CardDrag"/> when the vanilla mouse play begins to wait for a target.</summary>
[HarmonyPatch(typeof(NMouseCardPlay))]
internal static class CardDragPatches
{
    // Vanilla looks once per frame whether a card is in the play zone, and only then whether the button is still down. A
    // card that is thrown there within a frame would wait for another click, which looks stuck in a window.
    private static NMouseCardPlay? _thrown;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NMouseCardPlay._Input))]
    private static void AfterInput(NMouseCardPlay __instance, InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _thrown = button.IsReleased() && __instance.IsInsideTree() && CardDrag.IsInPlayZone(__instance) ? __instance : null;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch("MultiCreatureTargeting")]
    private static void BeforeMultiCreatureTargeting(NMouseCardPlay __instance, ref TargetMode targetMode)
    {
        if (_thrown == __instance)
        {
            targetMode = TargetMode.ReleaseMouseToTarget;
        }
    }

    // Before vanilla lays a card back into the hand, where its place must not be the one in the window.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardPlay), "Cleanup")]
    private static void BeforeCleanup(NCardPlay __instance)
    {
        if (CardSlots.Drag is CardDrag drag && drag.IsOf(__instance))
        {
            CardSlots.EndDrag();
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("SingleCreatureTargeting")]
    private static void AfterSingleCreatureTargeting(NMouseCardPlay __instance)
    {
        if (__instance.Holder.CardModel != null && NTargetManager.Instance.IsInSelection)
        {
            CardSlots.StartDrag(new CardDrag(__instance, isTargeting: true, isLetGo: _thrown == __instance));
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
        position = (CardSlots.Drag as CardDrag)?.SnapPositionOf(__instance) ?? position;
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

    /// <summary>
    /// Vanilla shrinks the played card next to the button while the player looks at the fight before choosing cards. In
    /// a slot it is not in the way.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatUi), "OnPeekButtonToggled")]
    private static void AfterPeek(NCombatUi __instance, ref Tween? ____playContainerPeekModeTween)
    {
        foreach (Node played in __instance.PlayContainer.GetChildren())
        {
            if (CardSlots.CreatureForPlayed(played as NCard) != null)
            {
                ____playContainerPeekModeTween?.Kill();
                ____playContainerPeekModeTween = null;
                return;
            }
        }
    }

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
