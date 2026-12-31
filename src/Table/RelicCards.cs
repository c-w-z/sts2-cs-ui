using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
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

    // The left side of the counter, from the right side of the icon. On cards it is where the next card does not cover it.
    private const float CounterRight = 74f;
    private const float VanillaCounterRight = 36f;
    private const float CounterWidth = 32f;

    // Seconds that a relic comes out of the pile when it does something.
    private const float FlashTime = 1f;

    private static readonly List<RelicModel> Piled = new();

    public static RelicPile? Pile { get; set; }

    private sealed record Relic(SmallCard Card, Material VanillaIcon, ShaderMaterial PrintedIcon)
    {
        public bool IsFocused { get; set; }
        public float FlashLeft { get; set; }
    }

    public static void SetOnTable(NRelicInventory inventory, bool isOnTable)
    {
        if (!isOnTable)
        {
            Pile!.Hide();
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

    /// <summary>These relics are never in the pile.</summary>
    public static int CountersIn(NRelicInventory inventory)
    {
        int count = 0;
        foreach (NRelicInventoryHolder holder in inventory.RelicNodes)
        {
            count += holder.IsNodeReady() && holder.Relic.Model.ShowCounter ? 1 : 0;
        }
        return count;
    }

    public static void Update(NRelicInventory inventory, float delta)
    {
        if (!FarSide.IsOnTable || Pile == null)
        {
            return;
        }
        Piled.Clear();
        int laid = FarSide.IsPiled ? 1 : 0;
        int flashing = 0;
        Vector2 pile = FarSide.PlaceOfRelic(0);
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
            bool isPiled = FarSide.IsPiled && !holder.Relic.Model.ShowCounter;
            relic.FlashLeft = Mathf.Max(relic.FlashLeft - delta, 0f);
            relic.Card.IsHeld = relic.IsFocused;
            Vector2 place = isPiled ? pile : FarSide.PlaceOfRelic(laid++);
            bool isVisible = true;
            if (isPiled)
            {
                (place, isVisible) = Pile.PlaceOf(Piled.Count, pile);
                Piled.Add(holder.Relic.Model);
                if (relic.FlashLeft > 0f && !Pile.IsOpen)
                {
                    relic.Card.IsHeld = true;
                    place = pile + new Vector2(SmallCard.Size.X * SmallCard.LiftedScale * flashing++, 0f);
                }
            }
            relic.Card.Lie(place, delta);
            holder.Modulate = isVisible || relic.Card.IsHeld || !relic.Card.IsAtRest ? Colors.White : Colors.Transparent;
            holder.MouseFilter = isPiled && !Pile.IsOpen ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
        }
        Pile.Update(Piled, pile, delta);
    }

    public static SmallCard? CardOf(NRelicInventoryHolder holder) =>
        Relics.TryGetValue(holder, out Relic? relic) ? relic.Card : null;

    private static Relic Make(NRelicInventoryHolder holder)
    {
        RelicModel model = holder.Relic.Model;
        Color color = MainColor.Of(model.BigIcon);
        SmallCard card = new(holder, holder.GetNode<Label>("%AmountLabel").GetThemeFont("font")) { KeepsItsPlace = true };
        card.Print(model.Title.GetFormattedText(), color, Ground.Planks);
        Relic relic = new(card, holder.Relic.Icon.Material, SmallCard.IconPrint(color, PictureKind.Relic));
        holder.Focused += _ => relic.IsFocused = true;
        holder.Unfocused += _ => relic.IsFocused = false;
        void Flash(RelicModel flashed, IEnumerable<Creature> targets) => relic.FlashLeft = FlashTime;
        model.Flashed += Flash;
        holder.TreeExiting += () => model.Flashed -= Flash;
        return relic;
    }

    private static void LayOut(NRelicInventoryHolder holder, Relic relic)
    {
        relic.Card.IsShown = true;
        holder.Relic.Position = SmallCard.PrintMiddle - holder.Relic.Size / 2f;
        SetIcon(holder.Relic, relic.PrintedIcon, Skin.Ink);
        PlaceAmount(holder, -CounterRight, -CounterRight + CounterWidth, HorizontalAlignment.Left, Control.GrowDirection.End);
    }

    private static void PlaceAmount(
        NRelicInventoryHolder holder, float left, float right, HorizontalAlignment alignment, Control.GrowDirection direction)
    {
        Label amount = holder.GetNode<Label>("%AmountLabel");
        (amount.OffsetLeft, amount.OffsetRight) = (left, right);
        amount.HorizontalAlignment = alignment;
        amount.GrowHorizontal = direction;
    }

    private static void PutBack(NRelicInventoryHolder holder, Relic relic)
    {
        relic.Card.IsShown = false;
        holder.Relic.Position = Vector2.Zero;
        holder.Scale = Vector2.One;
        holder.PivotOffset = holder.CustomMinimumSize / 2f;
        Layers.Return(holder);
        holder.Modulate = Colors.White;
        holder.MouseFilter = Control.MouseFilterEnum.Stop;
        SetIcon(holder.Relic, relic.VanillaIcon, VanillaOutline);
        PlaceAmount(holder, -VanillaCounterRight, -VanillaCounterRight + CounterWidth, HorizontalAlignment.Right, Control.GrowDirection.Begin);
    }

    private static void SetIcon(NRelic relic, Material material, Color outline)
    {
        relic.Icon.Material = material;
        // Vanilla keeps the state of a relic in the material.
        relic.Model.UpdateTexture(relic.Icon);
        relic.Outline.SelfModulate = outline;
    }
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
