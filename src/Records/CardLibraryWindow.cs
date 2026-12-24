using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace CsUi;

/// <summary>
/// The card library: the cards stand in a bookcase, next to a tall dark window with the aspects to look for. Aspects
/// that are switched off are only an outline in the dark.
/// </summary>
[HarmonyPatch]
internal static class CardLibraryWindow
{
    private const float TileSize = 44f;
    private const float RarityTileSize = 32f;
    private const float PoolIconShare = 0.8f;
    private static readonly Rect2 StatsPlace = new(-136f, -76f, 272f, 46f);

    // The margins and the padding of NCardGrid.
    private static readonly Vector2 CardSize = NCard.defaultSize * NCardHolder.smallScale;
    private static readonly CatalogueWall.Shelves Shelves = new(CardSize.Y + 40f, 80f + CardSize.Y, 320f);

    private static readonly Color Ivory = new("efe6cd");
    private static readonly Color DimIcon = new(0.42f, 0.54f, 0.58f, 0.8f);
    private static readonly Color DimText = new("7fa3aa");
    private static readonly Color LitText = new("e6f4ee");
    private static readonly StyleBoxFlat Window = MakeWindow();
    private static readonly StyleBoxFlat Counter = MakeCounter();
    private static readonly StyleBoxFlat Slip = MakeSlip();

    private static StyleBoxFlat MakeWindow()
    {
        StyleBoxFlat window = new()
        {
            BgColor = new Color(0.02f, 0.042f, 0.056f, 0.96f),
            BorderColor = new Color("a88c5c"),
            BorderWidthRight = 2,
            ShadowColor = new Color(0f, 0f, 0f, 0.5f),
            ShadowSize = 18,
        };
        return window;
    }

    private static StyleBoxFlat MakeCounter()
    {
        StyleBoxFlat counter = (StyleBoxFlat)Skin.Plate.Duplicate();
        counter.ContentMarginLeft = counter.ContentMarginRight = 12f;
        counter.ExpandMarginTop = counter.ExpandMarginBottom = 4f;
        return counter;
    }

