using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace CsUi;

/// <summary>
/// Opens and closes the screens that lay cards on the table: the deck, the piles, and everything where the player
/// chooses cards. Where the table of the run is on the screen, the cards lie on its right half, and it slides there and
/// back.
/// </summary>
[HarmonyPatch]
internal static class CardSpread
{
    // The cards are gone from the screen before the table is all the way back.
    private const float GoneAt = 60f;

    // The pointer finds the cards when the table has almost stopped.
    private const float ArrivedAt = TablePan.Station - 20f;

    private static readonly Action<NCardHolder, bool> ShowHover = AccessTools.MethodDelegate<Action<NCardHolder, bool>>(
        AccessTools.Method(typeof(NCardHolder), "DoCardHoverEffects"));
    private static readonly AccessTools.FieldRef<NCardPileScreen, string[]> CloseHotkeys =
        AccessTools.FieldRefAccess<NCardPileScreen, string[]>("_closeHotkeys");

    // The last one is on the screen. The player can look at the deck while choosing cards.
    private static readonly List<LaidCards> Open = new();
    private static LaidCards? _leaving;

    private static LaidCards? Current => Open.Count > 0 ? Open[^1] : null;

    /// <summary>Whether cards on the right half are on the screen, and not covered by the map.</summary>
    public static bool IsOpen => Current is { IsSliding: true, IsAlive: true, Screen.Visible: true };

    /// <summary>Whether the player looks at the fight before choosing cards.</summary>
    public static bool IsPeeking => IsOpen && Current!.IsPeeking;

    /// <summary>Whether cards lie on the right half, even if the table is already sliding back.</summary>
    public static bool IsShown => IsOpen || _leaving != null;

    /// <summary>Call this at the end of the _Ready of a screen with a grid, or before it fills the grid.</summary>
    public static Spread Lay(Control screen)
    {
        NCardGrid grid = screen.GetNode<NCardGrid>("CardGrid");
        Control scroll = grid.GetNode<Control>("%ScrollContainer");
        scroll.ClipChildren = CanvasItem.ClipChildrenMode.Disabled;
        grid.GetNode<CanvasItem>("BorderGradient").Visible = false;
        Spread spread = new()
        {
            Screen = screen,
            Grid = grid,
            Scroll = scroll,
            IsSliding = FarSide.IsOnTable,
            Controls = [.. ControlsIn(screen, grid), grid.GetNode<CanvasItem>("Scrollbar")],
            Peek = screen.GetNodeOrNull<NPeekButton>("%PeekButton"),
        };
        screen.Resized += spread.Fit;
        spread.Fit();
        Add(spread, grid);
        return spread;
    }

    /// <summary>For screens that offer a few things. The cards of a row lie on the table.</summary>
    public static void LayOffer(Control screen, Control ui, Control? row = null)
    {
        CardOffer offer = new()
        {
            Screen = screen,
            Row = row,
            IsSliding = FarSide.IsOnTable,
            Controls = [.. ControlsIn(ui, row)],
            Peek = screen.GetNodeOrNull<NPeekButton>("%PeekButton"),
        };
        if (row != null)
        {
            offer.Remember();
        }
        Add(offer, ui);
    }

    private static IEnumerable<CanvasItem> ControlsIn(Control ui, Control? cards) =>
        ui.GetChildren().OfType<CanvasItem>()
            .Where(part => part != cards && part is not (NPeekButton or NCombatPilesContainer));

    private static void Add(LaidCards cards, Control surface)
    {
        Finish();
        Open.RemoveAll(old => !old.IsAlive);
        Open.Add(cards);
        if (cards.IsSliding)
        {
            TablePan.Listen(surface);
            Fade(cards);
        }
        else
        {
            CardTables.LayTable(cards.Screen, cards.Peek);
        }
    }

    public static Spread? Find(NCardGrid grid)
    {
        foreach (LaidCards cards in Open)
        {
            if (cards is Spread spread && spread.Grid == grid)
            {
                return spread;
            }
        }
        return _leaving is Spread leaving && leaving.Grid == grid ? leaving : null;
    }

    /// <summary>The cards that a card can be picked up from.</summary>
    public static LaidCards? Find(NCardHolder holder) => Current is { } cards && cards.Owns(holder) ? cards : null;

    public static CardOffer? FindOffer(Control screen) => Current is CardOffer offer && offer.Screen == screen ? offer : null;

    /// <summary>Does what the button that leads back to the left half does.</summary>
    public static void Leave()
    {
        if (Current!.Screen is ICapstoneScreen)
        {
            NCapstoneContainer.Instance!.Close();
        }
        else if (Current.Screen.GetNodeOrNull<NBackButton>("%Close") is { IsEnabled: true } close)
        {
            close.ForceClick();
        }
        else
        {
            TogglePeek();
        }
    }

    public static void TogglePeek()
    {
        if (Current!.Peek is { IsEnabled: true } peek)
        {
            peek.ForceClick();
        }
    }

