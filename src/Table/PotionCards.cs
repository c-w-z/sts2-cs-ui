using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// Potions as small cards. They are the vanilla potion slots with a card behind the bottle, so clicking one still opens
/// the vanilla menu. They can also be dragged onto a creature like a card from the hand.
/// </summary>
internal static class PotionCards
{
    private const float DragDistance = 16f;

    private static readonly Color VanillaOutline = new(0f, 0f, 0f, 0.501961f);

    private static readonly ConditionalWeakTable<NPotionHolder, Place> Places = new();
    private static NPotionHolder? _pressed;
    private static Vector2 _pressedAt;

    private sealed class Place
    {
        public required SmallCard Card { get; init; }
        public NPotion? Potion { get; set; }
        public bool IsFocused { get; set; }
    }

    public static void SetOnTable(NTopBar bar, bool isOnTable)
    {
        _pressed = null;
        NPotionContainer container = bar.PotionContainer;
        container.GetNode<Control>("PotionBg").Visible = !isOnTable;
        container.GetNode<Control>("PotionErrorBg").Visible = !isOnTable;
        if (!isOnTable)
        {
            foreach (NPotionHolder holder in container.Holders)
            {
                if (Places.TryGetValue(holder, out Place? place) && place.Card.IsShown)
                {
                    PutBack(holder, place);
                }
            }
            container.GetNode<Container>("MarginContainer/PotionHolders").QueueSort();
        }
        bar.LeftContainer.QueueSort();
    }

    public static void Update(NTopBar bar, float delta)
    {
        CloseGap(bar);
        IReadOnlyList<NPotionHolder> holders = bar.PotionContainer.Holders;
        for (int i = 0; i < holders.Count; i++)
        {
            NPotionHolder holder = holders[i];
            Place place = Places.GetValue(holder, Make);
            if (!place.Card.IsShown)
            {
                place.Card.IsShown = true;
                holder.GetNode<CanvasItem>("%EmptyIcon").SelfModulate = Colors.Transparent;
                place.Potion = null;
                place.Card.PrintEmpty();
            }
            if (holder.Potion != place.Potion)
            {
                Fill(holder, place);
            }
            if (place.Potion != null)
            {
                // Vanilla anchors the bottle to the middle of its slot, so it moves whenever the slot becomes a card.
                place.Potion.Position = SmallCard.PrintMiddle - place.Potion.Size / 2f;
            }
            if (CardSlots.Drag is PotionDrag drag && drag.Holder == holder)
            {
                continue;
            }
            bool isMenuOpen = holder.GetChildren().Any(child => child is NPotionPopup { IsMarkedForRemoval: false });
            place.Card.IsHeld = (place.IsFocused && place.Potion != null) || isMenuOpen;
            place.Card.Lie(FarSide.PlaceOfBelonging(1 + i), 1f, delta);
        }
        StartDragging();
    }

    public static bool IsOnTable(NPotionHolder holder) =>
        FarSide.IsOnTable && Places.TryGetValue(holder, out Place? place) && place.Card.IsShown;

    public static SmallCard CardOf(NPotionHolder holder) => Places.GetValue(holder, Make).Card;

    private static Place Make(NPotionHolder holder)
    {
        Font font = holder.GetParent().GetOwner().GetNode<Label>("%GoldLabel").GetThemeFont("font");
        Place place = new() { Card = new SmallCard(holder, font) };
        holder.Focused += _ => place.IsFocused = true;
        holder.Unfocused += _ => place.IsFocused = false;
        holder.MousePressed += input =>
        {
            if (FarSide.IsOnTable && NMapScreen.Instance is not { IsOpen: true }
                && input is InputEventMouseButton { ButtonIndex: MouseButton.Left })
            {
                _pressed = holder;
                _pressedAt = holder.GetViewport().GetMousePosition();
            }
        };
        return place;
    }

    private static void Fill(NPotionHolder holder, Place place)
    {
        place.Potion = holder.Potion;
        if (place.Potion is not { } potion)
        {
            place.Card.PrintEmpty();
            return;
        }
        Color color = MainColor.Of(potion.Model.LargeImage);
        place.Card.Print(potion.Model.Title.GetFormattedText(), color, SmallCard.Pattern.Bands);
        potion.Image.Material = SmallCard.IconPrint(color);
        potion.Outline.Modulate = Skin.Ink;
    }

