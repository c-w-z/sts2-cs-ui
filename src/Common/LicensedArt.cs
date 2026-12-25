using System.IO;
using Godot;

namespace CsUi;

/// <summary>A drawing for the tile of an aspect or a verb. The shape is a distance field, so it is sharp at any size.</summary>
internal sealed record Glyph(Texture2D Shape, Color Color, Aspects.Pattern Pattern)
{
    private static readonly StringName Parameter = "glyph";
    private static readonly Shader Ink = Skin.LoadShader("glyph_ink");

    /// <summary>Only the ink, for a blank texture on a tile that has the color already.</summary>
    public ShaderMaterial MakeInk()
    {
        ShaderMaterial material = new() { Shader = Ink };
        material.SetShaderParameter(Parameter, Shape);
        return material;
    }

    /// <summary>Shows the whole tile in the middle of an icon and hides the icon itself, so that its layout stays.</summary>
    public void Cover(TextureRect icon, float size)
    {
        icon.SelfModulate = Colors.Transparent;
        ColorRect tile = Aspects.MakeTile(size);
        ShaderMaterial material = (ShaderMaterial)tile.Material;
        material.SetShaderParameter("flat_color", Color);
        material.SetShaderParameter("pattern", (int)Pattern);
        material.SetShaderParameter(Parameter, Shape);
        icon.AddChild(tile);
        tile.SetAnchorsPreset(Control.LayoutPreset.Center);
        tile.OffsetLeft = -size / 2f;
        tile.OffsetTop = -size / 2f;
        tile.OffsetRight = size / 2f;
        tile.OffsetBottom = size / 2f;
    }
}

/// <summary>
/// Pictures by Weather Factory. Only the ones listed at the end of their Sixth History Community Licence may be used, and
/// only together with the Sixth History logo. The drawings are traced from the small originals, without their frames.
/// </summary>
internal static class LicensedArt
{
    public static readonly Glyph Dream = new(Load("dream"), new Color("f2e9c2"), Aspects.Pattern.Rays);
    public static readonly Glyph Forge = new(Load("forge"), new Color("ff8e3e"), Aspects.Pattern.Rays);
    public static readonly Glyph Lantern = new(Load("lantern"), new Color("ffe300"), Aspects.Pattern.Rays);
    public static readonly Glyph Time = new(Load("time"), new Color("ff8e3e"), Aspects.Pattern.Rays);
    /// <summary>For small cards, not for tiles.</summary>
    public static readonly Texture2D Health = Load("health_card");
    public static readonly Texture2D Logo = Load("sixth_history");

    public static ImageTexture Load(string name)
    {
        using Stream stream = typeof(LicensedArt).Assembly.GetManifestResourceStream("art/" + name)
            ?? throw new FileNotFoundException($"Embedded picture '{name}' is missing.");
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using Image image = new();
        image.LoadPngFromBuffer(bytes);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}

/// <summary>Drawings of this mod in the same style.</summary>
internal static class OwnGlyphs
{
    public static readonly Glyph Health = new(LicensedArt.Load("health"), new Color("f0566a"), Aspects.Pattern.Rays);
}
