using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace CsUi;

/// <summary>
/// The sheets of one set of hover tips. Whoever shows tips decides where they go. If they do not fit there, they become
/// even columns of smaller print next to the thing that they explain, instead of covering it or leaving the screen.
/// </summary>
internal sealed class TipStack
{
    /// <summary>The width of a vanilla tip without its shadow.</summary>
    public const float SheetWidth = 352f;
    public const int RowGap = 8;
    // Room for the icons of the next column.
    public const int ColumnGap = 18;

    // The icons and clips reach a little over the left and upper edge of the sheets.
    private const float Margin = 18f;
    private const float Gap = 16f;
    private const float SmallPrint = 0.84f;
    // Tips that a mod has pushed farther than this from their target go back to it.
    private const float Farthest = 60f;
    private const int MostColumns = 5;

    private static readonly StringName[] FontSizes =
        ["normal_font_size", "bold_font_size", "italics_font_size", "bold_italics_font_size", "mono_font_size"];

    private static readonly ConditionalWeakTable<NHoverTipSet, TipStack> Stacks = new();

    private readonly NHoverTipSet _tips;
    private readonly Control _owner;
    private readonly VFlowContainer _text;
    private readonly Control _cards;
    private Control? _anchor;
    private HoverTipAlignment _alignment;
    private float[] _heights = [];
    private float _tallest;
    private int _fewest = 1;
    private int _columns;

    private enum Side
    {
        Right,
        Left,
        Above,
        Below,
    }

    /// <summary>What the tips were placed next to, if it is not the whole control that owns them.</summary>
    public Rect2? Target { get; set; }

    /// <summary>From then on, tips that follow their owner only stay on the screen.</summary>
    public bool IsSettled { get; private set; }

    private Rect2 Screen => _tips.GetViewportRect().Grow(-Margin);

    private TipStack(NHoverTipSet tips, Control owner, VFlowContainer text, Control cards)
    {
        (_tips, _owner, _text, _cards) = (tips, owner, text, cards);
        text.Alignment = FlowContainer.AlignmentMode.Begin;
        text.AddThemeConstantOverride("v_separation", RowGap);
        text.AddThemeConstantOverride("h_separation", ColumnGap);
        Measure();
        Viewport viewport = tips.GetViewport();
        void Resize() => Callable.From(Realign).CallDeferred();
        viewport.SizeChanged += Resize;
        tips.TreeExiting += () => viewport.SizeChanged -= Resize;
        // After whoever shows the tips has placed them, and before they are drawn.
        Callable.From(Settle).CallDeferred();
    }

    public static void Add(NHoverTipSet tips, Control owner, VFlowContainer text, Control cards) =>
        Stacks.Add(tips, new TipStack(tips, owner, text, cards));

    public static TipStack? Of(NHoverTipSet tips) => Stacks.TryGetValue(tips, out TipStack? stack) ? stack : null;

    private IEnumerable<Control> Sheets => _text.GetChildren().OfType<Control>();

    private void Measure()
    {
        _tallest = Screen.Size.Y;
        _heights = [.. Sheets.Select(sheet => sheet.Size.Y)];
        if (HeightOf(1) > _tallest)
        {
            foreach (Control sheet in Sheets)
            {
                PrintSmaller(sheet);
            }
            _heights = [.. Sheets.Select(sheet => sheet.Size.Y)];
        }
        _fewest = 1;
        while (_fewest < _heights.Length && HeightOf(_fewest) > _tallest)
        {
            _fewest++;
        }
        Lay(_fewest);
    }

