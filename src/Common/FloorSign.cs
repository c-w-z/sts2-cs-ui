using Godot;

namespace CsUi;

/// <summary>The stairs in front of the number of the floor, as an aspect that looks the same on every page.</summary>
internal static class FloorSign
{
    // The picture has a wide border of its own.
    private const float Share = 0.913f;

    private static readonly Color Color = new("3fbfa6");

    public static void PutOnTile(TextureRect icon, float size) => Aspects.PutOnTile(icon, size, Color, Ground.Plain, PictureKind.Icon, Share);
}
