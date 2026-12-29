using System;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The mods as a window with a list, next to a sheet of paper that describes the chosen one.</summary>
[HarmonyPatch]
internal static class ModdingWindow
{
    private const float Head = 88f;
    private const int TitleSize = 34;
    private const float ScrollbarInset = 34f;
    private static readonly Color BookColor = new("a452f2");
    // Pale, because vanilla tints the names of mods that failed or are disabled.
    private static readonly Color RowText = new("dcf1f0");

    private static readonly Vector2 ClipPosition = new(20f, -22f);
    private static readonly Vector2 PillInset = new(3f, 8f);
    private const float NoticeMargin = 28f;
    private const float SheetWidth = 666f;
    private const float SheetMargin = 34f;
    private const float TextBelowImage = 498f;
    private const float TextBelowTitle = 118f;

    private static readonly StyleBoxFlat Row = MakeRow();
    private static Texture2D? cover;

    // Both builds have the same version, so this line is the only way for a player to see which one is loaded.
#if GAME_111
    private const string Game = "0.111 (public)";
#else
    private const string Game = "0.115 (public-beta)";
#endif

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NModdingScreen), nameof(NModdingScreen._Ready))]
    private static void BeforeScreen(NModdingScreen __instance)
    {
        StyleBoxEmpty empty = new();
        Control list = __instance.GetNode<Control>("ModsBorder");
        list.AddThemeStyleboxOverride("panel", empty);
        ColorRect window = SettingsWindow.MakeWindow(Head, BookColor, glyph: 1);
        list.AddChild(window);
        list.MoveChild(window, 0);
        window.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        window.OffsetLeft = -20f;
        window.OffsetTop = -Head;
        window.OffsetRight = 56f;
        window.OffsetBottom = 14f;

        RichTextLabel title = __instance.GetNode<RichTextLabel>("%InstalledModsTitle");
        SettingsWindow.PrintLight(title, Skin.LightTitle);
        // Vanilla has room for two lines, the head of the window only for one.
        title.AddThemeFontSizeOverride("normal_font_size", TitleSize);
        title.AutowrapMode = TextServer.AutowrapMode.Off;
        title.FitContent = false;
        title.VerticalAlignment = VerticalAlignment.Center;
        title.OffsetLeft = 26f;
        title.OffsetTop = -Head;
        title.OffsetBottom = 0f;
        PrintButton(__instance.GetNode<Control>("%GetModsButton"));
        PrintButton(__instance.GetNode<Control>("%MakeModsButton"));

        Control scrollbar = __instance.GetNode<Control>("%ModsScrollContainer/Scrollbar");
        scrollbar.OffsetTop += ScrollbarInset + 8f;
        scrollbar.OffsetBottom -= ScrollbarInset;

        Control info = __instance.GetNode<Control>("%ModInfoContainer");
        info.AddThemeStyleboxOverride("panel", empty);
        ColorRect sheet = Paper.Make();
        info.AddChild(sheet);
        info.MoveChild(sheet, 0);
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        TextureRect picture = info.GetNode<TextureRect>("ModImage");
        picture.OffsetLeft = SheetMargin;
        picture.AddChild(Paper.MakeClip(ClipPosition));
        picture.Visible = false;
        RichTextLabel name = info.GetNode<RichTextLabel>("ModTitle");
        name.OffsetLeft = SheetMargin;
        name.OffsetRight = SheetWidth - SheetMargin;
        name.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        name.AddThemeColorOverride("default_color", Skin.Ink);
        name.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        name.AddThemeConstantOverride("outline_size", 0);
        RichTextLabel description = info.GetNode<RichTextLabel>("ModDescription");
        description.OffsetLeft = SheetMargin;
        Paper.PrintText(description);
        PrintScrollbar(description.GetVScrollBar());

        RichTextLabel notice = __instance.GetNode<RichTextLabel>("%PendingChangesLabel");
        notice.AddThemeColorOverride("default_color", Paper.Warning);
        notice.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        ColorRect slip = Paper.Make();
        slip.ShowBehindParent = true;
        notice.AddChild(slip);
        notice.VisibilityChanged += FitSlip;
        notice.Finished += FitSlip;
        FitSlip();

        void FitSlip()
        {
            float width = notice.GetContentWidth() + 2f * NoticeMargin;
            slip.Position = new Vector2((notice.Size.X - width) / 2f, -4f);
            slip.Size = new Vector2(width, notice.Size.Y + 8f);
        }
    }

    // Most mods have no image, which would leave a hole in the middle of the sheet. Vanilla looks for images only in the
    // PCK of a mod, and this mod has none.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NModInfoContainer), nameof(NModInfoContainer.Fill))]
    private static void AfterFill(
        Mod mod, MegaRichTextLabel ____title, TextureRect ____image, MegaRichTextLabel ____description)
    {
        if (mod.manifest?.id == "CsUi")
        {
            ____title.Text = LocalName(mod.manifest);
            ____image.Texture = cover ??= LicensedArt.Load("cover");
            string version = $"[gold]Version[/gold]: {mod.manifest.version}";
            ____description.Text = ____description.Text.Replace(version, $"{version}\n[gold]Game[/gold]: {Game}")
                + "\n" + LoadChangelog();
        }

        ____image.Visible = ____image.Texture != null;
        ____description.OffsetTop = ____image.Visible ? TextBelowImage : TextBelowTitle;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NModInfoContainer), nameof(NModInfoContainer.Clear))]
    private static void AfterClear(TextureRect ____image) => ____image.Visible = false;

    // The manifest has room for only one name, and other code reads it from there, so only the labels change.
    private static string LocalName(ModManifest manifest) => LocManager.Instance.Language switch
    {
        "zhs" => "密教模拟器 UI",
        "zht" => "密教模擬器 UI",
        _ => manifest.name!,
    };

    private static string LoadChangelog()
    {
        bool isChinese = LocManager.Instance.Language.StartsWith("zh", StringComparison.Ordinal);
        string name = isChinese ? "changelog/zh" : "changelog/en";
        using Stream stream = typeof(ModdingWindow).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded text '{name}' is missing.");
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    private static void PrintScrollbar(VScrollBar scrollbar)
    {
        scrollbar.AddThemeStyleboxOverride("scroll", MakeBar(new Color("a88c5c", 0.25f)));
        scrollbar.AddThemeStyleboxOverride("grabber", MakeBar(new Color("a88c5c")));
        scrollbar.AddThemeStyleboxOverride("grabber_highlight", MakeBar(new Color("4fa3a6")));
        scrollbar.AddThemeStyleboxOverride("grabber_pressed", MakeBar(new Color("2a5c61")));
    }

    private static StyleBoxFlat MakeBar(Color color)
    {
        StyleBoxFlat bar = new() { BgColor = color, ContentMarginLeft = 3f, ContentMarginRight = 3f };
        bar.SetCornerRadiusAll(3);
        return bar;
    }

    private static void PrintButton(Control button)
    {
        Control visuals = button.GetNode<Control>("Visuals");
        Rect2 pill = new Rect2(Vector2.Zero, button.Size).GrowIndividual(-PillInset.X, -PillInset.Y, -PillInset.X, -PillInset.Y);
        TextureRect image = visuals.GetNode<TextureRect>("Image");
        PaperButton.Print(image, pill);
        ((ShaderMaterial)image.Material).SetShaderParameter(PaperWidgets.V, 1f);
        PaperButton.PrintLabel(visuals.GetNode<Label>("Label"), pill.GrowIndividual(-14f, 0f, -14f, 0f));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NModMenuRow), nameof(NModMenuRow._Ready))]
    private static void BeforeRow(NModMenuRow __instance)
    {
        __instance.GetNode<Control>("SelectionHighlight").AddThemeStyleboxOverride("panel", Row);
        RichTextLabel title = __instance.GetNode<RichTextLabel>("Title");
        SettingsWindow.PrintLight(title, RowText);
        title.OffsetLeft += 16f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NModMenuRow), nameof(NModMenuRow._Ready))]
    private static void AfterRow(NModMenuRow __instance)
    {
        if (__instance.Mod?.manifest is { id: "CsUi" } manifest)
        {
            __instance.GetNode<MegaRichTextLabel>("Title").Text = LocalName(manifest);
        }
    }

    private static StyleBoxFlat MakeRow()
    {
        // Vanilla tints it blue for hover and selection. Less blue in the row itself makes that teal.
        StyleBoxFlat row = new() { BgColor = new Color(1f, 1f, 0.68f) };
        row.SetCornerRadiusAll(4);
        return row;
    }
}
