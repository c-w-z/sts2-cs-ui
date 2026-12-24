using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>Grades the combat background and lays a table over its lower half, behind every creature.</summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class TablePatch
{
    private const string NodeName = "CsUiTable";

    // Larger than the 1920x1080 stage so ultrawide windows and screen shake never show an edge.
    private static readonly Vector2 TableSize = new(3200f, 1600f);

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
        container.AddChildSafely(new ColorRect
        {
            Name = NodeName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -TableSize / 2f,
            Size = TableSize,
        });
    }
}

/// <summary>Replaces the layered energy orb with a verb tile whose ring shows the remaining energy.</summary>
[HarmonyPatch(typeof(NEnergyCounter))]
internal static class EnergyPatches
{
    private const string NodeName = "CsUiVerb";
    private static readonly StringName Fill = "fill";

    // Runs before the vanilla body, which ends with a RefreshLabel() that sets the ring.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEnergyCounter._Ready))]
    private static void BeforeReady(NEnergyCounter __instance, Player ____player)
    {
        Control layers = __instance.GetNode<Control>("%Layers");
        layers.Visible = false;
        __instance.GetNode<Control>("%RotationLayers").Visible = false;

        ShaderMaterial material = new() { Shader = Skin.EnergyVerb };
        material.SetShaderParameter("tint", ____player.Character.CardPool.DeckEntryCardColor);
        ColorRect verb = new()
        {
            Name = NodeName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        __instance.AddChild(verb);
        __instance.MoveChild(verb, layers.GetIndex());
        verb.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    [HarmonyPostfix]
    [HarmonyPatch("RefreshLabel")]
    private static void AfterRefreshLabel(NEnergyCounter __instance, Player ____player)
    {
        PlayerCombatState state = ____player.PlayerCombatState!;
        float fill = state.MaxEnergy > 0 ? Mathf.Clamp((float)state.Energy / state.MaxEnergy, 0f, 1f) : 0f;
        ShaderMaterial material = (ShaderMaterial)__instance.GetNode<ColorRect>(NodeName).Material;
        material.SetShaderParameter(Fill, fill);
    }
}

/// <summary>Redraws the End Turn button. The vanilla tweens keep driving hover ("v"), glow and disabled states.</summary>
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton._Ready))]
internal static class EndTurnPatch
{
    private static readonly Color GlowColor = new(1f, 0.78f, 0.36f, 0f);

    private static void Postfix(
        TextureRect ____image,
        ref ShaderMaterial ____hsv,
        ref Texture2D ____normalTexture,
        Control ____glow,
        Control ____glowVfx)
    {
        ____hsv = new ShaderMaterial { Shader = Skin.EndTurn };
        ____normalTexture = Skin.BlankSlab;
        ____image.Material = ____hsv;
        ____image.Texture = Skin.BlankSlab;

        ShaderMaterial glow = new() { Shader = Skin.SlabGlow };
        foreach (Control node in new[] { ____glow, ____glowVfx })
        {
            TextureRect rect = (TextureRect)node;
            rect.Texture = Skin.BlankSlab;
            rect.Material = glow;
            rect.Modulate = GlowColor;
        }
    }
}
