using System.IO;
using Godot;

namespace CsUi;

/// <summary>
/// Pictures by Weather Factory. Only the ones listed at the end of their Sixth History Community Licence may be used, and
/// only together with the Sixth History logo.
/// </summary>
internal static class LicensedArt
{
    public static readonly Texture2D Dream = Load("dream");
    public static readonly Texture2D Forge = Load("forge");
    public static readonly Texture2D Heart = Load("heart");
    public static readonly Texture2D Lantern = Load("lantern");
    public static readonly Texture2D Time = Load("time");
    public static readonly Texture2D Logo = Load("sixth_history");

    /// <summary>Shows a picture in the middle of an icon and hides the icon itself, so that its layout stays.</summary>
    public static void Cover(TextureRect icon, Texture2D picture, float size)
    {
        icon.SelfModulate = Colors.Transparent;
        TextureRect cover = new()
        {
            Texture = picture,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        icon.AddChild(cover);
        cover.SetAnchorsPreset(Control.LayoutPreset.Center);
        cover.OffsetLeft = -size / 2f;
        cover.OffsetTop = -size / 2f;
        cover.OffsetRight = size / 2f;
        cover.OffsetBottom = size / 2f;
    }

    private static ImageTexture Load(string name)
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
