using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ProfileScreen;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>Small signs in ink on round pills of paper.</summary>
internal static class MenuGlyph
{
    /// <summary>Matches menu_glyph.gdshader.</summary>
    public enum Sign
    {
        Notes,
        Bin,
    }

    private static readonly Shader Glyph = Skin.LoadShader("menu_glyph");

    public static void Print(TextureRect image, Sign sign)
    {
        ShaderMaterial material = new() { Shader = Glyph };
        material.SetShaderParameter("glyph", (int)sign);
        // A property has to have a value before it can be tweened.
        material.SetShaderParameter("v", 1f);
        image.Material = material;
        image.Texture = Skin.BlankSquare;
        image.StretchMode = TextureRect.StretchModeEnum.Scale;
    }
}

/// <summary>What else lies on the table of the main menu: the slip of the profile, the notes and the last run.</summary>
[HarmonyPatch]
internal static class MenuPapers
{
    private const string TileName = "CsUiAspect";
    private const float IconScale = 0.74f;
    private static readonly ShaderMaterial ProfileInk = new() { Shader = Skin.LoadShader("profile_print") };
    private static readonly Color HeartColor = new("f2606a");
    private static readonly Color GoldColor = new("e3bd1e");
    private static readonly Color Faint = new("7fa9ad");
    private static readonly Color Light = new("9fdfe2");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
    private static void PrintNotes(NMainMenu __instance)
    {
        Label version = __instance.GetNode<Label>("%ReleaseInfo");
        version.SelfModulate = Colors.White;
        version.AddThemeColorOverride("font_color", Faint);
        // Vanilla turns this label red when a mod has an error, maybe before this.
        Label mods = __instance.GetNode<Label>("%ModdedWarning");
        mods.AddThemeColorOverride("font_color", Colors.White);
        mods.AddThemeColorOverride("font_outline_color", Skin.Ink);
        mods.AddThemeConstantOverride("outline_size", 8);
        if (mods.Modulate != StsColors.redGlow)
        {
            mods.Modulate = Light;
        }
        Control warning = __instance.GetNode<Control>("%ModWarningContainer");
        warning.GetNode<CanvasItem>("NinePatchRect").Visible = false;
        Panel panel = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", Backdrop.MakePanel());
        warning.AddChild(panel);
        warning.MoveChild(panel, 0);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPatchNotesButton), nameof(NPatchNotesButton._Ready))]
    private static void PrintNotesButton(NPatchNotesButton __instance) =>
        MenuGlyph.Print(__instance.GetNode<TextureRect>("Icon"), MenuGlyph.Sign.Notes);

    /// <summary>A slip of paper that is as long as the name of the profile, with its aspect in front.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NOpenProfileScreenButton), nameof(NOpenProfileScreenButton._Ready))]
    private static void PrintProfile(NOpenProfileScreenButton __instance)
    {
        Label title = __instance.GetNode<Label>("%Title");
        Label description = __instance.GetNode<Label>("%Description");
        Paper.PrintTitle(title, Skin.Ink);
        Paper.PrintTitle(description, new Color("2a5c61"));
        description.ApplyLocaleFontSubstitution(FontType.Regular, "font");

        MarginContainer text = __instance.GetNode<MarginContainer>("HBoxContainer/MarginContainer");
        text.AddThemeConstantOverride("margin_left", 10);
        text.AddThemeConstantOverride("margin_right", 16);
        ColorRect slip = Paper.Make();
        __instance.AddChild(slip);
        __instance.MoveChild(slip, 0);
        text.ItemRectChanged += () =>
        {
            slip.Position = new Vector2(20f, 0f);
            slip.Size = new Vector2(((Control)text.GetParent()).Position.X + text.Position.X + text.Size.X - 20f, 70f);
        };
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NProfileIcon), nameof(NProfileIcon.SetProfileId))]
    private static void AfterProfileIcon(TextureRect ____icon)
    {
        ____icon.Material = ProfileInk;
        PrintTile(LayTile(____icon), Skin.Flat(MainColor.Of(____icon.Texture)), Aspects.Pattern.Rays);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NContinueRunInfo), nameof(NContinueRunInfo._Ready))]
    private static void PrintRun(NContinueRunInfo __instance)
    {
        // Next to the pill of the entry that shows it. Vanilla remembers the position from before the entry has its size,
        // so it must not depend on that.
        const float width = 392f;
        Vector2 size = new(width, __instance.OffsetBottom - __instance.OffsetTop);
        __instance.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        __instance.Position = new Vector2(MenuPills.Size.X + 14f, 30f);
        __instance.Size = size;

        Node container = __instance.GetNode("MarginContainer");
        container.GetNode<CanvasItem>("NinePatchRect").Visible = false;
        ColorRect sheet = Paper.Make();
        container.AddChild(sheet);
        container.MoveChild(sheet, 0);
        sheet.AddChild(Paper.MakeClip(new Vector2(width - 52f, -15f)));

        foreach (string name in (string[])["%DateLabel", "%ProgressLabel", "%AscensionLabel", "%HealthLabel", "%GoldLabel"])
        {
            Paper.PrintText(__instance.GetNode<RichTextLabel>(name));
        }
        RichTextLabel error = __instance.GetNode<RichTextLabel>("%ErrorLabel");
        Paper.PrintText(error);
        error.AddThemeColorOverride("default_color", Paper.Warning);
        PutOnTile(__instance.GetNode<TextureRect>("%HealthLabel/../HeartIcon"), HeartColor, Aspects.Pattern.Circle);
        PutOnTile(__instance.GetNode<TextureRect>("%GoldIcon"), GoldColor, Aspects.Pattern.Rays);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NContinueRunInfo), "ShowInfo")]
    private static void AfterRun(TextureRect ____charIcon) =>
        PutOnTile(____charIcon, MainColor.Of(____charIcon.Texture), Aspects.Pattern.Plain);

    /// <summary>Makes an icon the aspect on a tile of its size.</summary>
    private static void PutOnTile(TextureRect icon, Color color, Aspects.Pattern pattern)
    {
        if (!icon.HasNode(TileName))
        {
            icon.Material = SmallCard.IconPrint(color);
            icon.Resized += () => Inset(icon);
            Inset(icon);
        }
        Aspects.Print(LayTile(icon), icon, color, pattern);
    }

    /// <summary>The tile behind an icon.</summary>
    private static ColorRect LayTile(TextureRect icon)
    {
        if (icon.GetNodeOrNull<ColorRect>(TileName) is { } tile)
        {
            return tile;
        }
        tile = Aspects.MakeTile(0f);
        tile.Name = TileName;
        tile.ShowBehindParent = true;
        icon.AddChild(tile);
        tile.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return tile;
    }

    private static void PrintTile(ColorRect tile, Color color, Aspects.Pattern pattern)
    {
        ShaderMaterial material = (ShaderMaterial)tile.Material;
        material.SetShaderParameter("flat_color", color);
        material.SetShaderParameter("pattern", (int)pattern);
    }

    private static void Inset(TextureRect icon)
    {
        ShaderMaterial print = (ShaderMaterial)icon.Material;
        print.SetShaderParameter("inset", IconScale);
        print.SetShaderParameter("middle", icon.Size / 2f);
    }

    /// <summary>The notice of the early access becomes a letter.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NEarlyAccessDisclaimer), nameof(NEarlyAccessDisclaimer._Ready))]
    private static void PrintNotice(NEarlyAccessDisclaimer __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Image");
        image.Texture = null;
        ColorRect sheet = Paper.Make();
        image.AddChild(sheet);
        image.MoveChild(sheet, 0);
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        sheet.OffsetLeft = 50f;
        sheet.OffsetTop = 20f;
        sheet.OffsetRight = -38f;
        sheet.OffsetBottom = -20f;
        sheet.AddChild(Paper.MakeClip(new Vector2(560f, -16f)));

        Paper.PrintTitle(__instance.GetNode<Label>("%Header"), Skin.Ink);
        Paper.PrintText(__instance.GetNode<RichTextLabel>("%Description"));
        Control button = image.GetNode<Control>("ProceedButton");
        button.SelfModulate = Colors.Transparent;
        Rect2 pill = new(34f, 6f, 270f, 56f);
        TextureRect print = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        PaperButton.Print(print, pill);
        button.AddChild(print);
        button.MoveChild(print, 0);
        PaperButton.PrintLabel(button.GetNode<Label>("%Label"), pill.GrowIndividual(-20f, 0f, -20f, 0f));
    }
}
