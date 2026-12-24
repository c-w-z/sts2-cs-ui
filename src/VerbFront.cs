using Godot;

namespace CsUi;

/// <summary>
/// Verbs that face the player, for things one can do outside of a fight: a stone block with an icon on its tile, on a
/// dark disc with a rim that glows. Matches verb_front.gdshader.
/// </summary>
internal static class VerbFront
{
    /// <summary>The size of the disc and the margin around it, in widths of the stone.</summary>
    public const float Extent = 1.5f;

    // A part of the width of the whole control.
    private const float IconPart = 0.36f;

    /// <summary>A material property, for tweens.</summary>
    public static readonly NodePath Ring = "shader_parameter/ring";

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Lit = "lit";
    private static readonly StringName Spent = "spent";
    private static readonly Shader Block = Skin.LoadShader("verb_front");

    /// <summary>A verb around a point in its parent.</summary>
    public static ColorRect Make(Vector2 middle, float stoneWidth, Color color)
    {
        ShaderMaterial material = new() { Shader = Block };
        material.SetShaderParameter(FlatColor, color);
        // A property has to have a value before it can be tweened.
        material.SetShaderParameter("ring", 0f);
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

    /// <summary>Puts something onto the tile of a verb: a printed icon, or a drawing on a blank texture.</summary>
    public static TextureRect AddIcon(ColorRect verb, Texture2D icon, Material print)
    {
        Vector2 size = verb.Size * IconPart;
        TextureRect image = new()
        {
            Name = "CsUiIcon",
            Texture = icon,
            Material = print,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = (verb.Size - size) / 2f,
            Size = size,
        };
        verb.AddChild(image);
        return image;
    }

    public static void SetColor(ColorRect verb, Color color) =>
        ((ShaderMaterial)verb.Material).SetShaderParameter(FlatColor, color);

    public static void SetLit(ColorRect verb, bool isLit) =>
        ((ShaderMaterial)verb.Material).SetShaderParameter(Lit, isLit ? 1f : 0f);

    public static void SetSpent(ColorRect verb, bool isSpent)
    {
        ((ShaderMaterial)verb.Material).SetShaderParameter(Spent, isSpent ? 1f : 0f);
        if (verb.GetNodeOrNull<CanvasItem>("CsUiIcon") is { } icon)
        {
            icon.SelfModulate = new Color(1f, 1f, 1f, isSpent ? 0.35f : 1f);
        }
    }
}
