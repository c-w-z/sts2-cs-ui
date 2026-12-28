using System.IO;
using Godot;

namespace CsUi;

/// <summary>
/// A drawing for a tile or a small card. The shape is a distance field, so it is sharp at any size. It is ink for verbs and
/// aspects, or with <paramref name="IsPale"/> bare paper, as on small cards.
/// </summary>
internal sealed record Glyph(Texture2D Shape, Color Color, Ground Ground, bool IsPale = false)
{
    private static readonly StringName Parameter = "glyph";
    private static readonly StringName Pale = "is_pale";
    private static readonly StringName Seen = "seen";
    private static readonly Shader Ink = Skin.LoadShader("glyph_ink");

    /// <summary>
    /// Only the drawing, for a blank texture on a tile that has the color already. A place that is not square sees a part.
    /// </summary>
    public ShaderMaterial MakeInk(Vector2? seen = null)
    {
        ShaderMaterial material = new() { Shader = Ink };
        material.SetShaderParameter(Parameter, Shape);
        material.SetShaderParameter(Pale, IsPale);
        material.SetShaderParameter(Seen, seen ?? Vector2.One);
        return material;
    }

    /// <summary>Shows the whole tile in the middle of an icon and hides the icon itself, so that its layout stays.</summary>
    public void Cover(TextureRect icon, float size)
    {
        Print(Aspects.CoverWithTile(icon, size), isLocked: false);
    }

    /// <summary>The whole tile. The one of something that is locked is faded and has a padlock on its corner.</summary>
    public ColorRect MakeTile(float size, bool isLocked = false)
    {
        ColorRect tile = Aspects.MakeTile(size);
        Print((ShaderMaterial)tile.Material, isLocked);
        return tile;
    }

    private void Print(ShaderMaterial tile, bool isLocked)
    {
        tile.SetShaderParameter("flat_color", Color);
        tile.SetShaderParameter("ground", (int)Ground);
        tile.SetShaderParameter(Parameter, Shape);
        tile.SetShaderParameter(Pale, IsPale);
        tile.SetShaderParameter("is_locked", isLocked);
    }
}

/// <summary>
/// Pictures by Weather Factory. Only the ones listed at the end of their Sixth History Community Licence may be used, and
/// only together with the Sixth History logo. The glyphs are traced from the small originals, without their frames.
/// </summary>
internal static class LicensedArt
{
    public static readonly Glyph Dream = new(Load("dream"), new Color("f2e9c2"), Ground.Rays);
    public static readonly Glyph Forge = new(Load("forge"), new Color("ff8e3e"), Ground.Rays);
    public static readonly Glyph Heart = new(Load("heart"), new Color("fe7e8b"), Ground.Circle);
    public static readonly Glyph Knock = new(Load("knock"), new Color("b54efc"), Ground.Circle);
    public static readonly Glyph Lantern = new(Load("lantern"), new Color("ffe300"), Ground.Rays);
    public static readonly Glyph SecretHistories = new(Load("secret_histories"), new Color("ff43f0"), Ground.Rays);
    public static readonly Glyph Time = new(Load("time"), new Color("ff8e3e"), Ground.Rays);
    public static readonly Glyph Health = new(Load("health"), new Color("dd2a4b"), Ground.Pulse, IsPale: true);
    public static readonly Texture2D Logo = Load("sixth_history");

    public static ImageTexture Load(string name)
    {
        using Stream stream = typeof(LicensedArt).Assembly.GetManifestResourceStream("art/" + name)
            ?? throw new FileNotFoundException($"Embedded picture '{name}' is missing.");
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using Image image = new();
        if (bytes[0] == 0xff)
        {
            image.LoadJpgFromBuffer(bytes);
        }
        else
        {
            image.LoadPngFromBuffer(bytes);
        }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
