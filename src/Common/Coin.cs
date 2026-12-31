using Godot;

namespace CsUi;

/// <summary>The gold that a player has, as an aspect or a small card that looks the same on every page: a coin on boards.</summary>
internal static class Coin
{
    public static readonly Color Color = new("e0cd12");
    private static readonly Color TooFew = new("7f8683");

    private const float Share = 0.8f;

    private static readonly Shader Look = Skin.LoadShader("coin");

    /// <summary>The coin alone, for a blank square on something that has the color already.</summary>
    public static ShaderMaterial MakePrint(Color color)
    {
        ShaderMaterial print = new() { Shader = Look };
        print.SetShaderParameter("flat_color", color);
        return print;
    }

    /// <summary>For the upper part of a small card.</summary>
    public static TextureRect MakePicture(float size)
    {
        TextureRect picture = SmallCard.MakeIcon(Skin.BlankSquare, Color, PictureKind.Own, size);
        picture.Material = MakePrint(Color);
        return picture;
    }

    public static ColorRect Make(float size) =>
        Aspects.Make(Skin.BlankSquare, size, Color, Ground.Planks, PictureKind.Own, Share, MakePrint(Color));

    /// <summary>In the place of an icon of the game. It is gray as long as the player has too little gold.</summary>
    public static void PutOnTile(TextureRect icon, float size, bool isEnough = true)
    {
        icon.Texture = Skin.BlankSquare;
        Aspects.PutOnTile(icon, size, isEnough ? Color : TooFew, Ground.Planks, PictureKind.Own, Share, MakePrint);
    }
}
