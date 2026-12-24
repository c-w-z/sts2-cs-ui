using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;

namespace CsUi;

/// <summary>
/// The cards of one grid that are spread out on the table. Vanilla keeps scrolling a flat grid that nobody sees, and
/// every card is moved from there to its place on the table. The hovered card is picked up.
/// </summary>
internal sealed class Spread
{
    // One pixel of the flat grid in units of the table.
    private const float Unit = 0.7f;
    private const float FadeDepth = 90f;

    // Half of an upright card.
    private static readonly Vector2 HalfCard = new(150f, 211f);
    private const float SideMargin = 14f;

    // How much lower than in vanilla the rows are, in pixels of the flat grid. Outside of fights and the map the relics
    // and the sort buttons cover the far side of the table.
    private const float RowsDownOnTable = -80f;
    private const float RowsDownBelowRelics = 200f;
    private static readonly float RelicsDepth = TableView.DepthAt(-390f, 0f);

    // Cards that are picked up stay below the bar at the top and the sort buttons.
    private const float TopMargin = 84f;
    private const float TopMarginBelowRelics = 230f;

    /// <summary>The grid that vanilla works with reaches from the near side of the screen to the edge of the table.</summary>
    public static readonly float GridHeight = (TableView.FarEdgeDepth - TableView.NearDepth) / Unit;

    private static readonly AccessTools.FieldRef<NCardGrid, List<List<NGridCardHolder>>> RowsOf =
        AccessTools.FieldRefAccess<NCardGrid, List<List<NGridCardHolder>>>("_cardRows");

    public required Control Screen { get; init; }
    public required NCardGrid Grid { get; init; }
    public required Control Scroll { get; init; }

    /// <summary>Whether the cards lie on the table of the run, and not on one of their own.</summary>
    public required bool IsSliding { get; init; }

    /// <summary>Buttons and labels, which do not lie on the table.</summary>
    public required CanvasItem[] Controls { get; init; }

    /// <summary>Where vanilla has the cards.</summary>
    public Dictionary<NGridCardHolder, Vector2> Flat { get; } = new();
    public NGridCardHolder? Held { get; set; }

    public bool IsAlive => GodotObject.IsInstanceValid(Screen) && Screen.IsInsideTree();
    public List<List<NGridCardHolder>> Rows => RowsOf(Grid);
    public float RowsDown => IsSliding ? RowsDownOnTable : RowsDownBelowRelics;

    // Cards farther away than this are out of sight.
    private float FarDepth => IsSliding ? TableView.FarEdgeDepth : RelicsDepth;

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

    /// <summary>The cards go back to a pool, where nothing may be left of their place on the table.</summary>
    public void Forget()
    {
        foreach (List<NGridCardHolder> row in Rows)
        {
            foreach (NGridCardHolder holder in row)
            {
                if (GodotObject.IsInstanceValid(holder) && holder.CardNode is { } card)
                {
                    CardTilt.Forget(card);
                    ResetHitbox(holder);
                }
            }
        }
        Flat.Clear();
        Held = null;
    }

    /// <summary>The hitbox of a card that is picked up stays on the table. This puts it back on the card.</summary>
    public static void ResetHitbox(NGridCardHolder holder)
    {
        holder.Hitbox.Scale = Vector2.One;
        holder.Hitbox.Position = -HalfCard;
    }

    public void Place()
    {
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
        Vector2 half = holder.GetViewportRect().Size / 2f;
        Vector2 origin = Scroll.GlobalPosition;
        flat += origin;
        float depth = TableView.NearDepth + (GridHeight - flat.Y - RowsDown) * Unit;
        float pixels = TableView.Focal / depth;
        float x = (flat.X - half.X) * Unit + (IsSliding ? TablePan.Station - TableView.Pan : 0f);
        Vector2 stage = new(x * pixels, TableView.RowAt(depth, 0f));
        Vector2 lying = TableView.Lying(NCardHolder.smallScale.X * Unit * pixels, stage.Y);
        if (holder == Held)
        {
            Vector2 margin = HalfCard + Vector2.One * SideMargin;
            float top = HalfCard.Y + (IsSliding ? TopMargin : TopMarginBelowRelics);
            Vector2 at = (stage + half).Clamp(new Vector2(margin.X, top), half * 2f - margin);
            holder.Position = at - origin;
            holder.Scale = Vector2.One;
            holder.Modulate = Colors.White;
            // The pointer still finds the neighbors, which the large card covers.
            holder.Hitbox.Scale = lying;
            holder.Hitbox.Position = stage + half - at - HalfCard;
            return;
        }
        ResetHitbox(holder);
        holder.Position = stage + half - origin;
        holder.Scale = lying;
        // Cards that slide over the edge of the table fall out of sight.
        float outside = depth + HalfCard.Y * NCardHolder.smallScale.Y * Unit - FarDepth;
        float inside = Mathf.Clamp(1f - outside / FadeDepth, 0f, 1f);
        holder.Modulate = new Color(1f, 1f, 1f, inside);
        CardTilt.Lean(holder.CardNode, TableView.ShearAt(stage), isSmall: true);
    }
}
