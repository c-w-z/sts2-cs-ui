using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// The cards of one grid that are spread out on the table. Vanilla keeps scrolling a flat grid that nobody sees, and
/// every card is moved from there to its place on the table.
/// </summary>
internal sealed class Spread
{
    /// <summary>Half of an upright card.</summary>
    private static readonly Vector2 HalfCard = new(150f, 211f);
    private const float SideMargin = 14f;

    // One pixel of the flat grid in units of the table.
    private const float Unit = 0.7f;
    private const float FadeDepth = 90f;

    // Room for eight columns on a table of its own.
    private const float GridWidth = 2300f;
    private const float ColumnWidth = GridWidth / 8f;
    // The width of a column on the screen, next to the player.
    private const float NearColumn = ColumnWidth * Unit * TableView.Focal / TableView.NearDepth;
    private const float ScrollbarMargin = 130f;
    private const float ScrollbarSpace = 44f;

    // Vanilla's space above and below the rows, in pixels of the flat grid.
    private const float SpaceAbove = 80f;
    private const float Space = 400f;

    // Outside of fights and the map the relics and the sort buttons cover the far side of the table.
    private const float RowsBelowRelics = 2071f;
    private static readonly float RelicsDepth = TableView.DepthAt(-390f, 0f);

    /// <summary>
    /// The grid that vanilla works with reaches from the near side of the screen to the edge of the table. Whenever a grid
    /// gets another size, vanilla makes its cards again, and controllers lose their focus.
    /// </summary>
    public static readonly float GridHeight = (TableView.FarEdgeDepth - TableView.NearDepth) / Unit;

    private static readonly float RowsDownBelowRelics = GridHeight - RowsBelowRelics;

    private static readonly AccessTools.FieldRef<NCardGrid, List<List<NGridCardHolder>>> RowsOf =
        AccessTools.FieldRefAccess<NCardGrid, List<List<NGridCardHolder>>>("_cardRows");

    public required Control Screen { get; init; }

    /// <summary>Whether the cards lie on the table of the run, and not on one of their own.</summary>
    public required bool IsSliding { get; init; }

    /// <summary>Buttons and labels, which do not lie on the table.</summary>
    public required CanvasItem[] Controls { get; init; }

    public NGridCardHolder? Held { get; set; }

    /// <summary>How visible the controls are.</summary>
    public float Shown { get; set; } = -1f;

    public required NCardGrid Grid { get; init; }
    public required Control Scroll { get; init; }

    public bool IsAlive => GodotObject.IsInstanceValid(Screen) && Screen.IsInsideTree();

    private float _rowsDown;
    // How far the cards are from the middle, in units of the table. The dossier is next to them.
    private float _aside;

    /// <summary>Where vanilla has the cards.</summary>
    public Dictionary<NGridCardHolder, Vector2> Flat { get; } = new();

    public List<List<NGridCardHolder>> Rows => RowsOf(Grid);

    /// <summary>The part of the table that no card is scrolled to, in pixels of the flat grid.</summary>
    public float Covered => IsSliding ? 0f : RowsDownBelowRelics;

    // How much lower than in vanilla the rows are. A few cards lie in the middle of the table.
    private float RowsDown => IsSliding
        ? Mathf.Max((GridHeight - (Scroll.Size.Y - Space - Grid.YOffset)) / 2f - Grid.YOffset, 0f) - SpaceAbove
        : RowsDownBelowRelics;

    // How far from the top of the screen a card that is picked up stays: below the bar and the sort buttons.
    private float TopMargin => IsSliding ? 84f : 230f;

    // Cards farther away than this are out of sight.
    private float FarDepth => IsSliding ? TableView.FarEdgeDepth : RelicsDepth;

