using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The small entries below the large cards of the compendium, as the same cards lying on their side.</summary>
[HarmonyPatch]
internal static class CompendiumEntries
{
    private static readonly MenuCards.Layout Card = new(new Vector2(262f, 184f), 106f);

    // The hue of the stone in the image of vanilla, before it turns it.
    private const float PanelHue = 0.29f;

    private const float RestingValue = 0.8f;
    private const float IconSize = 98f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCompendiumBottomButton), "ConnectSignals")]
    private static void Print(NCompendiumBottomButton __instance)
    {
        TextureRect panel = __instance.GetNode<TextureRect>("BgPanel");
        ShaderMaterial stone = (ShaderMaterial)panel.Material;
        Color color = Color.FromHsv(Mathf.PosMod(PanelHue + (float)stone.GetShaderParameter("h"), 1f), 0.7f, 0.95f);
        ShaderMaterial card = MenuCards.PrintCard(panel, Card, RestingValue);
        card.SetShaderParameter("flat_color", color);
        MenuCards.Place(panel, Card, new Rect2(Vector2.Zero, Card.Card));

        TextureRect icon = __instance.GetNode<TextureRect>("Icon");
        icon.Material = SmallCard.IconPrint(color, PictureKind.Menu);
        icon.CustomMinimumSize = Vector2.Zero;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        MenuCards.Place(icon, Card, new Rect2(
            MenuCards.Rim, MenuCards.Rim + (Card.Picture - IconSize) / 2f, Card.Card.X - 2f * MenuCards.Rim, IconSize));
        MenuCards.Place(__instance.GetNode<Label>("Label"), Card, new Rect2(
            18f, MenuCards.Rim + Card.Picture + 3f, Card.Card.X - 36f, 42f));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCompendiumBottomButton), "RefreshLabels")]
    private static void PrintName(MegaLabel ____label)
    {
        Paper.PrintTitle(____label, Skin.Ink);
        ____label.SetTextAutoSize(____label.Text);
    }
}
