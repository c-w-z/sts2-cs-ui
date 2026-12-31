using Godot;
using MegaCrit.Sts2.Core.Models;

namespace CsUi;

/// <summary>
/// How a relic or a potion looks wherever it is shown: its picture, the color of its picture and the ground behind it.
/// The pages only tell its size and its place.
/// </summary>
internal readonly record struct Ware(Texture2D? Picture, Color Color, Ground Ground)
{
    public const Ground RelicGround = Ground.Planks;

    public static Ware Of(RelicModel relic) => OfRelic(relic.BigIcon);

    /// <summary>For a relic of which vanilla shows another picture, or only the picture is known.</summary>
    public static Ware OfRelic(Texture2D? picture) => new(picture, MainColor.Of(picture), RelicGround);

    public static Ware Of(PotionModel potion) => new(potion.LargeImage, MainColor.Of(potion.LargeImage), Ground.Bands);

    /// <summary>The material for its picture.</summary>
    public ShaderMaterial MakePrint() => SmallCard.IconPrint(Color, PictureKind.Ware);

    /// <summary>A new tile with its picture.</summary>
    public ColorRect MakeTile(float size) => Aspects.Make(Picture, size, Color, Ground, PictureKind.Ware);

    /// <summary>Puts a tile behind an icon that vanilla made for it.</summary>
    public void PutOnTile(TextureRect icon, float size, float share) =>
        Aspects.PutOnTile(icon, size, Color, Ground, PictureKind.Ware, share);
}
