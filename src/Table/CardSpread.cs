using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;

namespace CsUi;

/// <summary>
/// Opens and closes the screens that spread the deck and the piles out on the table. During fights and on the map the
/// cards lie on its right half, and the table slides there and back.
/// </summary>
[HarmonyPatch]
internal static class CardSpread
{
    // Room for eight columns.
    private const float GridWidth = 2300f;
    private const float ScrollbarMargin = 130f;

    // The cards are gone from the screen before the table is all the way back.
    private const float GoneAt = 60f;

    private static readonly AccessTools.FieldRef<NCardPileScreen, string[]> CloseHotkeys =
        AccessTools.FieldRefAccess<NCardPileScreen, string[]>("_closeHotkeys");

    private static Spread? _current;
    private static Spread? _leaving;

    /// <summary>Whether the player looks at cards on the right half of the table.</summary>
    public static bool IsOpen => _current is { IsSliding: true, IsAlive: true };

    /// <summary>Whether cards lie on the right half, even if the table is already sliding back.</summary>
    public static bool IsShown => IsOpen || _leaving != null;

    /// <summary>Call this at the end of the _Ready of a screen with a grid.</summary>
    public static void Lay(Control screen)
    {
        Finish();
        bool isSliding = FarSide.IsOnTable;
        if (!isSliding)
        {
            CardTables.LayTable(screen);
        }
        NCardGrid grid = screen.GetNode<NCardGrid>("CardGrid");
        Control scroll = grid.GetNode<Control>("%ScrollContainer");
        Control scrollbar = grid.GetNode<Control>("Scrollbar");
        scroll.ClipChildren = CanvasItem.ClipChildrenMode.Disabled;
        grid.GetNode<CanvasItem>("BorderGradient").Visible = false;
        _current = new Spread
        {
            Screen = screen,
            Grid = grid,
            Scroll = scroll,
            IsSliding = isSliding,
            Controls = [.. screen.GetChildren().OfType<CanvasItem>().Where(part => part != grid), scrollbar],
        };
        void Fit()
        {
            Vector2 view = screen.GetViewportRect().Size;
            grid.AnchorBottom = 0f;
            grid.OffsetTop = 0f;
            grid.OffsetBottom = Spread.GridHeight;
            scroll.OffsetLeft = (view.X - GridWidth) / 2f;
            scroll.OffsetRight = -scroll.OffsetLeft;
            scrollbar.AnchorBottom = 0f;
            scrollbar.OffsetTop = ScrollbarMargin;
            scrollbar.OffsetBottom = view.Y - ScrollbarMargin;
        }
        screen.Resized += Fit;
        Fit();
        if (isSliding)
        {
            TablePan.Listen(grid);
            TablePan.ShowCards();
            Fade(_current);
        }
    }

    public static Spread? Find(NCardGrid grid) =>
        _current?.Grid == grid ? _current : _leaving?.Grid == grid ? _leaving : null;

    /// <summary>The spread that a card can be picked up from.</summary>
    public static Spread? Find(NCardHolder holder) => _current?.Scroll == holder.GetParent() ? _current : null;

    /// <summary>Runs every frame of a run, after the table has moved.</summary>
    public static void Update()
    {
        // The hand does this during fights.
        if (NCombatRoom.Instance == null)
        {
            CardTilt.EndFrame();
        }
        if (_current is { IsAlive: false })
        {
            _current = null;
        }
        if (IsOpen)
        {
            Fade(_current!);
        }
        if (_leaving == null)
        {
            return;
        }
        if (!_leaving.IsAlive || TableView.Pan < GoneAt)
        {
            Finish();
            return;
        }
        Fade(_leaving);
        _leaving.Place();
    }

    private static void Fade(Spread spread)
    {
        float shown = Mathf.Clamp(TableView.Pan / TablePan.Station * 2f - 1f, 0f, 1f);
        foreach (CanvasItem part in spread.Controls)
        {
            if (GodotObject.IsInstanceValid(part))
            {
                part.Modulate = part.Modulate with { A = shown };
            }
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
        ];

        /// <summary>Vanilla removes the screen at once. Here its cards stay on the table until it has moved back.</summary>
        private static bool Prefix(Control __instance)
        {
            if (_current is not { } spread || spread.Screen != __instance)
            {
                return true;
            }
            _current = null;
            if (!spread.IsSliding)
            {
                spread.Forget();
                return true;
            }
            spread.Held = null;
            spread.Screen.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            spread.Screen.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;
            if (__instance is NCardPileScreen pile)
            {
                foreach (string hotkey in CloseHotkeys(pile))
                {
                    NHotkeyManager.Instance!.RemoveHotkeyReleasedBinding(hotkey, pile, NCapstoneContainer.Instance!.Close);
                }
            }
            _leaving = spread;
            TablePan.GoHome();
            return false;
        }
    }

    /// <summary>The table stays as bright as it is.</summary>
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
