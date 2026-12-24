using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.ProfileScreen;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Profiles as cards with their own aspect. The one in use has a clip, and one without a save is only a place where a
/// card can lie.
/// </summary>
[HarmonyPatch]
internal static class ProfileCards
{
    private const float EmblemSize = 124f;
    private const int InfoSize = 23;
    private const float ClipScale = 1.7f;
    private static readonly MenuCards.Layout Layout = new(new Vector2(348f, 544f), 196f);

    private static readonly Color Pale = new("9fdfe2");
    private static readonly Color PaleText = new("8fbcc4");
    private static readonly Color DeleteColor = new("f2606a");
    private static readonly StringName DefaultColor = "default_color";

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NProfileButton), nameof(NProfileButton._Ready))]
    private static void Print(NProfileButton __instance)
    {
        TextureRect card = __instance.GetNode<TextureRect>("%Background");
        MenuCards.PrintCard(card, Layout, restingValue: 1f).SetShaderParameter("emblem", 1f);
        MenuCards.Place(card, Layout, new Rect2(Vector2.Zero, Layout.Card));

        float middle = MenuCards.Rim + Layout.Picture / 2f;
        Vector2 emblem = Vector2.One * EmblemSize;
        MenuCards.Place(
            __instance.GetNode<Control>("%ProfileIcon"),
            Layout,
            new Rect2(new Vector2(Layout.Card.X / 2f, middle) - emblem / 2f, emblem));

        float top = MenuCards.Rim + Layout.Picture + 14f;
        RichTextLabel title = __instance.GetNode<RichTextLabel>("%Title");
        title.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        title.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        title.AddThemeConstantOverride("outline_size", 0);
        MenuCards.Place(title, Layout, new Rect2(20f, top, Layout.Card.X - 40f, 52f));

        top += 62f;
        float bottom = Layout.Card.Y - MenuCards.Foot - 4f;
        RichTextLabel info = __instance.GetNode<RichTextLabel>("%Info");
        info.AddThemeFontSizeOverride("normal_font_size", InfoSize);
        info.AddThemeFontSizeOverride("bold_font_size", InfoSize);
        MenuCards.Place(info, Layout, new Rect2(20f, top, Layout.Card.X - 40f, bottom - top));

        TextureRect mark = __instance.GetNode<TextureRect>("%CurrentProfileIndicator");
        mark.Texture = null;
        ColorRect clip = Paper.MakeClip(new Vector2(110f, -4f));
        clip.Scale = Vector2.One * ClipScale;
        mark.AddChild(clip);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NProfileButton), nameof(NProfileButton.Initialize))]
    private static void AfterProfile(
        TextureRect ____background, MegaRichTextLabel ____title, MegaRichTextLabel ____description, NProfileIcon ____profileIcon)
    {
        bool isEmpty = ____description.Text == new LocString("main_menu_ui", "PROFILE_SCREEN.BUTTON.empty").GetFormattedText();
        ShaderMaterial card = (ShaderMaterial)____background.Material;
        card.SetShaderParameter("empty", isEmpty ? 1f : 0f);
        card.SetShaderParameter(
            "flat_color", Skin.Flat(MainColor.Of(____profileIcon.GetNode<TextureRect>("Icon").Texture)));
        ____profileIcon.Modulate = isEmpty ? new Color(0.55f, 0.6f, 0.62f, 0.8f) : Colors.White;

        ____title.AddThemeColorOverride(DefaultColor, isEmpty ? Pale : Skin.Ink);
        Paper.PrintText(____description);
        if (isEmpty)
        {
            ____description.Material = null;
            ____description.AddThemeColorOverride(DefaultColor, PaleText);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NDeleteProfileButton), nameof(NDeleteProfileButton._Ready))]
    private static void PrintDelete(NDeleteProfileButton __instance)
    {
        MenuGlyph.Print(__instance.GetNode<TextureRect>("%Icon"), MenuGlyph.Sign.Bin);
        PrintLight(__instance.GetNode<Label>("%MegaLabel"), DeleteColor);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NProfileScreen), nameof(NProfileScreen._Ready))]
    private static void PrintMessage(NProfileScreen __instance)
    {
        Label message = __instance.GetNode<Label>("%ChooseProfileMessage");
        VerbWindow.PrintTitle(message);
        ColorRect strip = new()
        {
            Material = VerbWindow.MakeTitleStrip(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = true,
        };
        message.AddChild(strip);
        strip.SetAnchorsPreset(Control.LayoutPreset.Center);
        strip.OffsetLeft = -380f;
        strip.OffsetTop = -36f;
        strip.OffsetRight = 380f;
        strip.OffsetBottom = 36f;
    }

    private static void PrintLight(Label label, Color color)
    {
        Paper.PrintTitle(label, color);
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        label.AddThemeConstantOverride("outline_size", 8);
    }
}
