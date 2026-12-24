using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;

namespace CsUi;

/// <summary>
/// Spreads the deck and the piles out on the table. During fights and on the map they lie on its right half, and the
/// table slides there and back. Vanilla keeps scrolling a flat grid that nobody sees, and every card is moved from
/// there to its place on the table. The hovered card is picked up.
/// </summary>
[HarmonyPatch]
internal static class CardSpread
{
    // One pixel of the flat grid in units of the table.
    private const float Unit = 0.7f;
    private const float NearDepth = 5713f;
    private const float EdgeRow = -448f;

    // Room for eight columns.
    private const float GridWidth = 2300f;
    private const float FadeDepth = 90f;
    private const float ScrollbarMargin = 130f;

    // The cards are gone from the screen before the table is all the way back.
    private const float GoneAt = 60f;

    // Half of an upright card.
    private static readonly Vector2 HalfCard = new(150f, 211f);
    private const float SideMargin = 14f;

    // Cards that are picked up stay below the bar at the top and the sort buttons.
    private const float TopMargin = 84f;
    private const float TopMarginBelowRelics = 230f;

    // How much lower than in vanilla the rows are, in pixels of the flat grid. Outside of fights and the map the relics
    // and the sort buttons cover the far side of the table.
    private const float RowsDown = -80f;
    private const float RowsDownBelowRelics = 200f;
    private const float RelicsRow = -390f;

    // The top of the sort buttons.
    private const float SortTop = 14f;
    private const float SortTopBelowRelics = 160f;

    private static readonly float EdgeDepth = TableView.DepthAt(EdgeRow, 0f);
    private static readonly float RelicsDepth = TableView.DepthAt(RelicsRow, 0f);

    /// <summary>The grid that vanilla works with reaches from the near side of the screen to the edge of the table.</summary>
    private static readonly float GridHeight = (EdgeDepth - NearDepth) / Unit;

    private static readonly AccessTools.FieldRef<NCardGrid, List<List<NGridCardHolder>>> Rows =
        AccessTools.FieldRefAccess<NCardGrid, List<List<NGridCardHolder>>>("_cardRows");
    private static readonly AccessTools.FieldRef<NCardGrid, int> FirstCard =
        AccessTools.FieldRefAccess<NCardGrid, int>("_slidingWindowCardIndex");
    private static readonly Action<NCardGrid> ReuseRow = AccessTools.MethodDelegate<Action<NCardGrid>>(
        AccessTools.Method(typeof(NCardGrid), "AllocateCardHolders"));
    private static readonly AccessTools.FieldRef<NCardHolder, Tween?> HoverTween =
        AccessTools.FieldRefAccess<NCardHolder, Tween?>("_hoverTween");
    private static readonly AccessTools.FieldRef<NCardPileScreen, string[]> CloseHotkeys =
        AccessTools.FieldRefAccess<NCardPileScreen, string[]>("_closeHotkeys");

    private static Spread? _current;
    private static Spread? _leaving;

    private sealed class Spread
    {
        public required Control Screen { get; init; }
        public required NCardGrid Grid { get; init; }
        public required Control Scroll { get; init; }

        /// <summary>Whether the cards lie on the table of the run, and not on one of their own.</summary>
        public required bool IsSliding { get; init; }

        /// <summary>Buttons and labels, which do not lie on the table.</summary>
        public required CanvasItem[] Controls { get; init; }

        public float RowsDown => IsSliding ? CardSpread.RowsDown : RowsDownBelowRelics;

        /// <summary>Cards farther away than this are out of sight.</summary>
        public float FarDepth => IsSliding ? EdgeDepth : RelicsDepth;

        public Dictionary<NGridCardHolder, Vector2> Flat { get; } = new();
        public NGridCardHolder? Held { get; set; }

        public bool IsAlive => GodotObject.IsInstanceValid(Screen) && Screen.IsInsideTree();
    }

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
            grid.OffsetBottom = GridHeight;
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

