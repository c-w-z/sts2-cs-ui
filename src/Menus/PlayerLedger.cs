using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;

namespace CsUi;

[HarmonyPatch(typeof(NMultiplayerPlayerExpandedState))]
internal static class PlayerLedger
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NMultiplayerPlayerExpandedState._Ready))]
    private static void Frame(NMultiplayerPlayerExpandedState __instance, Player ____player)
    {
        ColorRect window = VerbWindow.Open(__instance, 86f);
        window.OffsetLeft = 188f;
        window.OffsetRight = -188f;
        window.OffsetTop = 90f;
        window.OffsetBottom = -94f;
        VerbWindow.EngraveChart(window, 740f);
        VerbWindow.HangTile(window, ____player.Character.IconTexture, Skin.Flat(____player.Character.CardPool.DeckEntryCardColor), PictureKind.Character);

        // Keep the heading fixed while a large inventory scrolls, including controller focus changes.
        MarginContainer margin = __instance.GetNode<MarginContainer>("ScreenContents");
        margin.AddThemeConstantOverride("margin_top", 196);
        margin.AddThemeConstantOverride("margin_bottom", 124);
        Control column = margin.GetNode<Control>("Container");
        Control heading = column.GetNode<Control>("MarginContainer");
        heading.Reparent(window, false);
        heading.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        heading.OffsetLeft = 76f;
        heading.OffsetRight = -76f;
        heading.AddThemeConstantOverride("margin_top", 10);
        column.GetNode<Control>("Spacer").Hide();
        ScrollContainer scroll = new()
        {
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        margin.AddChild(scroll);
        column.Reparent(scroll, false);
        column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NMultiplayerPlayerExpandedState._Ready))]
    private static void Print(NMultiplayerPlayerExpandedState __instance)
    {
        foreach (string path in new[] { "%PlayerNameLabel", "%CardsHeader", "%PotionsHeader", "%RelicsHeader" })
        {
            RichTextLabel label = __instance.GetNode<RichTextLabel>(path);
            label.AddThemeColorOverride("default_color", Skin.LightTitle);
            label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
            label.Text = label.Text.Replace("[gold]", "[color=#b4e4e6]").Replace("[/gold]", "[/color]");
        }
        foreach (NDeckHistoryEntry card in __instance.GetNode<Control>("%CardContainer").GetChildren())
        {
            Paper.PrintTitle(card.GetNode<Label>("%Label"), card.Card.IsUpgraded ? PaperWidgets.Hover : Aspects.NumberColor);
        }
    }
}
