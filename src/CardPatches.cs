using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// Card frame, portrait grading and cost tile. Labels keep their vanilla positions and colors, so upgrade, rarity
/// and cost cues still work. Ancient cards keep the vanilla frame.
/// </summary>
[HarmonyPatch(typeof(NCard))]
internal static class CardPatches
{
    // Fills the frame's portrait window (278 px) with the 250 px wide vanilla portrait node.
    private static readonly Vector2 PortraitScale = Vector2.One * 1.12f;

    // Materials are shared between cards so they still batch.
    private static readonly Dictionary<(CardType, CardRarity), ShaderMaterial> Frames = new();
    private static readonly Dictionary<CardType, ShaderMaterial> Portraits = new();
    private static readonly Dictionary<Color, ShaderMaterial> CostTiles = new();

    // Runs before the vanilla body, which ends with a Reload() that needs the nodes set up here.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCard._Ready))]
    private static void BeforeReady(NCard __instance)
    {
        __instance.GetNode<Control>("%Portrait").Scale = PortraitScale;
        __instance.GetNode<NinePatchRect>("%TypePlaque").Texture = Skin.TypePlate;
        TextureRect shadow = __instance.GetNode<TextureRect>("CardContainer/Shadow");
        shadow.Texture = Skin.BlankCard;
        shadow.Material = Skin.CardShadow;
    }

    [HarmonyPostfix]
    [HarmonyPatch("Reload")]
    private static void AfterReload(
        NCard __instance,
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
        if (model.Rarity == CardRarity.Ancient)
        {
            ____energyIcon.Material = null;
            return;
        }
        ____portraitBorder.Visible = false;
        ____banner.Visible = false;
        ____frame.Material = FrameFor(model.Type, model.Rarity);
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
    private static void AfterUpdateTypePlaque(NinePatchRect ____typePlaque)
    {
        ____typePlaque.Material = null;
    }

    private static ShaderMaterial FrameFor(CardType type, CardRarity rarity)
    {
        if (!Frames.TryGetValue((type, rarity), out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardFrame };
            material.SetShaderParameter("ground", GroundColor(type));
            material.SetShaderParameter("trim", TrimColor(rarity));
            Frames[(type, rarity)] = material;
        }
        return material;
    }

    private static ShaderMaterial PortraitFor(CardType type)
    {
        if (!Portraits.TryGetValue(type, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardPortrait };
            material.SetShaderParameter("tint", GroundColor(type).Lightened(0.25f));
            Portraits[type] = material;
        }
        return material;
    }

    private static ShaderMaterial CostTileFor(Color pool)
    {
        if (!CostTiles.TryGetValue(pool, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CostTile };
            material.SetShaderParameter("tint", pool);
            CostTiles[pool] = material;
        }
        return material;
    }

    private static Color GroundColor(CardType type) => type switch
    {
        CardType.Attack => new Color("8a3b32"),
        CardType.Skill => new Color("2f6f73"),
        CardType.Power => new Color("6a4a86"),
        CardType.Curse => new Color("3a3340"),
        CardType.Quest => new Color("8f6a2c"),
        _ => new Color("5a5a58"),
    };

    private static Color TrimColor(CardRarity rarity) => rarity switch
    {
        CardRarity.Uncommon => new Color("7fc4d6"),
        CardRarity.Rare => new Color("f0c24e"),
        CardRarity.Event => new Color("7fcf86"),
        CardRarity.Quest => new Color("e58a3c"),
        CardRarity.Curse => new Color("a065c0"),
        _ => new Color("a39a86"),
    };
}