    /// <summary>
    /// Vanilla scrolls the sort buttons with the cards. Here they stay above the table. Call this before the _Ready of the
    /// screen.
    /// </summary>
    public static void PinSortButtons(Control screen)
    {
        Control buttons = screen.GetNode<Control>("CardGrid/ScrollContainer/SortingOptions");
        buttons.Reparent(screen, keepGlobalTransform: false);
        float height = buttons.OffsetBottom - buttons.OffsetTop;
        buttons.OffsetTop = FarSide.IsOnTable ? SortTop : SortTopBelowRelics;
        buttons.OffsetBottom = buttons.OffsetTop + height;
        buttons.OffsetLeft = buttons.OffsetRight = 0f;
        buttons.MouseFilter = Control.MouseFilterEnum.Ignore;
        buttons.GetNode<CanvasItem>("SortingBg").Visible = false;
    }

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
        LayAll(_leaving);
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
            Forget(leaving.Grid);
            leaving.Screen.Visible = false;
            leaving.Screen.QueueFreeSafely();
        }
        _leaving = null;
    }

    /// <summary>The cards go back to a pool, where nothing may be left of their place on the table.</summary>
    private static void Forget(NCardGrid grid)
    {
        foreach (List<NGridCardHolder> row in Rows(grid))
        {
            foreach (NGridCardHolder holder in row)
            {
                if (GodotObject.IsInstanceValid(holder) && holder.CardNode is { } card)
                {
                    CardTilt.Forget(card);
                    holder.Hitbox.Scale = Vector2.One;
                    holder.Hitbox.Position = -HalfCard;
                }
            }
        }
    }

    private static Spread? Find(NCardGrid grid) =>
        _current?.Grid == grid ? _current : _leaving?.Grid == grid ? _leaving : null;

    private static void LayAll(Spread spread)
    {
        foreach (List<NGridCardHolder> row in Rows(spread.Grid))
        {
            foreach (NGridCardHolder holder in row)
            {
                Place(spread, holder);
            }
        }
    }

    private static void Place(Spread spread, NGridCardHolder holder)
    {
        if (!spread.Flat.TryGetValue(holder, out Vector2 flat))
        {
            return;
        }
        Vector2 half = holder.GetViewportRect().Size / 2f;
        Vector2 origin = spread.Scroll.GlobalPosition;
        flat += origin;
        float depth = NearDepth + (GridHeight - flat.Y - spread.RowsDown) * Unit;
        float pixels = TableView.Focal / depth;
        float x = (flat.X - half.X) * Unit + (spread.IsSliding ? TablePan.Station - TableView.Pan : 0f);
        Vector2 stage = new(x * pixels, TableView.RowAt(depth, 0f));
        Vector2 lying = TableView.Lying(NCardHolder.smallScale.X * Unit * pixels, stage.Y);
        if (holder == spread.Held)
        {
            Vector2 margin = HalfCard + Vector2.One * SideMargin;
            float top = HalfCard.Y + (spread.IsSliding ? TopMargin : TopMarginBelowRelics);
            Vector2 at = (stage + half).Clamp(new Vector2(margin.X, top), half * 2f - margin);
            holder.Position = at - origin;
            holder.Scale = Vector2.One;
            holder.Modulate = Colors.White;
            // The pointer still finds the neighbors, which the large card covers.
            holder.Hitbox.Scale = lying;
            holder.Hitbox.Position = stage + half - at - HalfCard;
            return;
        }
        holder.Hitbox.Scale = Vector2.One;
        holder.Hitbox.Position = -HalfCard;
        holder.Position = stage + half - origin;
        holder.Scale = lying;
        // Cards that slide over the edge of the table fall out of sight.
        float outside = depth + HalfCard.Y * NCardHolder.smallScale.Y * Unit - spread.FarDepth;
        float inside = Mathf.Clamp(1f - outside / FadeDepth, 0f, 1f);
        holder.Modulate = new Color(1f, 1f, 1f, inside);
        CardTilt.Lean(holder.CardNode, TableView.ShearAt(stage), isSmall: true);
    }

    // Vanilla reads and writes positions on the flat grid.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), nameof(NCardGrid._Process))]
    private static void BeforeProcess(NCardGrid __instance)
    {
        if (Find(__instance) is { } spread)
        {
            foreach ((NGridCardHolder holder, Vector2 position) in spread.Flat)
            {
                holder.Position = position;
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), nameof(NCardGrid._Process))]
    private static void AfterProcess(NCardGrid __instance)
    {
        if (Find(__instance) is not { } spread)
        {
            return;
        }
        // Vanilla reuses one row per frame, and forgets the rest when the grid comes to rest.
        for (int i = 0; i < Rows(__instance).Count; i++)
        {
            int first = FirstCard(__instance);
            ReuseRow(__instance);
            if (FirstCard(__instance) == first)
            {
                break;
            }
        }
        Remember(spread);
        LayAll(spread);
    }

    private static void Remember(Spread spread)
    {
        foreach (List<NGridCardHolder> row in Rows(spread.Grid))
        {
            foreach (NGridCardHolder holder in row)
            {
                spread.Flat[holder] = holder.Position;
            }
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), "InitGrid", [])]
    private static void BeforeInit(NCardGrid __instance)
    {
        if (Find(__instance) is { } spread)
        {
            Forget(__instance);
            spread.Flat.Clear();
            spread.Held = null;
        }
    }

    // The pointer can already be over a new card, which is then picked up before the grid's next frame.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "InitGrid", [])]
    private static void AfterInit(NCardGrid __instance)
    {
        if (Find(__instance) is { } spread)
        {
            Remember(spread);
        }
    }

    // Vanilla puts a grid that is shorter than the screen in the middle.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "ScrollLimitTop", MethodType.Getter)]
    private static void AfterLimitTop(NCardGrid __instance, ref float __result) =>
        __result = Find(__instance) == null ? __result : 0f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "ScrollLimitBottom", MethodType.Getter)]
    private static void AfterLimitBottom(NCardGrid __instance, ref float __result)
    {
        if (Find(__instance) is { } spread)
        {
            __result = Mathf.Min(spread.Grid.Size.Y - spread.Scroll.Size.Y - Mathf.Max(spread.RowsDown, 0f), 0f);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), "ProcessGuiFocus")]
    private static void BeforeGuiFocus(NCardGrid __instance, Control focusedControl)
    {
        if (Find(__instance) is { } spread && focusedControl is NGridCardHolder holder
            && spread.Flat.TryGetValue(holder, out Vector2 position))
        {
            holder.Position = position;
        }
    }

    /// <summary>Vanilla reuses rows that leave the screen, which is larger here.</summary>
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(NCardGrid), "AllocateCardHolders")]
    private static IEnumerable<CodeInstruction> UseWholeGrid(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo vanilla = AccessTools.Method(typeof(CanvasItem), nameof(CanvasItem.GetViewportRect));
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(vanilla))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(CardSpread), nameof(AreaOf));
            }
            yield return instruction;
        }
    }

    private static Rect2 AreaOf(CanvasItem grid)
    {
        Rect2 view = grid.GetViewportRect();
        return Find((NCardGrid)grid) == null ? view : new Rect2(view.Position, view.Size.X, GridHeight);
    }

    private static Spread? SpreadOf(NCardHolder holder)
    {
        Node? parent = holder.GetParent();
        return _current?.Scroll == parent ? _current : null;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardHolder), "DoCardHoverEffects")]
    private static void BeforeHover(NCardHolder __instance, bool isHovered)
    {
        if (isHovered && __instance is NGridCardHolder { CardNode: { } card } holder && SpreadOf(holder) is { } spread)
        {
            spread.Held = holder;
            CardTilt.Forget(card);
            // Vanilla places the hover tips next to the card.
            Place(spread, holder);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardHolder), "DoCardHoverEffects")]
    private static void AfterHover(NCardHolder __instance, bool isHovered)
    {
        if (!isHovered && __instance is NGridCardHolder { CardNode: not null } holder && SpreadOf(holder) is { } spread)
        {
            HoverTween(holder)?.Kill();
            spread.Held = spread.Held == holder ? null : spread.Held;
            Place(spread, holder);
        }
    }

    /// <summary>The hitbox of a card that is picked up stays on the table, but its tips belong next to the card.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForCardHolder))]
    private static void BeforeTips(NCardHolder holder)
    {
        if (SpreadOf(holder)?.Held == holder)
        {
            holder.Hitbox.Scale = Vector2.One;
            holder.Hitbox.Position = -HalfCard;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForCardHolder))]
    private static void AfterTips(NCardHolder holder)
    {
        if (SpreadOf(holder) is { } spread && spread.Held == holder)
        {
            Place(spread, (NGridCardHolder)holder);
        }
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
                Forget(spread.Grid);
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
