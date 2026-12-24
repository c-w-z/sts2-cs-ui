using System.IO;
using Godot;

namespace CsUi;

/// <summary>Shared palette, shaders and blank textures. Everything is drawn by shaders on blank textures.</summary>
internal static class Skin
{
    public static readonly Color Ink = new("080d11");

    public static readonly Shader CardFrame = LoadShader("card_frame");
    public static readonly Shader CardPortrait = LoadShader("card_portrait");
    public static readonly Shader CreatureBase = LoadShader("creature_base");
    public static readonly Shader EnergyVerb = LoadShader("energy_verb");
    public static readonly Shader EndTurn = LoadShader("end_turn");
    public static readonly Shader PillGlow = LoadShader("pill_glow");
    public static readonly Shader Table = LoadShader("table");

    public static readonly ShaderMaterial CardSlot = new() { Shader = LoadShader("card_slot") };
    public static readonly ShaderMaterial CardShadow = new() { Shader = LoadShader("card_shadow") };
    public static readonly ShaderMaterial CostPill = new() { Shader = LoadShader("cost_pill") };
    public static readonly ShaderMaterial InkText = new() { Shader = LoadShader("ink_text") };

    // Only the aspect ratio matters: the shaders draw from UV, never from texels.
    public static readonly Texture2D BlankCard = Blank(150, 211);
    public static readonly Texture2D BlankSquare = Blank(16, 16);
    public static readonly Texture2D BlankSlab = Blank(32, 16);

    /// <summary>White nine-patch with an ink border for Ancient cards, tinted through SelfModulate.</summary>
    public static readonly Texture2D TypePlate = MakeTypePlate();

    /// <summary>Turns a character or pool color into one of the flat, saturated print colors.</summary>
    public static Color Flat(Color color)
    {
        color.ToHsv(out float hue, out float saturation, out _);
        return saturation < 0.25f ? new Color("a8a48f") : Color.FromHsv(hue, Mathf.Min(saturation, 0.78f), 0.93f);
    }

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
        image.FillRect(new Rect2I(3, 8, width - 6, height - 16), Colors.White);
        return ImageTexture.CreateFromImage(image);
    }
}