    /// <summary>Runs every frame of a run, after the table has moved.</summary>
    public static void Update()
    {
        // The hand does this during fights.
        if (NCombatRoom.Instance == null)
        {
            CardTilt.EndFrame();
        }
        while (Current is { IsAlive: false })
        {
            Open.RemoveAt(Open.Count - 1);
        }
        if (Current is { } cards)
        {
            if (cards.IsSliding)
            {
                Fade(cards);
                LetPointerIn(cards);
            }
            if (cards is CardOffer)
            {
                cards.Place();
            }
            if (cards.IsPeeking)
            {
                CoverPiles(cards.Screen);
            }
        }
        if (_leaving == null)
        {
            return;
        }
        if (!_leaving.IsAlive || TableView.Pan < GoneAt || IsOpen)
        {
            Finish();
            return;
        }
        Fade(_leaving);
        _leaving.Place();
    }

    /// <summary>Cards that slide past the pointer are not picked up.</summary>
    private static void LetPointerIn(LaidCards cards)
    {
        Control.MouseBehaviorRecursiveEnum behavior = TableView.Pan < ArrivedAt && !cards.IsPeeking
            ? Control.MouseBehaviorRecursiveEnum.Disabled
            : Control.MouseBehaviorRecursiveEnum.Inherited;
        if (cards.Screen.MouseBehaviorRecursive == behavior)
        {
            return;
        }
        cards.Screen.MouseBehaviorRecursive = behavior;
        if (behavior == Control.MouseBehaviorRecursiveEnum.Disabled)
        {
            return;
        }
        if (cards.Held is { CardNode: not null } held && !cards.IsPeeking)
        {
            // A controller has picked it up at once, and its tips are where it was then.
            ShowHover(held, false);
            ShowHover(held, true);
        }
        cards.Screen.GetViewport().UpdateMouseCursorState();
    }

    private static void Fade(LaidCards cards)
    {
        float shown = Mathf.Clamp(TableView.Pan / TablePan.Station * 2f - 1f, 0f, 1f);
        if (shown == cards.Shown)
        {
            return;
        }
        cards.Shown = shown;
        foreach (CanvasItem part in cards.Controls)
        {
            if (GodotObject.IsInstanceValid(part))
            {
                part.Modulate = part.Modulate with { A = shown };
            }
        }
    }

    /// <summary>While the player looks at the fight, these screens show piles of their own in front of those of the fight.</summary>
    private static void CoverPiles(Control screen)
    {
        if (NCombatRoom.Instance?.Ui is { } fight
            && screen.GetNodeOrNull<NCombatPilesContainer>("%CombatPiles") is { } piles)
        {
            piles.DrawPile.GlobalPosition = fight.DrawPile.GlobalPosition;
            piles.DiscardPile.GlobalPosition = fight.DiscardPile.GlobalPosition;
            piles.ExhaustPile.GlobalPosition = fight.ExhaustPile.GlobalPosition;
        }
    }

    /// <summary>Removes the cards that were leaving.</summary>
    private static void Finish()
    {
        if (_leaving is { IsAlive: true } leaving)
        {
            leaving.Forget();
            leaving.Screen.Visible = false;
            leaving.Screen.QueueFreeSafely();
        }
        _leaving = null;
    }

    [HarmonyPatch]
    private static class Closing
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(NCardsViewScreen), nameof(NCardsViewScreen.AfterCapstoneClosed)),
            AccessTools.Method(typeof(NCardPileScreen), nameof(NCardPileScreen.AfterCapstoneClosed)),
            AccessTools.Method(typeof(NCardGridSelectionScreen), nameof(NCardGridSelectionScreen.AfterOverlayClosed)),
            AccessTools.Method(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.AfterOverlayClosed)),
            AccessTools.Method(typeof(NChooseACardSelectionScreen), nameof(NChooseACardSelectionScreen.AfterOverlayClosed)),
            AccessTools.Method(typeof(NChooseABundleSelectionScreen), nameof(NChooseABundleSelectionScreen.AfterOverlayClosed)),
            AccessTools.Method(typeof(NChooseARelicSelection), nameof(NChooseARelicSelection.AfterOverlayClosed)),
        ];

        /// <summary>Vanilla removes the screen at once. Here its cards stay on the table until it has moved back.</summary>
        private static bool Prefix(Control __instance)
        {
            int index = Open.FindIndex(cards => cards.Screen == __instance);
            if (index < 0)
            {
                return true;
            }
            LaidCards cards = Open[index];
            Open.RemoveAt(index);
            if (!cards.IsSliding || TableView.Pan < GoneAt)
            {
                cards.Forget();
                return true;
            }
            Finish();
            cards.Held = null;
            cards.Peek?.SetPeeking(false);
            cards.Screen.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            cards.Screen.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;
            // Vanilla hides a screen before it closes it.
            cards.Screen.Visible = true;
            if (__instance is NCardPileScreen pile)
            {
                foreach (string hotkey in CloseHotkeys(pile))
                {
                    NHotkeyManager.Instance!.RemoveHotkeyReleasedBinding(hotkey, pile, NCapstoneContainer.Instance!.Close);
                }
            }
            _leaving = cards;
            return false;
        }
    }

    /// <summary>
    /// The table stays as bright as it is. <see cref="FarSide"/> does this for overlays, whose backstop also takes the
    /// pointer away from the fight.
    /// </summary>
    [HarmonyPatch]
    private static class Backstop
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.PropertyGetter(typeof(NCardsViewScreen), nameof(NCardsViewScreen.UseSharedBackstop)),
            AccessTools.PropertyGetter(typeof(NCardPileScreen), nameof(NCardPileScreen.UseSharedBackstop)),
        ];

        private static void Postfix(ref bool __result) => __result &= !FarSide.IsOnTable;
    }
}
