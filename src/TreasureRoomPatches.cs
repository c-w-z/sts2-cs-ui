using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The chest stands on the table, and the relics in it are cards.</summary>
[HarmonyPatch]
internal static class TreasureRoomPatches
{
    // On the screen. Vanilla draws relics here at twice their size.
    private const float CardScale = 1.35f;
    private const float SingleCardScale = 1.65f;
    private const float RelicScale = 2f;
    // Clears the bright border of the card.
    private const float TipGap = 20f;
    private const float VotesTop = 8f;
    private const float VotesHeight = 30f;

    private static readonly Color Night = new("09161d");
    private static readonly Color TitleColor = new("9fdfe2");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTreasureRoom), nameof(NTreasureRoom._Ready))]
    private static void BeforeReady(NTreasureRoom __instance)
    {
        ColorRect floor = __instance.GetNode<ColorRect>("ColorRect");
        floor.Color = Night;
        Backdrop.LayTable(__instance, floor.GetIndex() + 1);

        PrintOnDark(__instance.GetNode<Label>("%EmptyLabel"));
        PrintOnDark(__instance.GetNode<Label>("%FightLabel"));
        __instance.GetNode<ColorRect>("%FightBackstop").Color = Night with { A = 0.8f };
    }

    private static void PrintOnDark(Label label)
    {
        Paper.PrintTitle(label, TitleColor);
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        label.AddThemeConstantOverride("outline_size", 14);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), nameof(NTreasureRoomRelicHolder.Initialize))]
    private static void AfterInitialize(NTreasureRoomRelicHolder __instance, RelicModel relic)
    {
        NRelic node = __instance.Relic;
        bool isAlone = __instance.GetParent().GetChildCount() == 1;
        float scale = isAlone ? SingleCardScale : CardScale;

        // The whole card can be clicked. It keeps the middle of the vanilla relic's place.
        Vector2 middle = __instance.Position + __instance.Size / 2f;
        __instance.CustomMinimumSize = SmallCard.Size * scale;
        __instance.Size = __instance.CustomMinimumSize;
        __instance.Position = middle - __instance.Size / 2f;
        __instance.PivotOffset = __instance.Size / 2f;

        // Votes of other players hang below the card instead of over its name.
        __instance.VoteContainer.OffsetLeft = -__instance.Size.X;
        __instance.VoteContainer.OffsetTop = VotesTop;
        __instance.VoteContainer.OffsetBottom = VotesTop + VotesHeight;

        node.Icon.Visible = false;
        node.Outline.Visible = false;
        node.Position = __instance.Size / 2f - node.PivotOffset;
        Control card = WareCard.Make(node, relic.BigIcon, relic.Title.GetFormattedText(), SmallCard.Pattern.Rings);
        card.Position = node.PivotOffset - SmallCard.Size / 2f;
        card.Scale = Vector2.One * scale / RelicScale;
    }

    /// <summary>Tips go next to the card. Vanilla puts them below the icon, where the name of the card is.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
    private static bool BeforeAlignTips(
        NHoverTipSet __instance, NRelic relic, Control ____textHoverTipContainer, Control ____cardHoverTipContainer)
    {
        if (relic.GetParent() is not NTreasureRoomRelicHolder holder)
        {
            return true;
        }
        HoverTipAlignment side = HoverTip.GetHoverTipAlignment(holder);
        __instance.SetAlignment(holder, side);
        Vector2 gap = new(side == HoverTipAlignment.Left ? -TipGap : TipGap, 0f);
        ____textHoverTipContainer.GlobalPosition += gap;
        ____cardHoverTipContainer.GlobalPosition += gap;
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnFocus")]
    private static void AfterFocus(NTreasureRoomRelicHolder __instance) => SetBorder(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnUnfocus")]
    private static void AfterUnfocus(NTreasureRoomRelicHolder __instance) => SetBorder(__instance, false);

    private static void SetBorder(NTreasureRoomRelicHolder holder, bool hasBorder)
    {
        if (WareCard.In(holder.Relic) is { } card)
        {
            SmallCard.SetBorder(card, hasBorder);
        }
    }
}
