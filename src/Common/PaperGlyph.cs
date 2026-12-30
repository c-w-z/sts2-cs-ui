using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>Pills of ivory paper with only a sign on them, for square buttons.</summary>
[HarmonyPatch]
internal static class PaperGlyph
{
    /// <summary>Matches paper_glyph.gdshader.</summary>
    public enum Sign
    {
        Eye,
        Left,
        Right,
    }

    // Where the pill of the shader is in the flash of the peek button, which is a little larger than the button.
    private static readonly Rect2 PillInFlash = new(29f, 47f, 104f, 68f);
    private static readonly Shader Glyph = Skin.LoadShader("paper_glyph");

    /// <summary>Call this before the vanilla _Ready of the button, which keeps the material.</summary>
    public static void Print(TextureRect image, Sign sign)
    {
        ShaderMaterial material = new() { Shader = Glyph };
        material.SetShaderParameter("glyph", (int)sign);
        image.Texture = Skin.BlankSquare;
        image.Material = material;
    }

    /// <summary>The eye that hides the cards to look at the fight.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPeekButton), nameof(NPeekButton._Ready))]
    private static void BeforePeek(NPeekButton __instance)
    {
        TextureRect visuals = __instance.GetNode<TextureRect>("%Visuals");
        Print(visuals, Sign.Eye);
        PaperButton.PrintGlow(__instance.GetNode<TextureRect>("%Flash"), PillInFlash, visuals);
    }
}
