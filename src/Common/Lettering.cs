using System.Collections.Generic;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace CsUi;

/// <summary>
/// Latin and Cyrillic text in Philosopher, the typeface of Cultist Simulator. All text of the game uses a few shared font
/// files, so only their contents change. The vanilla letters stay as a fallback for what Philosopher does not have.
/// </summary>
[HarmonyPatch(typeof(FontManager), nameof(FontManager.NeedsFontSubstitution))]
internal static class Lettering
{
    private const string Russian = "rus";

    private static readonly (string Vanilla, string Name)[] Faces =
    [
        ("res://fonts/kreon_regular.ttf", "Philosopher-Regular"),
        ("res://fonts/kreon_bold.ttf", "Philosopher-Bold"),
        ("res://fonts/spectral_bold.ttf", "Philosopher-Bold"),
        ("res://fonts/bitter_medium_italic.ttf", "Philosopher-Italic"),
    ];

    // Godot would load the vanilla files again if nobody held these.
    private static readonly List<FontFile> Changed = new();

    // Runs before the first patch, which is before any text is on the screen.
    private static void Prepare()
    {
        if (Changed.Count > 0)
        {
            return;
        }
        foreach ((string vanilla, string name) in Faces)
        {
            FontFile font = ResourceLoader.Load<FontFile>(vanilla);
            FontFile fallback = new() { Data = font.Data };
            font.Data = LoadFace(name);
            font.Fallbacks = [fallback, .. font.Fallbacks];
            Changed.Add(font);
        }
    }

    // The game draws text from distance fields, which break on points that nearly coincide. The files were cleaned of them.
    private static byte[] LoadFace(string name)
    {
        using Stream stream = typeof(Lettering).Assembly.GetManifestResourceStream($"fonts/{name}")
            ?? throw new FileNotFoundException($"Embedded font '{name}' is missing.");
        using MemoryStream data = new();
        stream.CopyTo(data);
        return data.ToArray();
    }

    /// <summary>Vanilla has other fonts for Russian, because its usual ones have no Cyrillic letters.</summary>
    private static void Postfix(string language, ref bool __result) => __result &= language != Russian;
}
