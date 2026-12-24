using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;

namespace CsUi;

/// <summary>
/// The cards of one grid that are spread out on the table. Vanilla keeps scrolling a flat grid that nobody sees, and
/// every card is moved from there to its place on the table.
/// </summary>
internal sealed class Spread : LaidCards
{
    // One pixel of the flat grid in units of the table.
    private const float Unit = 0.7f;
    private const float FadeDepth = 90f;

    // Room for eight columns.
    private const float GridWidth = 2300f;
    private const float ScrollbarMargin = 130f;

    // Vanilla's space above and below the rows, in pixels of the flat grid.
    private const float SpaceAbove = 80f;
    private const float Space = 400f;

    // Outside of fights and the map the relics and the sort buttons cover the far side of the table.
    private const float RowsDownBelowRelics = 200f;
    private static readonly float RelicsDepth = TableView.DepthAt(-390f, 0f);

    /// <summary>The grid that vanilla works with reaches from the near side of the screen to the edge of the table.</summary>
    public static readonly float GridHeight = (TableView.FarEdgeDepth - TableView.NearDepth) / Unit;

    private static readonly AccessTools.FieldRef<NCardGrid, List<List<NGridCardHolder>>> RowsOf =
        AccessTools.FieldRefAccess<NCardGrid, List<List<NGridCardHolder>>>("_cardRows");

    private static readonly AccessTools.FieldRef<NCardGrid, bool> NeedsReinit =
        AccessTools.FieldRefAccess<NCardGrid, bool>("_needsReinit");

    public required NCardGrid Grid { get; init; }
    public required Control Scroll { get; init; }

    private float _rowsDown;

    /// <summary>Where vanilla has the cards.</summary>
    public Dictionary<NGridCardHolder, Vector2> Flat { get; } = new();

    public List<List<NGridCardHolder>> Rows => RowsOf(Grid);

    /// <summary>The part of the table that no card is scrolled to, in pixels of the flat grid.</summary>
    public float Covered => IsSliding ? 0f : RowsDownBelowRelics;

    // How much lower than in vanilla the rows are. A few cards lie in the middle of the table.
    private float RowsDown => IsSliding
        ? Mathf.Max((GridHeight - (Scroll.Size.Y - Space - Grid.YOffset)) / 2f - Grid.YOffset, 0f) - SpaceAbove
        : RowsDownBelowRelics;

    // Below the bar at the top and the sort buttons.
    protected override float TopMargin => IsSliding ? 84f : 230f;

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
        Scroll.OffsetLeft = (view.X - GridWidth) / 2f;
        Scroll.OffsetRight = -Scroll.OffsetLeft;
        scrollbar.AnchorBottom = 0f;
        scrollbar.OffsetTop = ScrollbarMargin;
        scrollbar.OffsetBottom = view.Y - ScrollbarMargin;
    }

    /// <summary>
    /// Vanilla has made room for the bar at the top. The cards were created for the size before that, and creating them
    /// again would lose the focus.
    /// </summary>
    public void Refit()
    {
        Fit();
        NeedsReinit(Grid) = false;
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

    public override bool Owns(NCardHolder holder) => holder.GetParent() == Scroll;

    public override void Forget()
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

    public override void Place()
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

    public override void Place(NGridCardHolder holder)
    {
        if (!Flat.TryGetValue(holder, out Vector2 flat))
        {
            return;
        }
        flat += Scroll.GlobalPosition;
        float depth = TableView.NearDepth + (GridHeight - flat.Y - _rowsDown) * Unit;
        float pixels = TableView.Focal / depth;
        float x = (flat.X - holder.GetViewportRect().Size.X / 2f) * Unit + (IsSliding ? TablePan.Station - TableView.Pan : 0f);
        PlaceAt(holder, new Vector2(x * pixels, TableView.RowAt(depth, 0f)), NCardHolder.smallScale.X * Unit * pixels);
        // Cards that slide over the edge of the table fall out of sight.
        float outside = depth + HalfCard.Y * NCardHolder.smallScale.Y * Unit - FarDepth;
        float inside = holder == Held ? 1f : Mathf.Clamp(1f - outside / FadeDepth, 0f, 1f);
        holder.Modulate = new Color(1f, 1f, 1f, inside);
    }
}
