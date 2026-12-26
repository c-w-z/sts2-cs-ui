using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.StatsScreen;
using MegaCrit.Sts2.Core.Saves;

namespace CsUi;

/// <summary>
/// The statistics as pages of a ledger that lie in a window: ruled lines with an aspect for every number, and a page with
/// a portrait for every character. An achievement is a slip of paper with its print, or a dark empty place.
/// </summary>
[HarmonyPatch]
internal static class StatsLedger
{
    private const float HalfWidth = 664f;
    private const float Top = 58f;
    private const float Bottom = 34f;
    private const float Head = 112f;
    private const float ScreenHeight = 1080f;
    private const float PageWidth = 1096f;
    private const float RowTile = 58f;
    private const float PortraitTile = 76f;
    private const float AchievementTile = 88f;

    private static readonly Rect2 PadlockPlace = new(-4f, -8f, 46f, 46f);
    private static readonly Color LedgerColor = new("18c1d0");
    // The ink shader takes this color of vanilla for plain text.
    private static readonly Color Cream = new("fff6e2");
    private static readonly Color DarkPrint = new("3c5560");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NStatsScreen), nameof(NStatsScreen._Ready))]
    private static void BeforeScreen(NStatsScreen __instance)
    {
        ColorRect window = SettingsWindow.MakeWindow(Head, LedgerColor, RecordParts.BookGlyph);
        __instance.AddChild(window);
        __instance.MoveChild(window, 0);
        CatalogueWall.Hang(__instance, __instance);
        window.AnchorLeft = 0.5f;
        window.AnchorRight = 0.5f;
        window.AnchorBottom = 1f;
        window.OffsetLeft = -HalfWidth;
        window.OffsetRight = HalfWidth;
        window.OffsetTop = Top;
        window.OffsetBottom = -Bottom;

        Control tabs = __instance.GetNode<Control>("%Tabs");
        tabs.AnchorTop = tabs.AnchorBottom = 0f;
        tabs.OffsetTop += ScreenHeight / 2f + 28f;
        tabs.OffsetBottom += ScreenHeight / 2f + 28f;

        // The padlock of the tab that vanilla has not finished yet.
        TextureRect padlock = tabs.GetNode<TextureRect>("TabContainer/Achievements/Lock");
        padlock.Material = SmallCard.IconPrint(MainColor.Neutral);
        // On the corner of the tab, where no name reaches.
        padlock.Position = PadlockPlace.Position;
        padlock.Size = PadlockPlace.Size;

        Control scroll = __instance.GetNode<Control>("StatsGrid/ScrollableContent");
        FitScroll(scroll, PageWidth);
        foreach (string header in new[] { "%OverallStatsHeader", "%CharacterStatsHeader" })
        {
            Label title = __instance.GetNode<Label>(header);
            VerbWindow.PrintTitle(title);
            title.CustomMinimumSize = new Vector2(0f, 74f);
        }
        PrintSheet(__instance.GetNode<ColorRect>("StatsGrid/ScrollableContent/Mask/Content/StatsScrollableContainer/OverallStats/ColorRect"));
        Control details = __instance.GetNode<Control>("StatsGrid/ScrollableContent/Mask/Content/StatsScrollableContainer/OverallStats/OverallStatsDetails");
        details.AddThemeConstantOverride("margin_right", 24);
        details.AddThemeConstantOverride("margin_bottom", 20);
        Control characters = __instance.GetNode<Control>("StatsGrid/ScrollableContent/Mask/Content/StatsScrollableContainer/CharacterStats");
        characters.AddThemeConstantOverride("margin_top", 26);
        Control container = characters.GetNode<Control>("%CharacterStatsContainer");
        container.AddThemeConstantOverride("v_separation", 46);
    }

    /// <summary>The pages end where the window ends, with a short fade.</summary>
    private static void FitScroll(Control scroll, float width)
    {
        TextureRect mask = scroll.GetNode<TextureRect>("Mask");
        GradientTexture2D fade = new()
        {
            Width = 16,
            Height = 1080,
            FillFrom = Vector2.Zero,
            FillTo = Vector2.Down,
            Gradient = new Gradient
            {
                Offsets = [0f, 0.018f, 0.982f, 1f],
                Colors = [Colors.Transparent, Colors.White, Colors.White, Colors.Transparent],
            },
        };
        mask.Texture = fade;
        void FitFade()
        {
            float height = Mathf.Max(mask.Size.Y, ScreenHeight);
            float top = (Top + Head + 2f) / height;
            float bottom = 1f - (Bottom + 4f) / height;
            fade.Gradient.Offsets = [top, top + 0.018f, bottom - 0.018f, bottom];
        }
        mask.Resized += FitFade;
        FitFade();
        mask.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        mask.StretchMode = TextureRect.StretchModeEnum.Scale;

        Control content = scroll.GetNode<Control>("Mask/Content");
        content.AnchorLeft = content.AnchorRight = 0.5f;
        content.OffsetLeft = -width / 2f;
        content.OffsetRight = width / 2f;
        content.AddThemeConstantOverride("margin_left", 0);
        content.AddThemeConstantOverride("margin_right", 0);
        content.AddThemeConstantOverride("margin_top", (int)(Top + Head) + 24);

        Control scrollbar = scroll.GetNode<Control>("Scrollbar");
        scrollbar.CustomMinimumSize = new Vector2(48f, 0f);
        scrollbar.AnchorLeft = scrollbar.AnchorRight = 0.5f;
        scrollbar.AnchorTop = 0f;
        scrollbar.AnchorBottom = 1f;
        scrollbar.OffsetLeft = HalfWidth - 72f;
        scrollbar.OffsetRight = HalfWidth - 24f;
        scrollbar.OffsetTop = Top + Head + 42f;
        scrollbar.OffsetBottom = -Bottom - 34f;
    }

    private static void PrintSheet(ColorRect sheet)
    {
        sheet.Color = Colors.White;
        sheet.Material = Paper.Make().Material;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NStatEntry), nameof(NStatEntry._Ready))]
    private static void AfterEntry(
        NStatEntry __instance, string? ____imgUrl, TextureRect ____icon, MegaRichTextLabel ____topLabel, MegaRichTextLabel ____bottomLabel)
    {
        foreach (MegaRichTextLabel label in new[] { ____topLabel, ____bottomLabel })
        {
            Paper.PrintText(label);
            label.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
            label.AddThemeFontSizeOverride("normal_font_size", 25);
        }
        (Color color, Aspects.Pattern pattern) = LooksOf(____imgUrl);
        Texture2D? picture = ____icon.Texture;
        ____icon.Texture = null;
        ColorRect tile = RecordParts.MakeAspect(picture, RowTile, color, pattern);
        ____icon.AddChild(tile);
        tile.Position = (____icon.CustomMinimumSize - tile.Size) / 2f;

        Control layer = RecordParts.AddLayer(__instance);
        ColorRect line = Paper.MakeLine(new Rect2());
        layer.AddChild(line);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        line.OffsetTop = 6f;
        line.OffsetBottom = 7.5f;
    }

    /// <summary>The icons are frames of an atlas, which cannot be measured.</summary>
    private static (Color Color, Aspects.Pattern Pattern) LooksOf(string? path) => path?.GetFile() switch
    {
        "stats_achievements.tres" => (new Color("e2cb1c"), Aspects.Pattern.Rays),
        "stats_clock.tres" => (new Color("8fd0ea"), Aspects.Pattern.Circle),
        "stats_cards.tres" => (new Color("18c1d0"), Aspects.Pattern.Plain),
        "stats_swords.tres" => (new Color("f2606a"), Aspects.Pattern.Rays),
        "stats_monsters.tres" => (new Color("d3c49b"), Aspects.Pattern.Circle),
        "stats_ancients.tres" => (new Color("9fe0c0"), Aspects.Pattern.Rays),
        "stats_chest.tres" => (new Color("d98a3c"), Aspects.Pattern.Circle),
        "stats_potions_seen.tres" => (new Color("e25fc4"), Aspects.Pattern.Circle),
        "stats_questionmark.tres" => (new Color("52cf94"), Aspects.Pattern.Rays),
        "stats_chain.tres" => (new Color("a452f2"), Aspects.Pattern.Plain),
        _ => (MainColor.Neutral, Aspects.Pattern.Plain),
    };

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCharacterStats), nameof(NCharacterStats._Ready))]
    private static void AfterCharacter(NCharacterStats __instance, CharacterStats ____characterStats, Control ____characterIcon, MegaLabel ____nameLabel)
    {
        PrintSheet(__instance.GetNode<ColorRect>("ColorRect"));
        CharacterModel character = ModelDb.GetById<CharacterModel>(____characterStats.Id!);
        foreach (Node child in ____characterIcon.GetChildren())
        {
            ((CanvasItem)child).Visible = false;
        }
        ____characterIcon.CustomMinimumSize = new Vector2(PortraitTile, 48f);
        ColorRect tile = RecordParts.MakeAspect(
            character.IconTexture, PortraitTile, Skin.Flat(character.CardPool.DeckEntryCardColor), Aspects.Pattern.Rays);
        ____characterIcon.AddChild(tile);
        tile.Position = new Vector2(-34f, -34f);
        ____characterIcon.AddChild(Paper.MakeClip(new Vector2(18f, -52f)));
        ____characterIcon.CustomMinimumSize = new Vector2(PortraitTile - 34f, 48f);
        Paper.PrintTitle(____nameLabel, Skin.Ink);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAchievementsGrid), nameof(NAchievementsGrid._Ready))]
    private static void BeforeAchievements(NAchievementsGrid __instance) => FitScroll(__instance.GetNode<Control>("ScrollableContent"), PageWidth + 4f);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAchievementHolder), nameof(NAchievementHolder._Ready))]
    private static void BeforeAchievement(NAchievementHolder __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        TextureRect border = __instance.GetNode<TextureRect>("%Border");
        border.SelfModulate = Colors.Transparent;
        ShaderMaterial print = SmallCard.IconPrint(MainColor.Neutral);
        print.SetShaderParameter("inset", AchievementTile * 0.78f / icon.CustomMinimumSize.X);
        print.SetShaderParameter("middle", icon.CustomMinimumSize / 2f);
        icon.Material = print;

        ColorRect tile = Aspects.MakeTile(AchievementTile);
        tile.ShowBehindParent = true;
        tile.Position = (icon.CustomMinimumSize - tile.Size) / 2f;
        icon.AddChild(tile);
        icon.MoveChild(tile, 0);

        Panel place = new() { Name = "CsUiPlace", MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddThemeStyleboxOverride("panel", PaperWidgets.Slot);
        ColorRect slip = Paper.Make();
        foreach (Control ground in new Control[] { place, slip })
        {
            __instance.AddChild(ground);
            __instance.MoveChild(ground, 0);
            ground.Position = new Vector2(26f, -4f);
            ground.Size = new Vector2(506f, 108f);
        }
        TextureRect padlock = __instance.GetNode<TextureRect>("%Lock");
        padlock.Scale = Vector2.One * 0.62f;
        padlock.Material = SmallCard.IconPrint(DarkPrint);
        Label date = __instance.GetNode<Label>("%DateText");
        Paper.PrintTitle(date, new Color("a88c5c"));
        date.AddThemeFontSizeOverride("font_size", 17);
        __instance.GetNode<Control>("VBoxContainer").AddThemeConstantOverride("separation", 0);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NAchievementHolder), "SetLockVisuals")]
    private static void AfterLock(NAchievementHolder __instance, TextureRect ____icon, MegaRichTextLabel ____infoLabel)
    {
        bool isUnlocked = __instance.IsUnlocked;
        __instance.GetNode<CanvasItem>(Paper.NodeName).Visible = isUnlocked;
        __instance.GetNode<CanvasItem>("CsUiPlace").Visible = !isUnlocked;
        Color color = isUnlocked && ____icon.Texture is { } picture ? MainColor.Of(picture) : DarkPrint;
        Aspects.Print(____icon.GetNode<ColorRect>("CsUiAspect"), ____icon, color, isUnlocked ? Aspects.Pattern.Rays : Aspects.Pattern.Plain);
        ____icon.SelfModulate = isUnlocked ? Colors.White : new Color(0.45f, 0.5f, 0.55f);
        SettingsWindow.PrintLight(____infoLabel, SettingsWindow.Text);
        ____infoLabel.Material = isUnlocked ? Skin.TipText : null;
        ____infoLabel.AddThemeColorOverride("default_color", isUnlocked ? Cream : SettingsWindow.Text);
    }
}
