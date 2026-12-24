using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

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
