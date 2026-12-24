using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// Paper cards: a flat color print on top, title and text in ink on paper below. The print color shows the card type
/// and the paper color shows the rarity. Ancient cards keep the vanilla layout.
/// </summary>
[HarmonyPatch(typeof(NCard))]
internal static class CardPatches
{
    // Card space: the origin is the card center, the card is 300x422.
    private static readonly Rect2 PortraitRect = new(-147f, -208f, 294f, 155f);

    // The title sits right below the picture: any lower and the screen edge hides it on cards in hand.
    private static readonly Layout Paper = new(new Rect2(-134f, -51f, 268f, 38f), new Rect2(-130f, -10f, 260f, 172f), 167f, 0, Skin.InkText);
    private static readonly Layout Vanilla = new(new Rect2(-105f, -204f, 210f, 54f), new Rect2(-122f, 37f, 243f, 136f), 1f, 12, null);

    // Materials are shared between cards so they still batch.
    private static readonly Dictionary<CardRarity, ShaderMaterial> Frames = new();
    private static readonly Dictionary<CardType, ShaderMaterial> Portraits = new();
    private static readonly Dictionary<Color, ShaderMaterial> CostTiles = new();

    private sealed record Layout(Rect2 Title, Rect2 Text, float PlaqueY, int TitleOutline, Material? TextMaterial);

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
    }

    [HarmonyPostfix]
    [HarmonyPatch("Reload")]
    private static void AfterReload(
        NCard __instance,
        Label ____titleLabel,
        RichTextLabel ____descriptionLabel,
        NinePatchRect ____typePlaque,
        TextureRect ____frame,
        TextureRect ____portrait,
        TextureRect ____portraitBorder,
        TextureRect ____banner,
        TextureRect ____energyIcon)
    {
        CardModel? model = __instance.Model;
        if (model == null || !__instance.IsNodeReady())
        {
            return;
        }
        bool ancient = model.Rarity == CardRarity.Ancient;
        Apply(ancient ? Vanilla : Paper, ____titleLabel, ____descriptionLabel, ____typePlaque);
        if (ancient)
        {
            ____energyIcon.Material = null;
            return;
        }
        ____portraitBorder.Visible = false;
        ____banner.Visible = false;
        ____frame.Material = FrameFor(model.Rarity);
        ____energyIcon.Texture = Skin.BlankSquare;
        ____energyIcon.Material = CostTileFor(model.VisualCardPool.DeckEntryCardColor);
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
        ____typePlaque.SelfModulate = PrintColor(__instance.Model!.Type);
    }

    private static void Apply(Layout layout, Label title, RichTextLabel text, Control plaque)
    {
        Place(title, layout.Title);
        title.Material = layout.TextMaterial;
        title.AddThemeConstantOverride("outline_size", layout.TitleOutline);
        title.AddThemeConstantOverride("shadow_outline_size", layout.TitleOutline);
        title.AddThemeColorOverride("font_shadow_color", layout == Paper ? Colors.Transparent : new Color(0f, 0f, 0f, 0.188f));

        Place(text, layout.Text);
        text.Material = layout.TextMaterial;
        text.AddThemeColorOverride("font_shadow_color", layout == Paper ? Colors.Transparent : new Color(0f, 0f, 0f, 0.251f));

        plaque.Position = plaque.Position with { Y = layout.PlaqueY };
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
            material.SetShaderParameter("paper", PaperColor(rarity));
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

    private static ShaderMaterial CostTileFor(Color pool)
    {
        if (!CostTiles.TryGetValue(pool, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CostTile };
            material.SetShaderParameter("flat_color", Skin.Flat(pool));
            CostTiles[pool] = material;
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

    private static Color PaperColor(CardRarity rarity) => rarity switch
    {
        CardRarity.Uncommon => new Color("b9dfec"),
        CardRarity.Rare => new Color("f4dd93"),
        CardRarity.Event => new Color("bfe6c4"),
        CardRarity.Quest => new Color("f3c591"),
        CardRarity.Curse => new Color("c9bfd6"),
        CardRarity.Status => new Color("d3d1c8"),
        _ => new Color("f6f0dc"),
    };
}
