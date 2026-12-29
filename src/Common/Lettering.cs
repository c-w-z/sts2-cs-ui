using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Localization.Fonts.FontPathSets;

namespace CsUi;

/// <summary>
/// Latin and Cyrillic text in Philosopher, the typeface of Cultist Simulator, in every language of the game. Other
/// scripts keep the fonts that vanilla has for their languages, also where they occur in another language. All text of
/// the game uses a few shared fonts, so no page has to know about this.
/// </summary>
[HarmonyPatch(typeof(FontManager))]
internal static class Lettering
{
    private const string Russian = "rus";
    // Philosopher lacks letters such as ę and ł. Words would mix two typefaces, so Polish keeps the font of vanilla.
    private const string Polish = "pol";

    /// <summary>The font files of vanilla, and the variation that most of its scenes derive theirs from.</summary>
    private static readonly (string File, string? Shared, FontType Type)[] Faces =
    [
        ("res://fonts/kreon_regular.ttf", "res://themes/kreon_regular_shared.tres", FontType.Regular),
        ("res://fonts/kreon_bold.ttf", "res://themes/kreon_bold_shared.tres", FontType.Bold),
        ("res://fonts/spectral_bold.ttf", "res://themes/spectral_bold_shared.tres", FontType.Bold),
        ("res://fonts/bitter_medium_italic.ttf", null, FontType.Italic),
    ];

    // Godot would load the vanilla files again if nobody held these.
    private static readonly List<(Font Font, FontType Type)> Changed = new();
    private static readonly Dictionary<(string Language, FontType Type), Font> Local = new();
    private static Dictionary<FontType, FontVariation>? _chinese;
    private static bool _isLoading;
    // Of the distance fields, in which the metrics of a font are stored.
    private const int DrawnSize = 48;
    // Lower than the fonts of every language.
    private const float ChineseAscent = 38f;
    private const float ChineseDescent = 9f;

    // Runs before the first patch, which is before any text is on the screen.
    private static void Prepare()
    {
        if (Changed.Count > 0)
        {
            return;
        }
        foreach ((string file, string? shared, FontType type) in Faces)
        {
            FontFile font = ResourceLoader.Load<FontFile>(file);
            FontFile fallback = new() { Data = font.Data };
            font.Data = LoadFace($"Philosopher-{type}");
            font.Fallbacks = [fallback, .. font.Fallbacks];
            Changed.Add((font, type));
            if (shared != null)
            {
                // A variation of a variation only sees the fallbacks of the one that it derives from.
                FontVariation variation = ResourceLoader.Load<FontVariation>(shared);
                variation.Fallbacks = font.Fallbacks;
                Changed.Add((variation, type));
            }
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
    [HarmonyPostfix]
    [HarmonyPatch(nameof(FontManager.NeedsFontSubstitution))]
    private static void AfterNeeds(string language, ref bool __result)
    {
        __result &= language != Russian;
        if (!_isLoading && !HasWidePunctuation(language))
        {
            _isLoading = true;
            TaskHelper.RunSafely(LoadChinese());
        }
    }

    /// <summary>Chinese and Japanese, whose fonts also have the characters of each other.</summary>
    private static bool HasWidePunctuation(string language) => language is "zhs" or "zht" or "jpn";

    [HarmonyPostfix]
    [HarmonyPatch("GetFontForLanguage")]
    private static void AfterFont(string language, FontType type, ref Font? __result)
    {
        if (__result == null)
        {
            return;
        }
        if (!Local.TryGetValue((language, type), out Font? font))
        {
            font = language == Polish ? __result : AddLetters((FontVariation)__result, language, type);
            Local[(language, type)] = font;
            AddChinese(font, type);
        }
        __result = font;
    }

    /// <summary>
    /// Chinese and Japanese share quotation marks, dashes and ellipses with Latin text, but there they have to be as
    /// wide as the other characters. A second set of the files leaves them out.
    /// </summary>
    private static FontVariation AddLetters(FontVariation vanilla, string language, FontType type)
    {
        string name = $"Philosopher-{type}" + (HasWidePunctuation(language) ? "-Letters" : "");
        FontVariation font = new()
        {
            BaseFont = MakeFile(LoadFace(name)),
            // In pixels at every size, and fonts do not take it over from their fallbacks.
            SpacingTop = vanilla.SpacingTop,
            SpacingBottom = vanilla.SpacingBottom,
        };
        FitLine(font, vanilla.GetAscent(DrawnSize) - font.SpacingTop, vanilla.GetDescent(DrawnSize) - font.SpacingBottom);
        font.Fallbacks = [vanilla];
        return font;
    }

    // The same settings as the fonts of vanilla.
    private static FontFile MakeFile(byte[] data) => new()
    {
        Data = data,
        MultichannelSignedDistanceField = true,
        MsdfPixelRange = 24,
        MsdfSize = DrawnSize,
        Hinting = TextServer.Hinting.Light,
    };

    /// <summary>
    /// Names of players and texts of mods can be Chinese in every language. Godot would look for each character in the
    /// fonts of the system, and mix several of them in one word.
    /// </summary>
    private static async Task LoadChinese()
    {
        Dictionary<FontType, FontVariation> fonts =
            await Task.Run(() => Enum.GetValues<FontType>().ToDictionary(type => type, ReadChinese));
        foreach (FontVariation font in fonts.Values)
        {
            FitLine(font, ChineseAscent, ChineseDescent);
        }
        _chinese = fonts;
        foreach ((Font font, FontType type) in Changed)
        {
            AddChinese(font, type);
        }
        foreach (((_, FontType type), Font font) in Local)
        {
            AddChinese(font, type);
        }
    }

    // The files of vanilla come with textures of all common characters, which take much memory for a few names.
    private static FontVariation ReadChinese(FontType type)
    {
        using FontVariation vanilla = ResourceLoader.Load<FontVariation>(
            new ZhsFontPathSet().GetPath(type), cacheMode: ResourceLoader.CacheMode.IgnoreDeep);
        using FontFile file = (FontFile)vanilla.BaseFont;
        return new FontVariation
        {
            BaseFont = MakeFile(file.Data),
            VariationTransform = vanilla.VariationTransform,
            BaselineOffset = vanilla.BaselineOffset,
        };
    }

    /// <summary>
    /// Lines are as high as the highest of their fonts, so another one would move the text on every page. Do this
    /// before the font has fallbacks.
    /// </summary>
    private static void FitLine(FontVariation font, float ascent, float descent)
    {
        float height = font.GetHeight(DrawnSize);
        TextServer server = TextServerManager.GetPrimaryInterface();
        Rid rid = font.GetRids()[0];
        server.FontSetAscent(rid, DrawnSize, ascent);
        server.FontSetDescent(rid, DrawnSize, descent);
        // Godot multiplies the offset by the height.
        font.BaselineOffset *= height / font.GetHeight(DrawnSize);
    }

    private static void AddChinese(Font font, FontType type)
    {
        if (_chinese != null)
        {
            font.Fallbacks = [.. font.Fallbacks, _chinese[type]];
        }
    }
}