    /// <summary>Gives vanilla's grid the size of the table.</summary>
    public void Fit()
    {
        Vector2 view = Screen.GetViewportRect().Size;
        Control scrollbar = Grid.GetNode<Control>("Scrollbar");
        Grid.AnchorTop = Grid.AnchorBottom = 0f;
        Grid.OffsetTop = 0f;
        Grid.OffsetBottom = GridHeight;
        float free = view.X - Dossier.Width;
        // On narrower tables the near end of the first column runs into the back button and upgrade checkbox.
        float gutter = Mathf.Clamp(view.Y * 16f / 9f - view.X, 0f, 128f);
        float width = IsSliding ? Mathf.Floor((free - gutter - ScrollbarSpace / 2f) / NearColumn) * ColumnWidth : GridWidth;
        _aside = IsSliding ? (free + gutter - ScrollbarSpace / 2f - view.X) / 2f * TableView.NearDepth / TableView.Focal : 0f;
        Scroll.OffsetLeft = (view.X - width) / 2f;
        Scroll.OffsetRight = -Scroll.OffsetLeft;
        scrollbar.AnchorBottom = 0f;
        scrollbar.OffsetTop = ScrollbarMargin;
        scrollbar.OffsetBottom = view.Y - ScrollbarMargin;
        if (IsSliding)
        {
            scrollbar.SetAnchorsPreset(Control.LayoutPreset.TopLeft, keepOffsets: true);
            scrollbar.OffsetLeft = free - ScrollbarSpace;
            scrollbar.OffsetRight = free;
        }
    }

    /// <summary>Notes where vanilla has the cards, before they are moved.</summary>
    public void Remember()
    {
        foreach (List<NGridCardHolder> row in Rows)
        {
            foreach (NGridCardHolder holder in row)
            {
                Flat[holder] = holder.Position;
            }
        }
    }

    public bool Owns(NCardHolder holder) => holder.GetParent() == Scroll;

    /// <summary>The cards go back to a pool, where nothing may be left of their place on the table.</summary>
    public void Forget()
    {
        foreach (List<NGridCardHolder> row in Rows)
        {
            foreach (NGridCardHolder holder in row)
            {
                Forget(holder);
            }
        }
        Flat.Clear();
        Held = null;
    }

    public void Place()
    {
        _rowsDown = RowsDown;
        foreach (List<NGridCardHolder> row in Rows)
        {
            foreach (NGridCardHolder holder in row)
            {
                Place(holder);
            }
        }
    }

    public void Place(NGridCardHolder holder)
    {
        if (!Flat.TryGetValue(holder, out Vector2 flat))
        {
            return;
        }
        flat += Scroll.GlobalPosition;
        float depth = TableView.NearDepth + (GridHeight - flat.Y - _rowsDown) * Unit;
        float pixels = TableView.Focal / depth;
        float x = (flat.X - holder.GetViewportRect().Size.X / 2f) * Unit + _aside + (IsSliding ? TablePan.Station - TableView.Pan : 0f);
        PlaceAt(holder, new Vector2(x * pixels, TableView.RowAt(depth, 0f)), NCardHolder.smallScale.X * Unit * pixels);
        // Cards that slide over the edge of the table fall out of sight.
        float outside = depth + HalfCard.Y * NCardHolder.smallScale.Y * Unit - FarDepth;
        float inside = holder == Held ? 1f : Mathf.Clamp(1f - outside / FadeDepth, 0f, 1f);
        holder.Modulate = new Color(1f, 1f, 1f, inside);
    }

    private static void Forget(NGridCardHolder holder)
    {
        if (GodotObject.IsInstanceValid(holder) && holder.CardNode is { } card)
        {
            CardTilt.Forget(card);
            ResetHitbox(holder);
        }
    }

    /// <summary>The hitbox of a card that is picked up stays on the table. This puts it back on the card.</summary>
    public static void ResetHitbox(NGridCardHolder holder)
    {
        holder.Hitbox.Scale = Vector2.One;
        holder.Hitbox.Position = -HalfCard;
    }

    /// <summary>Lays a card down at a place on the stage, or picks it up from there.</summary>
    private void PlaceAt(NGridCardHolder holder, Vector2 stage, float scale)
    {
        Vector2 half = holder.GetViewportRect().Size / 2f;
        Vector2 origin = holder.GetParent<Control>().GlobalPosition;
        Vector2 lying = TableView.Lying(scale, stage.Y);
        if (holder == Held)
        {
            Vector2 margin = HalfCard + Vector2.One * SideMargin;
            Vector2 at = (stage + half).Clamp(new Vector2(margin.X, HalfCard.Y + TopMargin), half * 2f - margin);
            holder.Position = at - origin;
            holder.Scale = Vector2.One;
            // The pointer still finds the neighbors, which the large card covers.
            holder.Hitbox.Scale = lying;
            holder.Hitbox.Position = stage + half - at - HalfCard;
            return;
        }
        ResetHitbox(holder);
        holder.Position = stage + half - origin;
        holder.Scale = lying;
        CardTilt.Lean(holder.CardNode, TableView.ShearAt(stage), isSmall: true);
    }
}
