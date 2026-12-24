using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Paper cards: a flat color print on top, title and text in ink on paper below. The print color shows the card type
/// and the tint at the foot shows the rarity. Ancient cards keep the vanilla layout.
/// </summary>
[HarmonyPatch(typeof(NCard))]
internal static class CardPatches
{
    // Card space: the origin is the card center and the vanilla card is 300x422. Paper cards are 270 wide, close to the
    // proportions of a Cultist Simulator card. The portrait reaches a little under the paper around the frame's window.
    private static readonly Rect2 PortraitRect = new(-132f, -207f, 264f, 208f);

    // Vanilla places the enchantment tab for the wider card.
    private static readonly Vector2 EnchantmentShift = new(15f, 0f);

    private static readonly Layout Paper = new()
    {
        WidthScale = 0.9f,
        Title = new Rect2(-129f, 0f, 258f, 48f),
        TitleSize = 33,
        Text = new Rect2(-122f, 46f, 244f, 130f),
        TextSize = 23,
        PlaqueY = 173f,
        Cost = new Vector2(-150f, -228f),
        Star = new Vector2(-152f, -180f),
        TextMaterial = Skin.InkText,
        ShadowColor = Colors.Transparent,
    };

    private static readonly Layout Vanilla = new()
    {
        WidthScale = 1f,
        Title = new Rect2(-105f, -204f, 210f, 54f),
        TitleSize = 26,
        TitleOutline = 12,
        Text = new Rect2(-122f, 37f, 243f, 136f),
        TextSize = 21,
        PlaqueY = 1f,
        Cost = new Vector2(-166f, -227f),
        CostOutline = 16,
        Star = new Vector2(-186f, -189f),
        ShadowColor = new Color(0f, 0f, 0f, 0.2f),
    };

    // Materials are shared between cards so they still batch.
    private static readonly Dictionary<CardRarity, ShaderMaterial> Frames = new();
    private static readonly Dictionary<CardType, ShaderMaterial> Portraits = new();

    private sealed record Layout
    {
        public required float WidthScale { get; init; }
        public required Rect2 Title { get; init; }
        public required int TitleSize { get; init; }
        public int TitleOutline { get; init; }
        public required Rect2 Text { get; init; }
        public required int TextSize { get; init; }
        public required float PlaqueY { get; init; }
        public required Vector2 Cost { get; init; }
        public int CostOutline { get; init; }
        public required Vector2 Star { get; init; }
        public Material? TextMaterial { get; init; }
        public required Color ShadowColor { get; init; }
    }

    // Runs before the vanilla body, which ends with a Reload() that needs the nodes set up here.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCard._Ready))]
    private static void BeforeReady(NCard __instance)
    {
        TextureRect portrait = __instance.GetNode<TextureRect>("%Portrait");
        portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        Place(portrait, PortraitRect);

        // Ink on paper needs a heavier title than the outlined vanilla one.
        Label title = __instance.GetNode<Label>("%TitleLabel");
        title.AddThemeFontOverride("font", __instance.GetNode<Label>("%EnergyLabel").GetThemeFont("font"));
        title.ApplyLocaleFontSubstitution(FontType.Bold, "font");

        __instance.GetNode<NinePatchRect>("%TypePlaque").Texture = Skin.TypePlate;
        TextureRect shadow = __instance.GetNode<TextureRect>("CardContainer/Shadow");
        shadow.Texture = Skin.BlankCard;
        shadow.Material = Skin.CardShadow;

        TextureRect highlight = __instance.GetNode<TextureRect>("%Highlight");
        highlight.PivotOffset = highlight.Size / 2f;
        __instance.GetNode<Control>("%Enchantment").Position += EnchantmentShift;
    }

