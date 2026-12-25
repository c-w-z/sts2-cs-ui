using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CsUi;

/// <summary>
/// Leads the focus of controllers through the rows of a long page. By itself it would jump to things that lie over the
/// rows below the visible part, or behind the page.
/// </summary>
internal static class FocusRows
{
    /// <summary>
    /// The last row leads to a control below. Without one the focus stays there. The left end of every row can lead to
    /// something next to the page.
    /// </summary>
    public static void Link(List<List<Control>> rows, Control? below, Control? left = null)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            List<Control> row = rows[i];
            for (int j = 0; j < row.Count; j++)
            {
                Control entry = row[j];
                Link(
                    entry,
                    i > 0 ? Nearest(rows[i - 1], entry) : entry,
                    i < rows.Count - 1 ? Nearest(rows[i + 1], entry) : below ?? entry,
                    j > 0 ? row[j - 1] : left ?? entry,
                    j < row.Count - 1 ? row[j + 1] : entry);
            }
        }
    }

    public static void Link(Control control, Control top, Control bottom, Control left, Control right)
    {
        control.FocusNeighborTop = top.GetPath();
        control.FocusNeighborBottom = bottom.GetPath();
        control.FocusNeighborLeft = left.GetPath();
        control.FocusNeighborRight = right.GetPath();
    }

    /// <summary>The rows that a container has laid its children in.</summary>
    public static IEnumerable<List<Control>> In(Control list) => list.GetChildren().OfType<Control>()
        .Where(entry => !entry.IsQueuedForDeletion())
        .GroupBy(entry => entry.Position.Y)
        .OrderBy(row => row.Key)
        .Select(row => row.OrderBy(entry => entry.Position.X).ToList());

    private static Control Nearest(List<Control> row, Control entry)
    {
        float middle = entry.GetGlobalRect().GetCenter().X;
        return row.MinBy(other => Mathf.Abs(other.GetGlobalRect().GetCenter().X - middle))!;
    }
}