    private static void PrintSmaller(Control sheet)
    {
        Label title = sheet.GetNode<Label>("%Title");
        title.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(PaperTips.TitleSize * SmallPrint));
        RichTextLabel text = sheet.GetNode<RichTextLabel>("%Description");
        foreach (StringName size in FontSizes)
        {
            text.AddThemeFontSizeOverride(size, Mathf.RoundToInt(PaperTips.TextSize * SmallPrint));
        }
        text.Size = text.CustomMinimumSize;
        text.UpdateMinimumSize();
        sheet.ResetSize();
    }

    /// <summary>The height of the lowest columns that hold all sheets in their order.</summary>
    private float HeightOf(int columns)
    {
        float low = _heights.DefaultIfEmpty(0f).Max();
        float high = _heights.Sum(height => height + RowGap);
        while (high - low > 1f)
        {
            float middle = (low + high) / 2f;
            (low, high) = ColumnsAt(middle) <= columns ? (low, middle) : (middle, high);
        }
        return high;
    }

    /// <summary>How many columns the container makes when it is this high.</summary>
    private int ColumnsAt(float height)
    {
        int columns = 1;
        float used = 0f;
        foreach (float sheet in _heights)
        {
            if (used > 0f && used + sheet > height)
            {
                columns++;
                used = 0f;
            }
            used += sheet + RowGap;
        }
        return columns;
    }

    private void Lay(int columns)
    {
        _columns = columns;
        _text.Size = SizeOf(columns);
    }

    private Vector2 SizeOf(int columns)
    {
        float height = HeightOf(columns);
        int used = ColumnsAt(height);
        return new Vector2(used * SheetWidth + (used - 1) * ColumnGap, height);
    }

    /// <summary>Uses as few columns as fit into a height. Returns false if none do.</summary>
    public bool FitInto(float height)
    {
        for (int columns = _fewest; columns <= Mathf.Min(_heights.Length, MostColumns); columns++)
        {
            Vector2 size = SizeOf(columns);
            if (size.Y <= height && size.X + CardsWidth <= Screen.Size.X)
            {
                Lay(columns);
                return true;
            }
        }
        return _heights.Length == 0;
    }

    private bool HasCards => _cards.GetChildCount() > 0;

    private float CardsWidth => HasCards ? _cards.Size.X + Gap : 0f;

    private void Realign()
    {
        if (!GodotObject.IsInstanceValid(_tips) || !_tips.IsInsideTree())
        {
            return;
        }
        // A sheet can stay open through a resize. Use its anchor's new position, not the previous screen rectangle.
        if (GodotObject.IsInstanceValid(_anchor) && _anchor!.IsInsideTree())
        {
            _tips.SetAlignment(_anchor, _alignment);
        }
        if (_text.Size.Y > Screen.Size.Y)
        {
            FitInto(Screen.Size.Y);
        }
        Settle();
    }

    private void Settle()
    {
        if (!GodotObject.IsInstanceValid(_tips) || !_tips.IsInsideTree() || !GodotObject.IsInstanceValid(_owner))
        {
            return;
        }
        IsSettled = true;
        if (_heights.Length == 0 || IsFine())
        {
            return;
        }
        KeepOnScreen();
        Rect2 target = TargetNow();
        if (Cover(_text.GetGlobalRect(), CardsNow(), target) > 0f || IsLost())
        {
            MoveBeside(target);
        }
    }

    /// <summary>A single column that is on the screen, with its icons and cards, stays where it was placed.</summary>
    private bool IsFine() => _columns == 1 && !IsLost()
        && (CardsNow() is not { } cards || _tips.GetViewportRect().Encloses(cards))
        && _tips.GetViewportRect().GrowIndividual(-Margin, 0f, 0f, 0f).Encloses(_text.GetGlobalRect());

    private bool IsLost()
    {
        // Pictures of cards may lie between the text and its target.
        Rect2 text = _text.GetGlobalRect();
        Rect2 all = CardsNow() is { } cards ? text.Merge(cards) : text;
        return Target is { } target && Mathf.Max(target.Position.X - all.End.X, all.Position.X - target.End.X) > Farthest;
    }

    private Rect2? CardsNow() => HasCards ? _cards.GetGlobalRect() : null;

    /// <summary>What must stay visible: the thing that is explained, together with its card when that is picked up.</summary>
    private Rect2 TargetNow()
    {
        if (Target is { } target)
        {
            return target;
        }
        Rect2 place = _owner.GetGlobalRect();
        return _owner.GetNodeOrNull<Control>(SmallCard.FaceName) is { } card ? place.Merge(card.GetGlobalRect()) : place;
    }

    private static float Cover(Rect2 text, Rect2? cards, Rect2 target)
    {
        float cover = text.Intersection(target).Area;
        return cards is { } pictures
            ? cover + pictures.Intersection(target).Area + pictures.Intersection(text).Area
            : cover;
    }

    /// <summary>Tries more and lower columns on every side until nothing is covered.</summary>
    public void MoveBeside(Rect2 target)
    {
        Rect2 current = _text.GetGlobalRect();
        Rect2? kept = CardsNow() is { } cards && !cards.Intersects(target) ? cards : null;
        bool isLeft = current.GetCenter().X < target.GetCenter().X;
        Side[] sides = isLeft
            ? [Side.Left, Side.Right, Side.Above, Side.Below]
            : [Side.Right, Side.Left, Side.Above, Side.Below];

        float least = float.PositiveInfinity;
        (int Columns, Side Side, Rect2 Text, Rect2? Cards) best = default;
        for (int columns = _fewest; columns <= Mathf.Min(_heights.Length, MostColumns) && least > 0f; columns++)
        {
            Vector2 size = SizeOf(columns);
            foreach (Side side in sides)
            {
                (Rect2 text, Rect2? pictures) = PlaceAt(side, size, target, kept);
                float cover = Cover(text, pictures, target);
                if (cover < least)
                {
                    least = cover;
                    best = (columns, side, text, pictures);
                }
            }
        }
        Lay(best.Columns);
        _text.ReverseFill = best.Side == Side.Left;
        _text.GlobalPosition = best.Text.Position;
        if (best.Cards is { } place)
        {
            _cards.GlobalPosition = place.Position;
        }
    }

    /// <summary>Pictures of cards that cannot stay where they are go to the far side of the text.</summary>
    private (Rect2 Text, Rect2? Cards) PlaceAt(Side side, Vector2 size, Rect2 target, Rect2? kept)
    {
        bool moves = HasCards && kept == null;
        Vector2 all = moves ? new Vector2(size.X + CardsWidth, Mathf.Max(size.Y, _cards.Size.Y)) : size;
        Vector2 corner = side switch
        {
            Side.Right => new Vector2(target.End.X + Gap, target.Position.Y),
            Side.Left => new Vector2(target.Position.X - Gap - all.X, target.Position.Y),
            Side.Above => new Vector2(target.Position.X, target.Position.Y - Gap - all.Y),
            _ => new Vector2(target.Position.X, target.End.Y + Gap),
        };
        corner = OnScreen(corner, all);
        if (!moves)
        {
            return (new Rect2(corner, size), kept);
        }
        bool isTextLast = side == Side.Left;
        Vector2 text = corner + new Vector2(isTextLast ? CardsWidth : 0f, 0f);
        Vector2 cards = corner + new Vector2(isTextLast ? 0f : size.X + Gap, 0f);
        return (new Rect2(text, size), new Rect2(cards, _cards.Size));
    }

    private Vector2 OnScreen(Vector2 corner, Vector2 size)
    {
        Rect2 screen = Screen;
        return new Vector2(
            Mathf.Max(screen.Position.X, Mathf.Min(corner.X, screen.End.X - size.X)),
            Mathf.Max(screen.Position.Y, Mathf.Min(corner.Y, screen.End.Y - size.Y)));
    }

    public void KeepOnScreen()
    {
        if (_heights.Length > 0 && !IsFine())
        {
            _text.GlobalPosition = OnScreen(_text.GlobalPosition, _text.Size);
        }
        if (HasCards)
        {
            _cards.GlobalPosition = OnScreen(_cards.GlobalPosition, _cards.Size);
        }
    }

    /// <summary>RitsuLib lets other mods add tips to a set that is already shown.</summary>
    public void BeforeAlign(Control node, HoverTipAlignment alignment)
    {
        (_anchor, _alignment) = (node, alignment);
        if (_text.GetChildCount() == _heights.Length)
        {
            return;
        }
        foreach (MarginContainer sheet in _text.GetChildren().Skip(_heights.Length).OfType<MarginContainer>())
        {
            PaperTips.Restyle(sheet);
        }
        Measure();
        Callable.From(Settle).CallDeferred();
    }
}