    [HarmonyPostfix]
    [HarmonyPatch("Reload")]
    private static void AfterReload(
        NCard __instance,
        MegaLabel ____titleLabel,
        MegaRichTextLabel ____descriptionLabel,
        MegaLabel ____energyLabel,
        NinePatchRect ____typePlaque,
        TextureRect ____frame,
        TextureRect ____portrait,
        TextureRect ____portraitBorder,
        TextureRect ____banner,
        TextureRect ____energyIcon,
        TextureRect ____starIcon)
    {
        CardModel? model = __instance.Model;
        if (model == null || !__instance.IsNodeReady())
        {
            return;
        }
        bool ancient = model.Rarity == CardRarity.Ancient;
        Layout layout = ancient ? Vanilla : Paper;

        Place(____titleLabel, layout.Title);
        ____titleLabel.MaxFontSize = layout.TitleSize;
        ____titleLabel.Material = layout.TextMaterial;
        SetOutline(____titleLabel, layout.TitleOutline, layout.ShadowColor);

        Place(____descriptionLabel, layout.Text);
        ____descriptionLabel.MaxFontSize = layout.TextSize;
        ____descriptionLabel.Material = layout.TextMaterial;
        ____descriptionLabel.AddThemeColorOverride("font_shadow_color", layout.ShadowColor);

        SetOutline(____energyLabel, layout.CostOutline, layout.ShadowColor);
        ____energyIcon.Position = layout.Cost;
        ____starIcon.Position = layout.Star;
        ____typePlaque.Position = ____typePlaque.Position with { Y = layout.PlaqueY };
        __instance.CardHighlight.Scale = new Vector2(layout.WidthScale, 1f);
        __instance.GetNode<Control>("CardContainer/Shadow").Scale = new Vector2(layout.WidthScale, 1f);

        if (ancient)
        {
            ____energyIcon.Material = null;
            return;
        }
        ____portraitBorder.Visible = false;
        ____banner.Visible = false;
        ____frame.Material = FrameFor(model.Rarity);
        ____energyIcon.Texture = Skin.BlankSquare;
        ____energyIcon.Material = Skin.CostPill;
        if (__instance.Visibility == ModelVisibility.Visible)
        {
            ____portrait.Material = PortraitFor(model.Type);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("UpdatePortrait")]
    private static void AfterUpdatePortrait(NCard __instance, TextureRect ____frame)
    {
        if (__instance.Model is { Rarity: not CardRarity.Ancient })
        {
            ____frame.Texture = Skin.BlankCard;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("UpdateTypePlaque")]
    private static void AfterUpdateTypePlaque(NCard __instance, NinePatchRect ____typePlaque)
    {
        ____typePlaque.Material = null;
        // Paper cards print the type straight onto the band at the foot.
        CardModel model = __instance.Model!;
        ____typePlaque.SelfModulate = model.Rarity == CardRarity.Ancient ? PrintColor(model.Type) : Colors.Transparent;
    }

    private static void SetOutline(Label label, int size, Color shadow)
    {
        label.AddThemeConstantOverride("outline_size", size);
        label.AddThemeConstantOverride("shadow_outline_size", size);
        label.AddThemeColorOverride("font_shadow_color", shadow);
    }

    private static void Place(Control control, Rect2 rect)
    {
        control.Position = rect.Position;
        control.Size = rect.Size;
    }

    private static ShaderMaterial FrameFor(CardRarity rarity)
    {
        if (!Frames.TryGetValue(rarity, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardFrame };
            material.SetShaderParameter("tint", PaperTint(rarity));
            Frames[rarity] = material;
        }
        return material;
    }

    private static ShaderMaterial PortraitFor(CardType type)
    {
        if (!Portraits.TryGetValue(type, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardPortrait };
            material.SetShaderParameter("flat_color", PrintColor(type));
            Portraits[type] = material;
        }
        return material;
    }

    private static Color PrintColor(CardType type) => type switch
    {
        CardType.Attack => new Color("f2606a"),
        CardType.Skill => new Color("18c1d0"),
        CardType.Power => new Color("a452f2"),
        CardType.Curse => new Color("6d7f93"),
        CardType.Quest => new Color("e2cb1c"),
        _ => new Color("a39d85"),
    };

    private static Color PaperTint(CardRarity rarity) => rarity switch
    {
        CardRarity.Uncommon => new Color("a3d3e6"),
        CardRarity.Rare => new Color("f0cd62"),
        CardRarity.Event => new Color("bfe6c4"),
        CardRarity.Quest => new Color("f3c591"),
        CardRarity.Curse => new Color("c9bfd6"),
        CardRarity.Status => new Color("d3d1c8"),
        _ => new Color("f6f0dc"),
    };
}
