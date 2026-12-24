using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>Puts a table under the creatures, in place of the ground, and dims the background behind it.</summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class TablePatch
{
    private const string NodeName = "CsUiTable";

    // Larger than the 1920x1080 stage so ultrawide windows and screen shake never show an edge.
    private static readonly Vector2 TableSize = new(3200f, 1600f);

    public static bool HasTable(NCombatRoom room) => room.GetNode("%BgContainer").HasNode(NodeName);

    private static void Postfix(NCombatRoom __instance)
    {
        Control container = __instance.GetNode<Control>("%BgContainer");
        // The Kaiser Crab boss is part of its background, so a table would cover it.
        if (container.HasNode(NodeName) || __instance.Background.HasNode("%KaiserCrab"))
        {
            return;
        }
        ShaderMaterial material = new() { Shader = Skin.Table };
        material.SetShaderParameter("size", TableSize);
        container.AddChild(new ColorRect
        {
            Name = NodeName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -TableSize / 2f,
            Size = TableSize,
        });
        foreach (NCreature creature in __instance.CreatureNodes)
        {
            CreatureBases.Add(__instance, creature);
        }
    }
}

/// <summary>Replaces the layered energy orb with a verb block ringed by one orb per point of energy.</summary>
[HarmonyPatch(typeof(NEnergyCounter))]
internal static class EnergyPatches
{
    private const string NodeName = "CsUiVerb";
    private const float VerbSize = 208f;
    private const int MaxOrbs = 16;
    private static readonly StringName Orbs = "orbs";
    private static readonly StringName LitOrbs = "lit_orbs";

    // Runs before the vanilla body, which ends with a RefreshLabel() that sets the ring.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEnergyCounter._Ready))]
    private static void BeforeReady(NEnergyCounter __instance, Player ____player)
    {
        Control layers = __instance.GetNode<Control>("%Layers");
        layers.Visible = false;
        __instance.GetNode<Control>("%RotationLayers").Visible = false;

        ShaderMaterial material = new() { Shader = Skin.EnergyVerb };
        material.SetShaderParameter("flat_color", Skin.Flat(____player.Character.CardPool.DeckEntryCardColor));
        ColorRect verb = new()
        {
            Name = NodeName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * VerbSize,
            Position = (__instance.Size - Vector2.One * VerbSize) / 2f,
        };
        __instance.AddChild(verb);
        __instance.MoveChild(verb, layers.GetIndex());
    }

    [HarmonyPostfix]
    [HarmonyPatch("RefreshLabel")]
    private static void AfterRefreshLabel(NEnergyCounter __instance, Player ____player)
    {
        PlayerCombatState state = ____player.PlayerCombatState!;
        ShaderMaterial material = (ShaderMaterial)__instance.GetNode<ColorRect>(NodeName).Material;
        // Energy can exceed the maximum, so the ring grows with it.
        material.SetShaderParameter(Orbs, Mathf.Clamp(Mathf.Max(state.Energy, state.MaxEnergy), 1, MaxOrbs));
        material.SetShaderParameter(LitOrbs, Mathf.Min(state.Energy, MaxOrbs));
    }
}

/// <summary>Redraws the End Turn button. The vanilla tweens keep driving hover ("v"), glow and disabled states.</summary>
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton._Ready))]
internal static class EndTurnPatch
{
    private static readonly Color GlowColor = new(0.72f, 0.96f, 0.98f, 0f);

    private static void Postfix(
        TextureRect ____image,
        ref ShaderMaterial ____hsv,
        ref Texture2D ____normalTexture,
        Label ____label,
        Control ____glow,
        Control ____glowVfx)
    {
        ____hsv = new ShaderMaterial { Shader = Skin.EndTurn };
        ____normalTexture = Skin.BlankSlab;
        ____image.Material = ____hsv;
        ____image.Texture = Skin.BlankSlab;

        ____label.Material = Skin.InkText;
        ____label.AddThemeConstantOverride("outline_size", 0);
        ____label.AddThemeConstantOverride("shadow_outline_size", 0);
        ____label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);

        ShaderMaterial glow = new() { Shader = Skin.PillGlow };
        foreach (Control node in new[] { ____glow, ____glowVfx })
        {
            TextureRect rect = (TextureRect)node;
            rect.Texture = Skin.BlankSlab;
            rect.Material = glow;
            rect.Modulate = GlowColor;
        }
    }
}

/// <summary>Lifts the hand a little: paper cards carry their title lower than vanilla cards do.</summary>
[HarmonyPatch(typeof(HandPosHelper), nameof(HandPosHelper.GetPosition))]
internal static class HandPatch
{
    private const float Lift = 50f;

    private static void Postfix(ref Vector2 __result)
    {
        __result.Y -= Lift;
    }
}
