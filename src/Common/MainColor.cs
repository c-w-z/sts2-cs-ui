using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace CsUi;

/// <summary>Finds the flat color that an icon or a picture is printed in: its most common strong hue.</summary>
internal static class MainColor
{
    private const int SampleSize = 32;
    private const int Bins = 24;

    // Icons with less color than this are printed in a neutral tone, and pictures in a muted one.
    private const float MinColorfulness = 0.09f;

    public static readonly Color Neutral = new("938d74");
    private static readonly Dictionary<string, Color> Known = new();
    private static readonly Dictionary<string, Color> Pictures = LoadPictures();

    /// <summary>Neutral if there is no icon, because a picture of another mod could not be loaded.</summary>
    public static Color Of(Texture2D? icon)
    {
        if (icon == null)
        {
            return Neutral;
        }
        // Icons that another mod makes at runtime have no path.
        if (icon.ResourcePath.Length == 0)
        {
            return Measure(icon);
        }
        if (!Known.TryGetValue(icon.ResourcePath, out Color color))
        {
            color = Measure(icon);
            Known[icon.ResourcePath] = color;
        }
        return color;
    }

    /// <summary>Null for a part of an atlas, which takes too long to read back while the player waits for something small.</summary>
    public static Color? OfLoose(Texture2D? icon) => icon is AtlasTexture ? null : Of(icon);

    /// <summary>
    /// The pictures of the game's cards are parts of one large atlas, which is too slow to measure in a fight. Their
    /// colors come from a list, and those of other pictures are measured. Null if neither works.
    /// </summary>
    public static Color? OfPicture(Texture2D picture)
    {
        string path = picture.ResourcePath;
        if (Pictures.TryGetValue(path, out Color color))
        {
            return color;
        }
        if (picture is AtlasTexture)
        {
            return null;
        }
        color = Measure(picture, isPicture: true);
        if (path.Length > 0)
        {
            Pictures[path] = color;
        }
        return color;
    }

    // The list has to be written again when the game changes the pictures of its cards: see the skill add-art.
    private static Dictionary<string, Color> LoadPictures()
    {
        using Stream stream = typeof(MainColor).Assembly.GetManifestResourceStream("card_colors")
            ?? throw new FileNotFoundException("The embedded list of card colors is missing.");
        using StreamReader reader = new(stream);
        Dictionary<string, Color> colors = new();
        while (reader.ReadLine() is { } line)
        {
            int gap = line.IndexOf(' ');
            colors[$"res://images/atlases/card_atlas.sprites/{line.AsSpan(0, gap)}.tres"] = new Color(line[(gap + 1)..]);
        }
        return colors;
    }

    /// <summary>Godot returns an empty image for a part of a compressed atlas, so its blocks are copied here.</summary>
    private static Image? ImageOf(Texture2D icon)
    {
        if (icon is not AtlasTexture { Atlas: { } atlas } part)
        {
            return icon.GetImage();
        }
        using Image whole = atlas.GetImage();
        Rect2I region = (Rect2I)part.Region;
        if (!whole.IsCompressed())
        {
            return whole.GetRegion(region);
        }
        const int blockSide = 4;
        Vector2I first = region.Position / blockSide;
        Vector2I size = (region.End + Vector2I.One * (blockSide - 1)) / blockSide - first;
        int columns = (whole.GetWidth() + blockSide - 1) / blockSide;
        int rows = (whole.GetHeight() + blockSide - 1) / blockSide;
        byte[] blocks = whole.GetData();
        int blockSize = blocks.Length / (columns * rows) >= 16 ? 16 : 8;
        byte[] copy = new byte[size.X * size.Y * blockSize];
        for (int row = 0; row < size.Y; row++)
        {
            Array.Copy(blocks, ((first.Y + row) * columns + first.X) * blockSize, copy, row * size.X * blockSize, size.X * blockSize);
        }
        return Image.CreateFromData(size.X * blockSide, size.Y * blockSide, false, whole.GetFormat(), copy);
    }

    private static Color Measure(Texture2D icon, bool isPicture = false)
    {
        using Image? image = ImageOf(icon);
        if (image == null || image.IsEmpty() || (image.IsCompressed() && image.Decompress() != Error.Ok))
        {
            return Neutral;
        }
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        image.Resize(SampleSize, SampleSize, Image.Interpolation.Bilinear);
        ReadOnlySpan<byte> pixels = image.GetData();

        Span<float> weights = stackalloc float[Bins];
        Span<float> saturations = stackalloc float[Bins];
        weights.Clear();
        saturations.Clear();
        int opaque = 0;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] < 160)
            {
                continue;
            }
            opaque++;
            Color.Color8(pixels[i], pixels[i + 1], pixels[i + 2]).ToHsv(out float hue, out float saturation, out float value);
            float weight = saturation * saturation * value;
            int bin = (int)(hue * Bins) % Bins;
            weights[bin] += weight;
            saturations[bin] += weight * saturation;
        }

        // The strongest three neighboring bins, and the hue at their center of mass.
        int peak = 0;
        float strongest = 0f;
        for (int bin = 0; bin < Bins; bin++)
        {
            float sum = weights[bin] + weights[(bin + 1) % Bins] + weights[(bin + Bins - 1) % Bins];
            if (sum > strongest)
            {
                strongest = sum;
                peak = bin;
            }
        }
        bool isMuted = opaque == 0 || strongest / opaque < MinColorfulness;
        if (strongest <= 0f || (isMuted && !isPicture))
        {
            return Neutral;
        }
        int before = (peak + Bins - 1) % Bins;
        int after = (peak + 1) % Bins;
        float center = (peak + 0.5f + (weights[after] - weights[before]) / strongest) / Bins;
        float strength = (saturations[before] + saturations[peak] + saturations[after]) / strongest;
        if (isMuted)
        {
            return Color.FromHsv(Mathf.PosMod(center, 1f), 0.26f, 0.68f);
        }
        return Color.FromHsv(Mathf.PosMod(center, 1f), Mathf.Clamp(strength, 0.45f, 0.78f), 0.84f);
    }
}
