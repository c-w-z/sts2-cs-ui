using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace CsUi;

/// <summary>
/// Relics as small cards. They are the vanilla relic buttons with a card behind the icon, so counters, flashes, hover
/// tips and clicks keep working.
/// </summary>
internal static class RelicCards
{
    private static readonly Color VanillaOutline = new(0f, 0f, 0f, 0.501961f);

    private static readonly ConditionalWeakTable<NRelicInventoryHolder, Relic> Relics = new();

    private sealed record Relic(SmallCard Card, Material VanillaIcon, ShaderMaterial PrintedIcon);

    public static void SetOnTable(NRelicInventory inventory, bool isOnTable)
    {
        if (!isOnTable)
        {
            foreach (NRelicInventoryHolder holder in inventory.RelicNodes)
            {
                if (Relics.TryGetValue(holder, out Relic? relic) && relic.Card.IsShown)
                {
                    PutBack(holder, relic);
                }
            }
        }
        inventory.QueueSort();
        // The list of other players hangs below the relics.
        inventory.EmitSignal(NRelicInventory.SignalName.RelicsChanged);
    }

    public static void Update(NRelicInventory inventory, float delta)
    {
        if (!FarSide.IsOnTable)
        {
            return;
        }
        for (int i = 0; i < inventory.RelicNodes.Count; i++)
        {
            NRelicInventoryHolder holder = inventory.RelicNodes[i];
            if (!holder.IsNodeReady())
            {
                continue;
            }
            if (!Relics.TryGetValue(holder, out Relic? relic))
            {
                relic = Make(holder);
                Relics.Add(holder, relic);
            }
            if (!relic.Card.IsShown)
            {
                LayOut(holder, relic);
            }
            relic.Card.Lie(FarSide.PlaceOfRelic(i), FarSide.Scale, delta);
        }
    }

    public static SmallCard? CardOf(NRelicInventoryHolder holder) =>
        Relics.TryGetValue(holder, out Relic? relic) ? relic.Card : null;

    private static Relic Make(NRelicInventoryHolder holder)
    {
        RelicModel model = holder.Relic.Model;
        Color color = PrintColor(model.Rarity);
        SmallCard card = new(holder, holder.GetNode<Label>("%AmountLabel").GetThemeFont("font"));
        card.Print(model.Title.GetFormattedText(), color, SmallCard.Pattern.Rings);
        holder.Focused += _ => card.IsHeld = true;
        holder.Unfocused += _ => card.IsHeld = false;
        return new Relic(card, holder.Relic.Icon.Material, SmallCard.IconPrint(color));
    }

    private static void LayOut(NRelicInventoryHolder holder, Relic relic)
    {
        relic.Card.IsShown = true;
        holder.Relic.Position = SmallCard.PrintMiddle - holder.Relic.Size / 2f;
        SetIcon(holder.Relic, relic.PrintedIcon, Skin.Ink);
    }

    private static void PutBack(NRelicInventoryHolder holder, Relic relic)
    {
        relic.Card.IsShown = false;
        holder.Relic.Position = Vector2.Zero;
        holder.Scale = Vector2.One;
        holder.PivotOffset = holder.CustomMinimumSize / 2f;
        holder.ZIndex = 0;
        SetIcon(holder.Relic, relic.VanillaIcon, VanillaOutline);
    }

    private static void SetIcon(NRelic relic, Material material, Color outline)
    {
        relic.Icon.Material = material;
        // Vanilla keeps the state of a relic in the material.
        relic.Model.UpdateTexture(relic.Icon);
        relic.Outline.SelfModulate = outline;
    }

    private static Color PrintColor(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Common => new Color("6f93a6"),
        RelicRarity.Uncommon => new Color("1fa9c9"),
        RelicRarity.Rare => new Color("d9ab14"),
        RelicRarity.Shop => new Color("dd7a2e"),
        RelicRarity.Event => new Color("2fae74"),
        RelicRarity.Ancient => new Color("9a48e8"),
        _ => new Color("938d74"),
    };
}

/// <summary>Moves the tips of a relic below the card that is held up.</summary>
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
internal static class RelicTipPatch
{
    private static void Postfix(NRelic relic, Control ____textHoverTipContainer, Control ____cardHoverTipContainer)
    {
        if (FarSide.IsOnTable && relic.GetParent() is NRelicInventoryHolder holder && RelicCards.CardOf(holder) is { } card)
        {
            Vector2 down = new(0f, card.BelowHeld.Y - ____textHoverTipContainer.GlobalPosition.Y);
            ____textHoverTipContainer.GlobalPosition += down;
            ____cardHoverTipContainer.GlobalPosition += down;
        }
    }
}
