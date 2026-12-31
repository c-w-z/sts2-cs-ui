using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The large buttons of the submenus as cards to choose from: a printed picture above a name and a text. Cards that are
/// locked lie face down, and tell how to turn them over.
/// </summary>
[HarmonyPatch]
internal static class MenuCards
{
    /// <summary>The size of a card and the height of its picture.</summary>
    internal readonly record struct Layout(Vector2 Card, float Picture);

    private static readonly Layout Tall = new(new Vector2(320f, 590f), 286f);
    private static readonly Layout Short = new(new Vector2(330f, 462f), 218f);

    // Matches menu_card.gdshader.
    internal const float Rim = 9f;
    internal const float Foot = 27f;

    private const float TitleHeight = 60f;
    private const float Gap = 16f;

    private const float PanelHue = 0.53f;

    // Vanilla lights the card from here to 1.0.
    private const float RestingValue = 0.8f;

#if GAME_111
    private const string PortraitPath = "Icon";
#else
    private const string PortraitPath = "%SubmenuPortrait";
#endif

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName DefaultColor = "default_color";
    private static readonly Shader Card = Skin.LoadShader("menu_card");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSubmenuButton), "ConnectSignals")]
    private static void BeforeTall(NSubmenuButton __instance) => Print(__instance, Tall);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NShortSubmenuButton), "ConnectSignals")]
    private static void BeforeShort(NShortSubmenuButton __instance) => Print(__instance, Short);

    private static void Print(Control button, Layout layout)
    {
        TextureRect panel = button.GetNode<TextureRect>("BgPanel");
        Color color = ColorOf((ShaderMaterial)panel.Material);
        PrintCard(panel, layout, RestingValue).SetShaderParameter(FlatColor, color);
        panel.CustomMinimumSize = Vector2.Zero;
        Place(panel, layout, new Rect2(Vector2.Zero, layout.Card));

        TextureRect portrait = button.GetNode<TextureRect>(PortraitPath);
        ShaderMaterial print = Skin.MakeFilter(Skin.CardPortrait, PictureKind.Menu);
        print.SetShaderParameter(FlatColor, color);
        portrait.Material = print;
        portrait.Scale = Vector2.One;
        portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        Place(portrait, layout, new Rect2(Rim, Rim, layout.Card.X - 2f * Rim, layout.Picture));
#if !GAME_111
        portrait.GetNode<CanvasItem>("Frame").Visible = false;
#endif

        float top = Rim + layout.Picture + 8f;
        Label title = button.GetNode<Label>("%Title");
        Place(title, layout, new Rect2(Gap, top, layout.Card.X - 2f * Gap, TitleHeight));
        RichTextLabel text = button.GetNode<RichTextLabel>("%Description");
        top += TitleHeight + 6f;
        Place(text, layout, new Rect2(Gap + 6f, top, layout.Card.X - 2f * (Gap + 6f), layout.Card.Y - Foot - 6f - top));
    }

    /// <summary>Turns an image into a card. Vanilla keeps the material to light the card and to turn it gray.</summary>
    internal static ShaderMaterial PrintCard(TextureRect image, Layout layout, float restingValue)
    {
        ShaderMaterial material = new() { Shader = Card };
        material.SetShaderParameter("resting", restingValue);
        material.SetShaderParameter("v", restingValue);
        material.SetShaderParameter("s", 1f);
        material.SetShaderParameter("picture", layout.Picture);
        material.SetShaderParameter("border", NCardHighlight.playableColor);
        image.Texture = Skin.BlankSquare;
        image.StretchMode = TextureRect.StretchModeEnum.Scale;
        image.Material = material;
        return material;
    }

    /// <summary>Vanilla turns the hue of one blue panel for every button.</summary>
    private static Color ColorOf(ShaderMaterial panel) =>
        Color.FromHsv(Mathf.PosMod(PanelHue + (float)panel.GetShaderParameter("h"), 1f), 0.74f, 0.86f);

    /// <summary>Puts a part of a card at a place on it. The card lies in the middle of the parent of its parts.</summary>
    internal static void Place(Control part, Layout layout, Rect2 rect)
    {
        part.SetAnchorsPreset(Control.LayoutPreset.Center);
        Vector2 corner = rect.Position - layout.Card / 2f;
        part.OffsetLeft = corner.X;
        part.OffsetTop = corner.Y;
        part.OffsetRight = corner.X + rect.Size.X;
        part.OffsetBottom = corner.Y + rect.Size.Y;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSubmenuButton), nameof(NSubmenuButton.RefreshLabels))]
    private static void AfterTallText(NSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        PrintText(____title, ____description, __instance.IsEnabled);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NShortSubmenuButton), "RefreshLabels")]
    private static void AfterShortText(
        NShortSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        PrintText(____title, ____description, __instance.IsEnabled);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSubmenuButton), "OnEnable")]
    private static void AfterTallTurned(NSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        TurnUp(__instance, ____title, ____description);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NShortSubmenuButton), "OnEnable")]
    private static void AfterShortTurned(
        NShortSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        TurnUp(__instance, ____title, ____description);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSubmenuButton), "OnDisable")]
    private static void AfterTallLocked(NSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        TurnDown(__instance, ____title, ____description);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NShortSubmenuButton), "OnDisable")]
    private static void AfterShortLocked(
        NShortSubmenuButton __instance, MegaLabel ____title, MegaRichTextLabel ____description) =>
        TurnDown(__instance, ____title, ____description);

    private static void TurnUp(CanvasItem button, MegaLabel title, MegaRichTextLabel text)
    {
#if GAME_111
        button.GetNode<CanvasItem>(PortraitPath).SelfModulate = Colors.White;
#endif
        PrintText(title, text, isFaceUp: true);
    }

    private static void TurnDown(CanvasItem button, MegaLabel title, MegaRichTextLabel text)
    {
#if GAME_111
        // The back of the card has a lock of its own.
        button.GetNode<CanvasItem>("%Lock").Visible = false;
        button.GetNode<CanvasItem>(PortraitPath).SelfModulate = Colors.Transparent;
#endif
        // The back of the card is dark enough.
        button.Modulate = Colors.White;
        PrintText(title, text, isFaceUp: false);
    }

    private static void PrintText(MegaLabel title, MegaRichTextLabel text, bool isFaceUp)
    {
        Paper.PrintTitle(title, isFaceUp ? Skin.Ink : Skin.LightTitle);
        // The bold font is wider than the one that vanilla measured.
        title.SetTextAutoSize(title.Text);
        Paper.PrintText(text);
        if (!isFaceUp)
        {
            text.Material = null;
            text.AddThemeColorOverride(DefaultColor, Skin.LightText);
        }
    }

#if !GAME_111
    /// <summary>The back of the card has a lock of its own.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSubmenuPortrait), nameof(NSubmenuPortrait.SetLocked))]
    private static void AfterLocked(NSubmenuPortrait __instance, TextureRect ____lock)
    {
        ____lock.Visible = false;
        __instance.SelfModulate = Colors.Transparent;
    }
#endif
}
