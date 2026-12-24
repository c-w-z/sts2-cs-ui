using System.IO;
using Godot;

namespace CsUi;

/// <summary>Shared palette, shaders and blank textures. Everything is drawn by shaders on blank textures.</summary>
internal static class Skin
{
    public static readonly Color Gold = new("c9a45c");
    public static readonly Color Parchment = new("d9cba8");
    public static readonly Color Ink = new("12100f");

    public static readonly Shader CardFrame = LoadShader("card_frame");
    public static readonly Shader CardPortrait = LoadShader("card_portrait");
    public static readonly Shader CostTile = LoadShader("cost_tile");
    public static readonly Shader EnergyVerb = LoadShader("energy_verb");
    public static readonly Shader EndTurn = LoadShader("end_turn");
    public static readonly Shader SlabGlow = LoadShader("slab_glow");
    public static readonly Shader Table = LoadShader("table");

    public static readonly ShaderMaterial CardShadow = new() { Shader = LoadShader("card_shadow") };

    // Only the aspect ratio matters: the shaders draw from UV, never from texels.
    public static readonly Texture2D BlankCard = Blank(150, 211);
    public static readonly Texture2D BlankSquare = Blank(16, 16);
    public static readonly Texture2D BlankSlab = Blank(32, 16);

    /// <summary>Nine-patch plate that fits the vanilla type plaque margins (13 left, 12 right).</summary>
    public static readonly Texture2D TypePlate = MakeTypePlate();

    private static Shader LoadShader(string name)
    {
        using Stream stream = typeof(Skin).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded shader '{name}' is missing.");
        using StreamReader reader = new(stream);
        return new Shader { Code = reader.ReadToEnd() };
    }

    private static ImageTexture Blank(int width, int height)
    {
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.L8);
        image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture MakeTypePlate()
    {
        const int width = 40;
        const int height = 37;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        image.FillRect(new Rect2I(0, 5, width, height - 10), Ink);
        image.FillRect(new Rect2I(2, 7, width - 4, height - 14), Gold);
        image.FillRect(new Rect2I(3, 8, width - 6, height - 16), Parchment);
        return ImageTexture.CreateFromImage(image);
    }
}
