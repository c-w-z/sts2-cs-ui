using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// Shears cards that lie on the table. Positions, hitboxes and the vanilla tweens stay as they are. Cards straighten
/// and get their full face back in the first frame that nobody asks for a shear.
/// </summary>
internal static class CardTilt
{
    private static readonly List<NCard> Tilted = new();
    private static readonly List<NCard> Wanted = new();

    public static void Lean(NCard? card, float shear, bool isSmall = false)
    {
        if (card == null || !card.IsNodeReady())
        {
            return;
        }
        Wanted.Add(card);
        CardPatches.SetSmall(card, isSmall);
        TableView.Shear(card.Body, shear, 0f);
    }

    /// <summary>For cards that go back to the pool, which must not be touched afterwards.</summary>
    public static void Forget(NCard card)
    {
        CardPatches.SetSmall(card, false);
        TableView.Shear(card.Body, 0f, 0f);
        Tilted.Remove(card);
        Wanted.Remove(card);
    }

    public static void EndFrame()
    {
        foreach (NCard card in Tilted)
        {
            if (Wanted.Contains(card))
            {
                continue;
            }
            CardPatches.SetSmall(card, false);
            if (GodotObject.IsInstanceValid(card))
            {
                TableView.Shear(card.Body, 0f, 0f);
            }
        }
        Tilted.Clear();
        Tilted.AddRange(Wanted);
        Wanted.Clear();
    }
}
