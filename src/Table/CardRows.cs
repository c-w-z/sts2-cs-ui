using System;
using System.Collections.Generic;
using Godot;

namespace CsUi;

/// <summary>
/// Places for small cards in rows on the table, in stage pixels. The columns run away from the player like all lines on
/// the table, so near rows are a little wider, and their cards larger. When there is not enough room, every row first
/// covers the names of the row behind it, and then the cards of a row cover each other, so that their pictures stay
/// visible.
/// </summary>
internal static class CardRows
{
    /// <summary>From one card to the next one, at the far edge of the table.</summary>
    public const float Pitch = 97.7f;

    /// <summary>The least that is visible of a card, from its left side.</summary>
    public const float MinPitch = 58f;

    public const float Gap = 9f;
    private const float PitchStep = 3f;

    // The part of a card above its name, with the border of the next card.
    private const float PrintHeight = 88f;

    /// <summary>
    /// Where rows can be. The sides are the middle of the first card and the furthest one of the last card. The first row
    /// can begin further to the right, next to other cards whose names are not covered.
    /// </summary>
    public readonly record struct Region(
        float FirstRow, float Limit, Func<float, float> Left, Func<float, float> Right, float? FirstLeft = null);

    public static float HeightAt(float row) => HeightAt(row, SmallCard.Size.Y);

    private static float HeightAt(float row, float height) => height * TableView.ScaleAt(row) * TableView.FlatnessAt(row);

    /// <summary>From the middle of a card to its side.</summary>
    public static float HalfWidthAt(float row) => SmallCard.Size.X / 2f * TableView.ScaleAt(row);

    public static float Next(float row) => row + HeightAt(row) + Gap;

    /// <summary>How far apart cards are in a row, from their distance at the far edge.</summary>
    public static float PitchAt(float row, float pitch) => pitch * TableView.ScaleAt(row);

    /// <summary>
    /// Adds places for some cards, first in one region and then in another one. Returns false and adds nothing if there is
    /// no room for them.
    /// </summary>
    public static bool Lay(List<Vector2> places, int count, Region region, Region? more = null, float minPitch = MinPitch)
    {
        if (TryLay(places, count, region, more, Pitch, coversNames: false))
        {
            return true;
        }
        for (float pitch = Pitch; pitch >= minPitch; pitch -= PitchStep)
        {
            if (TryLay(places, count, region, more, pitch, coversNames: true))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TryLay(
        List<Vector2> places, int count, Region region, Region? more, float pitch, bool coversNames)
    {
        int first = places.Count;
        int end = first + count;
        Fill(places, end, region, pitch, coversNames);
        if (places.Count < end && more is { } next)
        {
            Fill(places, end, next, pitch, coversNames);
        }
        if (places.Count == end)
        {
            return true;
        }
        places.RemoveRange(first, places.Count - first);
        return false;
    }

    /// <summary>Adds places until there are enough of them or the region is full.</summary>
    private static void Fill(List<Vector2> places, int enough, Region region, float pitch, bool coversNames)
    {
        float row = region.FirstRow;
        float? left = region.FirstLeft;
        while (row + HeightAt(row) / 2f <= region.Limit)
        {
            float end = region.Right(row);
            float step = PitchAt(row, pitch);
            for (float x = left ?? region.Left(row); x <= end; x += step)
            {
                if (places.Count == enough)
                {
                    return;
                }
                places.Add(new Vector2(x, row));
            }
            row = coversNames && left == null ? row + HeightAt(row, PrintHeight) : Next(row);
            left = null;
        }
    }
}