[HarmonyPatch(typeof(NHoverTipSet))]
internal static class TipStackPatches
{
#if !GAME_111
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NHoverTipSet.SetAlignment), typeof(Rect2), typeof(HoverTipAlignment))]
    private static void BeforeAlign(NHoverTipSet __instance, Rect2 globalRect)
    {
        if (globalRect.HasArea() && TipStack.Of(__instance) is { } stack)
        {
            stack.Target = globalRect;
        }
    }
#endif

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NHoverTipSet.SetAlignment), typeof(Control), typeof(HoverTipAlignment))]
    private static void BeforeAlign(NHoverTipSet __instance, Control node, HoverTipAlignment alignment) =>
        TipStack.Of(__instance)?.BeforeAlign(node, alignment);

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NHoverTipSet.SetAlignmentForCardHolder))]
    private static void BeforeAlignForCard(
        NHoverTipSet __instance, MegaCrit.Sts2.Core.Nodes.Cards.Holders.NCardHolder holder)
    {
        if (TipStack.Of(__instance) is { } stack)
        {
            stack.Target = holder.Hitbox.GetGlobalRect();
        }
    }

    /// <summary>Vanilla moves tips that leave the screen to the other side, over what they explain.</summary>
    [HarmonyPrefix]
    [HarmonyPatch("CorrectHorizontalOverflow")]
    private static bool InsteadOfCorrection(NHoverTipSet __instance)
    {
        if (TipStack.Of(__instance) is not { IsSettled: true } stack)
        {
            return true;
        }
        stack.KeepOnScreen();
        return false;
    }
}
