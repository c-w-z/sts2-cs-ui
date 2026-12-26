using Godot;

namespace CsUi;

/// <summary>
/// Verbs that face the player: a stone block with a flat tile, on a dark disc. Matches verb_front.gdshader. Verbs on the
/// table are <see cref="LyingVerb"/>.
/// </summary>
internal static class VerbFront
{
    // The size of the disc and the margin around it, in widths of the stone.
    private const float Extent = 1.5f;

    private static readonly StringName Lit = "lit";
    private static readonly Shader Block = Skin.LoadShader("verb_front");

    /// <summary>A verb around a point in its parent.</summary>
    public static ColorRect Make(Vector2 middle, float stoneWidth, Color color)
    {
        ShaderMaterial material = new() { Shader = Block };
        material.SetShaderParameter("flat_color", color);
        Vector2 size = Vector2.One * stoneWidth * Extent;
        return new ColorRect
        {
            Name = "CsUiVerb",
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = middle - size / 2f,
            Size = size,
            PivotOffset = size / 2f,
        };
    }

    public static void SetLit(ColorRect verb, bool isLit) =>
        ((ShaderMaterial)verb.Material).SetShaderParameter(Lit, isLit ? 1f : 0f);
}
