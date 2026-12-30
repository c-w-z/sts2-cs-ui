using Godot;

namespace CsUi;

/// <summary>
/// The same padlock wherever something is locked. Vanilla has a different picture on almost every page. Shaders that draw
/// a whole card use padlock in table_view.gdshaderinc.
/// </summary>
internal static class Padlock
{
    /// <summary>Matches SEAL_LOCK in table_view.gdshaderinc.</summary>
    public static readonly Color OnSeal = new(0.44f, 0.63f, 0.66f);

    private static readonly Shader Look = Skin.LoadShader("padlock");
    private static readonly StringName IsOpen = "is_open";

    /// <summary>Draws the padlock in the place of a picture of one. If vanilla changes the picture, the lock is open.</summary>
    public static void Print(TextureRect image, Color? color = null, float share = 1f)
    {
        if (image.Material is ShaderMaterial { Shader: { } shader } && shader == Look)
        {
            return;
        }
        ShaderMaterial material = new() { Shader = Look };
        material.SetShaderParameter("flat_color", color ?? OnSeal);
        material.SetShaderParameter("share", share);
        image.Texture = Skin.BlankSquare;
        image.Material = material;
        image.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        image.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        image.Draw += () => material.SetShaderParameter(IsOpen, image.Texture != Skin.BlankSquare);
    }

    /// <summary>Whether a padlock that was printed is shown, and not open.</summary>
    public static bool IsClosed(TextureRect image) => image.Visible && image.Texture == Skin.BlankSquare;
}