    private static void PutBack(NPotionHolder holder, Place place)
    {
        place.Card.IsShown = false;
        holder.Scale = Vector2.One;
        holder.Size = holder.CustomMinimumSize;
        holder.PivotOffset = holder.Size / 2f;
        Layers.Return(holder);
        holder.GetNode<CanvasItem>("%EmptyIcon").SelfModulate = Colors.White;
        if (holder.Potion is { } potion)
        {
            potion.Position = (holder.Size - potion.Size) / 2f;
            potion.Image.Material = null;
            potion.Outline.Modulate = VanillaOutline;
        }
        place.Potion = null;
    }

    /// <summary>Moves the rest of the bar to where the potions were.</summary>
    private static void CloseGap(NTopBar bar)
    {
        Control potions = bar.PotionContainer.GetParent<Control>();
        float left = potions.Position.X;
        float separation = bar.LeftContainer.GetThemeConstant("separation");
        for (int i = potions.GetIndex() + 1; i < bar.LeftContainer.GetChildCount(); i++)
        {
            if (bar.LeftContainer.GetChild(i) is Control { Visible: true } part)
            {
                part.Position = part.Position with { X = left };
                left += part.Size.X + separation;
            }
        }
    }

    private static void StartDragging()
    {
        if (_pressed == null)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_pressed) || !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _pressed = null;
            return;
        }
        if (_pressed.GetViewport().GetMousePosition().DistanceTo(_pressedAt) < DragDistance)
        {
            return;
        }
        if (_pressed.Potion != null && CanUse(_pressed.Potion.Model) && !NTargetManager.Instance.IsInSelection)
        {
            PotionDrag.Start(_pressed);
        }
        _pressed = null;
    }

    /// <summary>The conditions under which the vanilla menu lets the player use a potion.</summary>
    private static bool CanUse(PotionModel potion)
    {
        Creature creature = potion.Owner.Creature;
        bool isMyTurn = CombatManager.Instance.IsInProgress && creature.CombatState?.CurrentSide == creature.Side
            && creature.IsAlive && !CombatManager.Instance.PlayerActionsDisabled
            && NPlayerHand.Instance is not { IsInCardSelection: true };
        return !potion.IsQueued && !creature.IsDead && !potion.Owner.RunState.IsGameOver
            && potion.Owner.CanUseOrRemovePotions && !RunManager.Instance.IsPotionUseLocked
            && NPotionPopup.CanEnableUseButton(potion.Usage, isMyTurn, potion.PassesCustomUsabilityCheck);
    }
}

/// <summary>
/// A potion on its way from the far side of the table to a target. It is dragged there, or follows the pointer after the
/// player chose to throw it in the vanilla menu.
/// </summary>
internal sealed class PotionDrag : TableDrag
{
    // Potions fill the slot of a window like a card.
    private const float SlotScale = 1.36f;

    // How far below the cards on the far side a potion has to be let go to be used.
    private const float UseMargin = 30f;

    private readonly PotionModel _potion;
    private bool _wasPressed;
    private bool _isCancelled;

    public NPotionHolder Holder { get; }

    /// <summary>Vanilla starts targeting for a click. A drag ends when the button is let go.</summary>
    public static bool IsStarting { get; private set; }

    private PotionDrag(NPotionHolder holder, bool isTargeting) : base(holder, isTargeting)
    {
        Holder = holder;
        _potion = holder.Potion!.Model;
        _wasPressed = Input.IsMouseButtonPressed(MouseButton.Left);
        // Vanilla would open its menu when the button is let go over the potion.
        holder.MouseFilter = Control.MouseFilterEnum.Ignore;
        Layers.Put(holder, Layers.Held);
        NHoverTipSet.Remove(holder);
        // The menu belongs to the potion and would fly along while it fades.
        foreach (NPotionPopup menu in holder.GetChildren().OfType<NPotionPopup>())
        {
            menu.Visible = false;
        }
    }

    public static void Start(NPotionHolder holder)
    {
        PotionModel potion = holder.Potion!.Model;
        if (potion.TargetType is TargetType.AnyEnemy or TargetType.TargetedNoCreature || potion.CanThrowAtAlly())
        {
            IsStarting = true;
            // Begins to wait for a target, which calls FollowPointer.
            TaskHelper.RunSafely(Use(holder, potion));
            IsStarting = false;
        }
        else
        {
            CardSlots.StartDrag(new PotionDrag(holder, isTargeting: false));
        }
    }

    /// <summary>Takes the place of the vanilla arrow.</summary>
    public static void FollowPointer(NPotionHolder holder) =>
        CardSlots.StartDrag(new PotionDrag(holder, isTargeting: true));