    private static StyleBoxFlat MakeSlip()
    {
        StyleBoxFlat slip = Backdrop.MakePanel();
        slip.BgColor = slip.BgColor with { A = 0.96f };
        slip.ShadowSize = 6;
        return slip;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardLibrary), nameof(NCardLibrary._Ready))]
    private static void BeforeLibrary(NCardLibrary __instance)
    {
        CatalogueWall.Hang(__instance, __instance.GetNode<Control>("CardGrid/ScrollContainer"), Shelves);
        __instance.GetNode<CanvasItem>("CardGrid/BorderGradient").Visible = false;

        ColorRect panel = __instance.GetNode<ColorRect>("Sidebar/Panel");
        panel.Color = Colors.Transparent;
        panel.GetNode<CanvasItem>("Shadow").Visible = false;
        Panel window = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        window.AddThemeStyleboxOverride("panel", Window);
        panel.AddChild(window);
        window.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        RichTextLabel count = __instance.GetNode<RichTextLabel>("%CardCountLabel");
        count.Modulate = Colors.White;
        SettingsWindow.PrintLight(count, Aspects.NumberColor);
        count.AddThemeStyleboxOverride("normal", Counter);

        RichTextLabel nothing = __instance.GetNode<RichTextLabel>("%NoResultsLabel");
        SettingsWindow.PrintLight(nothing, SettingsWindow.Title);
        nothing.AddThemeColorOverride("font_outline_color", Skin.Ink);
        nothing.AddThemeConstantOverride("outline_size", 8);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardPoolFilter), nameof(NCardPoolFilter._Ready))]
    private static void BeforePool(NCardPoolFilter __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Image");
        image.GetNode<CanvasItem>("Shadow").Visible = false;
        Vector2 size = image.CustomMinimumSize;
        // Icons in an atlas cannot be measured.
        Color color = image.Texture is null or AtlasTexture ? MainColor.Neutral : MainColor.Of(image.Texture);
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", PoolIconShare);
        print.SetShaderParameter("middle", size / 2f);
        AnimateLikeVanilla(print);
        image.Material = print;
        ColorRect tile = CatalogueTile.Make(CatalogueTile.Glyph.None, color, size.X);
        tile.ShowBehindParent = true;
        image.AddChild(tile);
        LightOnHover(__instance, tile);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardPoolFilter), "OnToggle")]
    private static void AfterPool(bool ____isSelected, Control ____image)
    {
        CatalogueTile.SetLit(____image.GetNode<CanvasItem>("CsUiTile"), ____isSelected);
        ____image.SelfModulate = ____isSelected ? Colors.White : DimIcon;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardTypeTickbox), nameof(NCardTypeTickbox._Ready))]
    private static void BeforeType(NCardTypeTickbox __instance)
    {
        (CatalogueTile.Glyph glyph, CardType type) = __instance.Name.ToString() switch
        {
            "AttackType" => (CatalogueTile.Glyph.Blades, CardType.Attack),
            "SkillType" => (CatalogueTile.Glyph.Shield, CardType.Skill),
            "PowerType" => (CatalogueTile.Glyph.BurningStar, CardType.Power),
            _ => (CatalogueTile.Glyph.Dots, CardType.Curse),
        };
        PrintTile(__instance, glyph, CardPatches.PrintColor(null, type));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardTypeTickbox), "OnToggle")]
    private static void AfterType(bool ____isTicked, Control ____image) => CatalogueTile.SetLit(____image, ____isTicked);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardCostTickbox), nameof(NCardCostTickbox._Ready))]
    private static void BeforeCost(NCardCostTickbox __instance)
    {
        PrintTile(__instance, CatalogueTile.Glyph.None, Ivory);
        __instance.GetNode<CanvasItem>("%Image/Shadow").Visible = false;
        Label number = __instance.GetNode<Label>("%Label");
        Paper.PrintTitle(number, DimText);
        number.CustomMinimumSize = Vector2.Zero;
        number.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardCostTickbox), "OnToggle")]
    private static void AfterCost(bool ____isTicked, Control ____image)
    {
        CatalogueTile.SetLit(____image, ____isTicked);
        ____image.GetNode<Label>("%Label").AddThemeColorOverride("font_color", ____isTicked ? Skin.Ink : DimText);
    }

    /// <summary>Turns the image of a filter into a tile.</summary>
    private static void PrintTile(Control filter, CatalogueTile.Glyph glyph, Color color)
    {
        TextureRect image = filter.GetNode<TextureRect>("%Image");
        PaperWidgets.Blank(image);
        image.SelfModulate = Colors.White;
        image.CustomMinimumSize = Vector2.Zero;
        ShaderMaterial tile = CatalogueTile.MakeMaterial(glyph, color, TileSize);
        AnimateLikeVanilla(tile);
        image.Material = tile;
        image.SetAnchorsPreset(Control.LayoutPreset.Center);
        image.OffsetLeft = image.OffsetTop = -TileSize / 2f;
        image.OffsetRight = image.OffsetBottom = TileSize / 2f;
        image.PivotOffset = Vector2.One * TileSize / 2f;
        filter.GetNode<CanvasItem>("%Outline").SelfModulate = Colors.Transparent;
        LightOnHover(filter, image);
    }

    // Vanilla reads these before it tweens them, and a parameter that was never set reads as null.
    private static void AnimateLikeVanilla(ShaderMaterial material)
    {
        material.SetShaderParameter("s", 1f);
        material.SetShaderParameter("v", 1f);
    }

    private static void LightOnHover(Control filter, CanvasItem tile)
    {
        filter.Connect(NClickableControl.SignalName.Focused, Callable.From<NClickableControl>(_ => CatalogueTile.SetHovered(tile, true)));
        filter.Connect(NClickableControl.SignalName.Unfocused, Callable.From<NClickableControl>(_ => CatalogueTile.SetHovered(tile, false)));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardRarityTickbox), nameof(NCardRarityTickbox._Ready))]
    private static void AfterRarity(NCardRarityTickbox __instance)
    {
        (CatalogueTile.Glyph glyph, Color color) = __instance.Name.ToString() switch
        {
            "CommonRarity" => (CatalogueTile.Glyph.Ring, CatalogueTile.Common),
            "UncommonRarity" => (CatalogueTile.Glyph.Diamond, CatalogueTile.Uncommon),
            "RareRarity" => (CatalogueTile.Glyph.Star, CatalogueTile.Rare),
            _ => (CatalogueTile.Glyph.Dots, CatalogueTile.Other),
        };
        Control visuals = __instance.GetNode<Control>("%TickboxVisuals");
        // Vanilla shows one of these images. The scale undoes theirs.
        foreach (string state in new[] { "Ticked", "NotTicked" })
        {
            TextureRect image = visuals.GetNode<TextureRect>(state);
            float scale = image.Scale.X * visuals.Scale.X;
            float size = RarityTileSize / scale;
            ColorRect tile = CatalogueTile.Make(glyph, color, size);
            CatalogueTile.SetLit(tile, state == "Ticked");
            image.SelfModulate = Colors.Transparent;
            image.AddChild(tile);
            tile.SetAnchorsPreset(Control.LayoutPreset.Center);
            tile.Position = (image.Size - tile.Size) / 2f;
            LightOnHover(__instance, tile);
        }
        Label name = __instance.GetNode<Label>("Label");
        name.Modulate = Colors.White;
        name.AddThemeColorOverride("font_color", LitText);
        name.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NLibraryStatTickbox), nameof(NLibraryStatTickbox._Ready))]
    private static void AfterSwitch(NLibraryStatTickbox __instance)
    {
        Label name = __instance.GetNode<Label>("Label");
        name.Modulate = Colors.White;
        name.AddThemeColorOverride("font_color", SettingsWindow.Text);
        name.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardLibraryStats), nameof(NCardLibraryStats._Ready))]
    private static void AfterStats(NCardLibraryStats __instance, RichTextLabel ____label)
    {
        ColorRect back = __instance.GetNode<ColorRect>("Bg");
        back.Color = Colors.Transparent;
        // A strip along the lower edge of the picture.
        back.AnchorBottom = back.AnchorTop;
        back.OffsetTop = StatsPlace.Position.Y;
        back.OffsetBottom = StatsPlace.End.Y;
        back.OffsetLeft = StatsPlace.Position.X;
        back.OffsetRight = StatsPlace.End.X;
        Panel slip = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        slip.AddThemeStyleboxOverride("panel", Slip);
        ____label.AddSibling(slip);
        slip.GetParent().MoveChild(slip, 0);
        slip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        SettingsWindow.PrintLight(____label, LitText);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardLibraryStats), nameof(NCardLibraryStats.UpdateStats))]
    private static void AfterStatsText(RichTextLabel ____label) => ____label.Text = CollectionShelves.Pale(____label.Text);

    private static readonly Dictionary<CardType, ShaderMaterial> UnseenPrints = new();
    private static readonly Shader UnseenPrint = Skin.LoadShader("unseen_print");
    private static readonly ShaderMaterial LockPrint = SmallCard.IconPrint(new Color("5f9aa3"));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCard), "Reload")]
    private static void AfterCard(NCard __instance, TextureRect? ____portrait, CanvasItem ____lock)
    {
        if (____portrait == null || __instance.Model is not { } model
            || __instance.Visibility is not (ModelVisibility.NotSeen or ModelVisibility.Locked))
        {
            return;
        }
        if (!UnseenPrints.TryGetValue(model.Type, out ShaderMaterial? print))
        {
            print = new ShaderMaterial { Shader = UnseenPrint };
            print.SetShaderParameter("flat_color", CardPatches.PrintColor(null, model.Type));
            UnseenPrints[model.Type] = print;
        }
        ____portrait.Material = print;
        ____lock.Material = LockPrint;
    }
}
