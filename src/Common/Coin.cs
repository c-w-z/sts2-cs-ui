using Godot;

namespace CsUi;

/// <summary>The gold that a player has, as an aspect that looks the same on every page: the coin of the top bar on rays.</summary>
internal static class Coin
{
    public static readonly Color Color = new("e3bd1e");

    public static Texture2D Picture =>
        ResourceLoader.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/top_bar/top_bar_gold.tres");

    public static ColorRect Make(float size) => Aspects.Make(Picture, size, Color, Aspects.Pattern.Rays);

    /// <summary>In the place of an icon of the game.</summary>
    public static void PutOnTile(TextureRect icon, float size)
    {
        icon.Texture = Picture;
        Aspects.PutOnTile(icon, size, Color, Aspects.Pattern.Rays);
    }
}