    /// <summary>What the button in the vanilla menu does.</summary>
    private static async Task Use(NPotionHolder holder, PotionModel potion)
    {
        potion.BeforeUse += holder.DisableUntilPotionRemoved;
        try
        {
            await holder.UsePotion();
        }
        finally
        {
            potion.BeforeUse -= holder.DisableUntilPotionRemoved;
        }
    }

    protected override bool IsActive => !_isCancelled && FarSide.IsOnTable && Holder.Potion?.Model == _potion;

    private bool IsOverTable => Pointer.Y > FarSide.Bottom + UseMargin;

    protected override NCreature? FindOwner() =>
        IsOverTable && _potion.TargetType is TargetType.Self or TargetType.None or TargetType.AnyPlayer
            ? NCombatRoom.Instance?.GetCreatureNode(_potion.Owner.Creature)
            : null;

    public override bool Update(float delta)
    {
        if (!base.Update(delta))
        {
            return false;
        }
        bool isPressed = Input.IsMouseButtonPressed(MouseButton.Left);
        if (IsTargeting)
        {
            // Letting go over the far side puts the potion back. Elsewhere it keeps following the pointer, like a card.
            if (_wasPressed && !isPressed && !HasTarget && !IsOverTable)
            {
                NTargetManager.Instance.CancelTargeting();
            }
            _wasPressed = isPressed;
            return true;
        }
        if (Input.IsMouseButtonPressed(MouseButton.Right))
        {
            _isCancelled = true;
        }
        else if (!isPressed)
        {
            if (IsOverTable)
            {
                TaskHelper.RunSafely(Use(Holder, _potion));
            }
            return false;
        }
        return true;
    }

    protected override void Hold(NCreature? creature, float delta)
    {
        SmallCard card = PotionCards.CardOf(Holder);
        if (creature != null)
        {
            card.Carry(
                CardSlots.CardPositionOf(creature),
                CardSlots.LyingInWindow(creature, SlotScale),
                CardSlots.ShearOf(creature),
                delta);
        }
        else
        {
            card.Carry(Pointer, Vector2.One * SmallCard.LiftedScale, 0f, delta);
        }
    }

    public override void End()
    {
        base.End();
        if (GodotObject.IsInstanceValid(Holder))
        {
            Holder.MouseFilter = Control.MouseFilterEnum.Stop;
        }
    }
}

[HarmonyPatch]
internal static class PotionPatches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTargetManager), nameof(NTargetManager.StartTargeting), typeof(TargetType), typeof(Vector2),
        typeof(TargetMode), typeof(System.Func<bool>), typeof(System.Func<Node, bool>))]
    private static void BeforeStartTargeting(ref TargetMode startingMode)
    {
        if (PotionDrag.IsStarting)
        {
            startingMode = TargetMode.ReleaseMouseToTarget;
        }
    }

    // Runs when the vanilla method begins to wait for a target, or is done because the potion needs none.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionHolder), nameof(NPotionHolder.UsePotion))]
    private static void AfterUsePotion(NPotionHolder __instance)
    {
        if (PotionCards.IsOnTable(__instance) && NTargetManager.Instance.IsInSelection
            && NControllerManager.Instance is not { IsUsingDirectionalNavigation: true })
        {
            PotionDrag.FollowPointer(__instance);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionHolder), "HoverTipPosition", MethodType.Getter)]
    private static void AfterGetTipPosition(NPotionHolder __instance, ref Vector2 __result)
    {
        if (PotionCards.IsOnTable(__instance))
        {
            __result = PotionCards.CardOf(__instance).BelowHeld;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionPopup), nameof(NPotionPopup._Ready))]
    private static void AfterPopupReady(NPotionPopup __instance, NPotionHolder ____holder, Control ____hoverTipBounds)
    {
        if (PotionCards.IsOnTable(____holder))
        {
            __instance.GlobalPosition =
                PotionCards.CardOf(____holder).BelowHeld - new Vector2(0f, PotionMenu.ArrowHeight);
            // The tips were placed next to where the menu was, and vanilla blocks new ones while it is open.
            NHoverTipSet.Remove(____hoverTipBounds);
            NHoverTipSet.shouldBlockHoverTips = false;
            Vector2 side = ____hoverTipBounds.GetGlobalTransform() * new Vector2(____hoverTipBounds.Size.X, 0f);
            NHoverTipSet.CreateAndShow(____hoverTipBounds, ____holder.Potion!.Model.HoverTips)?.SetGlobalPosition(side);
            NHoverTipSet.shouldBlockHoverTips = true;
        }
    }
}
