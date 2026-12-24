using System;
using System.Collections.Generic;
using Godot;

namespace CsUi;

/// <summary>Finds the flat color that an icon is printed in: its most common strong hue.</summary>
internal static class MainColor
{
    private const int SampleSize = 32;
    private const int Bins = 24;

    // Icons with less color than this are printed in a muted tone.
    private const float MinColorfulness = 0.09f;

    private static readonly Color Neutral = new("938d74");
    private static readonly Dictionary<string, Color> Known = new();

    public static Color Of(Texture2D icon)
    {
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

    private static Color Measure(Texture2D icon)
    {
        using Image image = icon.GetImage();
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
        if (opaque == 0 || strongest / opaque < MinColorfulness)
        {
            return Neutral;
        }
        int before = (peak + Bins - 1) % Bins;
        int after = (peak + 1) % Bins;
        float center = (peak + 0.5f + (weights[after] - weights[before]) / strongest) / Bins;
        float strength = (saturations[before] + saturations[peak] + saturations[after]) / strongest;
        return Color.FromHsv(Mathf.PosMod(center, 1f), Mathf.Clamp(strength, 0.45f, 0.78f), 0.84f);
    }
}
