using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// What the game and other mods play on a card: afflictions, and the effects of cards that change or burn. They cut it out
/// with a white card, which makes a group. A card on the table is a group itself, and Godot cannot draw one in another: the
/// white card would be seen. There the effects are cut along the rectangle of that white card, which is not drawn.
/// </summary>
internal static class CardEffects
{
    private readonly record struct Cut(Control Mask, Action AfterDraw);

    private static readonly ConditionalWeakTable<NCard, List<Cut>> Cuts = new();

    /// <summary>The pool of the game cuts the signals of a card, so this is needed for every card that comes out of it.</summary>
    public static void Watch(NCard card)
    {
        SetSmall(card, false);
        foreach (Node container in (ReadOnlySpan<Node>)[card.GetNode("%OverlayContainer"), card.GetNode("%CardVfxContainer")])
        {
            container.ChildEnteredTree += effect =>
            {
                if (CardPatches.IsSmall(card))
                {
                    CutIn(effect, Cuts.GetOrCreateValue(card));
                }
            };
            // Some effects go on elsewhere when the card is gone.
            container.ChildExitingTree += effect => Release(card, effect);
        }
    }

    public static void SetSmall(NCard card, bool isSmall)
    {
        Release(card, null);
        if (isSmall)
        {
            List<Cut> cuts = Cuts.GetOrCreateValue(card);
            CutIn(card.OverlayContainer, cuts);
            CutIn(card.CardVfxContainer, cuts);
        }
    }

    /// <summary>
    /// The color of a mask itself also fades what it cuts out, but only as a group. Call it every frame for a small card.
    /// </summary>
    public static void Update(NCard card)
    {
        if (!Cuts.TryGetValue(card, out List<Cut>? cuts))
        {
            return;
        }
        foreach (Cut cut in cuts)
        {
            if (GodotObject.IsInstanceValid(cut.Mask))
            {
                Fade(cut.Mask);
            }
        }
    }

    private static void Fade(Control mask)
    {
        if (mask.ClipChildren == CanvasItem.ClipChildrenMode.Only)
        {
            RenderingServer.CanvasItemSetModulate(mask.GetCanvasItem(), mask.Modulate * mask.SelfModulate);
        }
    }

    private static void CutIn(Node node, List<Cut> cuts)
    {
        if (node is Control { ClipChildren: not CanvasItem.ClipChildrenMode.Disabled } mask)
        {
            // Godot sets both again whenever it draws the control.
            void AfterDraw()
            {
                if (mask.ClipChildren == CanvasItem.ClipChildrenMode.Only)
                {
                    RenderingServer.CanvasItemClear(mask.GetCanvasItem());
                }
                RenderingServer.CanvasItemSetClip(mask.GetCanvasItem(), true);
            }
            cuts.Add(new Cut(mask, AfterDraw));
            mask.Draw += AfterDraw;
            RenderingServer.CanvasItemSetCanvasGroupMode(mask.GetCanvasItem(), RenderingServer.CanvasGroupMode.Disabled);
            Fade(mask);
            mask.QueueRedraw();
        }
        for (int i = 0; i < node.GetChildCount(); i++)
        {
            CutIn(node.GetChild(i), cuts);
        }
    }

    /// <summary>Draws the masks in an effect, or in all of them, as usual again.</summary>
    private static void Release(NCard card, Node? effect)
    {
        if (!Cuts.TryGetValue(card, out List<Cut>? cuts))
        {
            return;
        }
        for (int i = cuts.Count - 1; i >= 0; i--)
        {
            Control mask = cuts[i].Mask;
            bool isValid = GodotObject.IsInstanceValid(mask);
            if (isValid && effect != null && effect != mask && !effect.IsAncestorOf(mask))
            {
                continue;
            }
            if (isValid)
            {
                mask.Draw -= cuts[i].AfterDraw;
                RenderingServer.CanvasItemSetCanvasGroupMode(
                    mask.GetCanvasItem(), (RenderingServer.CanvasGroupMode)mask.ClipChildren);
                RenderingServer.CanvasItemSetModulate(mask.GetCanvasItem(), mask.Modulate);
                mask.QueueRedraw();
            }
            cuts.RemoveAt(i);
        }
    }
}
