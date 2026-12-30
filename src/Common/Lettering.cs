using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Localization.Fonts.FontPathSets;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace CsUi;

/// <summary>
/// Latin and Cyrillic text in Philosopher, the typeface of Cultist Simulator, in every language of the game. Other
/// scripts keep the fonts that vanilla has for their languages, also where they occur in another language. All text of
/// the game uses a few shared fonts, so no page has to know about this. Players can turn it off. Then every text has the
/// font of vanilla.
/// </summary>
[HarmonyPatch(typeof(FontManager))]
internal static class Lettering
{
    private const string Russian = "rus";
    private const string BoldPath = "res://themes/kreon_bold_shared.tres";
    // Of the distance fields, in which the metrics of a font are stored.
    private const int DrawnSize = 48;
    // Lower than the fonts of every language.
    private const float ChineseAscent = 38f;
    private const float ChineseDescent = 9f;

    /// <summary>The font files of vanilla, and the variation that most of its scenes derive theirs from.</summary>
    private static readonly Face[] Faces =
    [
        new("res://fonts/kreon_regular.ttf", "res://themes/kreon_regular_shared.tres", FontType.Regular),
        new("res://fonts/kreon_bold.ttf", BoldPath, FontType.Bold),
        new("res://fonts/spectral_bold.ttf", "res://themes/spectral_bold_shared.tres", FontType.Bold),
        new("res://fonts/bitter_medium_italic.ttf", null, FontType.Italic),
    ];

    private static readonly Dictionary<(string Language, FontType Type), LocalFont> Local = new();
    private static readonly ConditionalWeakTable<Control, Title> Titles = new();
    private static readonly SavedChoice Choice = new("letters.txt", 1f, 1f, 0f);

    private static readonly Action<MegaLabel> FitLabel =
        AccessTools.MethodDelegate<Action<MegaLabel>>(AccessTools.Method(typeof(MegaLabel), "AdjustFontSize"));
    private static readonly Action<MegaRichTextLabel> FitText =
        AccessTools.MethodDelegate<Action<MegaRichTextLabel>>(AccessTools.Method(typeof(MegaRichTextLabel), "AdjustFontSize"));

    private static Dictionary<FontType, FontVariation>? _chinese;
    private static bool _isStarted;
    private static bool _isLoading;

    /// <summary>A text that is bold, and the font that it had before.</summary>
    private sealed record Title(StringName Name, Font? Vanilla, Font? Latin);

    /// <summary>0 are the fonts of this mod, 1 are those of vanilla.</summary>
    public static int Index => Choice.Index;

    private static bool IsOn => Choice.Value > 0f;

    /// <summary>Philosopher lacks letters such as ę and ł. Words would mix two typefaces, so Polish keeps the font of vanilla.</summary>
    private static bool HasLettersFor(string language) => language != "pol";

    /// <summary>Changes all text at once, also on the screen.</summary>
    public static void Set(int index)
    {
        if (index == Index)
        {
            return;
        }
        Choice.Set(index);
        ShowFonts();
        string language = LocManager.Instance.Language;
        List<Node> texts = NGame.Instance!.GetChildrenRecursive<Node>().Where(node => node is MegaLabel or MegaRichTextLabel).ToList();
        // Texts keep the font that they got when they were made, and in Russian that is another one for each choice.
        if (language == Russian)
        {
            foreach (Node text in texts)
            {
                (text as MegaLabel)?.RefreshFont();
                (text as MegaRichTextLabel)?.RefreshFont();
            }
        }
        foreach ((Control control, Title title) in Titles.ToList())
        {
            if (GodotObject.IsInstanceValid(control))
            {
                Print(control, title);
            }
        }
        foreach (Node text in texts)
        {
            Fit(text);
        }
        FontManager.NeedsFontSubstitution(language);
    }

    /// <summary>
    /// Makes a text bold, unless the player wants the fonts of vanilla. The method that vanilla has for this does nothing
    /// in languages with Latin letters. There the font is <paramref name="latin"/>, or the usual bold one.
    /// </summary>
    public static void SetBold(this Control control, StringName name, Font? latin = null)
    {
        if (!Titles.TryGetValue(control, out Title? title))
        {
            title = new Title(name, control.HasThemeFontOverride(name) ? control.GetThemeFont(name) : null, latin);
            Titles.Add(control, title);
        }
        Print(control, title);
    }

    /// <summary>These choose a font again when they are ready, and when the language changes.</summary>
    [HarmonyPatch]
    private static class Refreshed
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(MegaLabel), nameof(MegaLabel.RefreshFont)),
            AccessTools.Method(typeof(MegaRichTextLabel), nameof(MegaRichTextLabel.RefreshFont)),
        ];

        private static void Postfix(Control __instance)
        {
            if (Titles.TryGetValue(__instance, out Title? title))
            {
                Print(__instance, title);
            }
        }
    }

    private static void Print(Control control, Title title)
    {
        // Some notices are older than the first language.
        if (LocManager.Instance is not { } texts)
        {
            return;
        }
        Font? font = FontManager.GetSubstituteFont(texts.Language, IsOn ? FontType.Bold : FontType.Regular)
            ?? (IsOn ? title.Latin ?? (IsBold(title.Vanilla) ? title.Vanilla : ResourceLoader.Load<Font>(BoldPath)) : title.Vanilla);
        if (font == null)
        {
            control.RemoveThemeFontOverride(title.Name);
        }
        else if (control.HasThemeFontOverride(title.Name) && control.GetThemeFont(title.Name) == font)
        {
            return;
        }
        else
        {
            control.AddThemeFontOverride(title.Name, font);
        }
        Fit(control);
    }

    private static bool IsBold(Font? font)
    {
        while (font is FontVariation variation)
        {
            font = variation.BaseFont;
        }
        return font != null && Faces.Any(face => face.Type == FontType.Bold && face.File == font.ResourcePath);
    }

    /// <summary>Vanilla chooses the size of a text only when the text or its place changes.</summary>
    private static void Fit(Node text)
    {
        if (!text.IsNodeReady())
        {
            return;
        }
        if (text is MegaLabel { AutoSizeEnabled: true } label)
        {
            FitLabel(label);
        }
        else if (text is MegaRichTextLabel { AutoSizeEnabled: true } paragraph)
        {
            FitText(paragraph);
        }
    }

    // Every text of the game asks this first. Vanilla has other fonts for Russian, because its usual ones have no Cyrillic
    // letters.
    [HarmonyPostfix]
    [HarmonyPatch(nameof(FontManager.NeedsFontSubstitution))]
    private static void AfterNeeds(string language, ref bool __result)
    {
        if (!IsOn)
        {
            return;
        }
        __result &= language != Russian;
        if (!_isStarted)
        {
            _isStarted = true;
            ShowFonts();
        }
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
        if (!Local.TryGetValue((language, type), out LocalFont? font))
        {
            font = new LocalFont((FontVariation)__result, language, type);
            Local[(language, type)] = font;
            font.Show();
        }
        __result = font.Font;
    }

    private static void ShowFonts()
    {
        foreach (Face face in Faces)
        {
            face.Show();
        }
        foreach (LocalFont font in Local.Values)
        {
            font.Show();
        }
    }

    /// <summary>
    /// Adds the font for Chinese, once it is loaded. <paramref name="offset"/> is how far the language moves its text
    /// from the baseline, in pixels at <see cref="DrawnSize"/>. The Chinese has to move with it.
    /// </summary>
    private static Font[] WithChinese(ref FontVariation? names, FontType type, float offset, params Font[] fonts)
    {
        if (_chinese == null)
        {
            return fonts;
        }
        if (names == null)
        {
            FontVariation chinese = _chinese[type];
            names = new FontVariation
            {
                BaseFont = chinese.BaseFont,
                VariationTransform = chinese.VariationTransform,
                // Godot multiplies it by the height.
                BaselineOffset = offset / (ChineseAscent + ChineseDescent),
            };
            FitLine(names, ChineseAscent, ChineseDescent);
        }
        return [.. fonts, names];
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
        Dictionary<FontType, (FontVariation Vanilla, FontVariation Font)> fonts =
            await Task.Run(() => Enum.GetValues<FontType>().ToDictionary(type => type, ReadChinese));
        foreach ((FontVariation vanilla, _) in fonts.Values)
        {
            // Godot gives both the same font if the game loads it at the same time.
            if (Local.Values.All(local => local.Vanilla != vanilla))
            {
                vanilla.BaseFont.Dispose();
                vanilla.Dispose();
            }
        }
        _chinese = fonts.ToDictionary(pair => pair.Key, pair => pair.Value.Font);
        if (IsOn)
        {
            ShowFonts();
        }
    }

    // The files of vanilla come with textures of all common characters, which take much memory for a few names.
    private static (FontVariation Vanilla, FontVariation Font) ReadChinese(FontType type)
    {
        FontVariation vanilla = ResourceLoader.Load<FontVariation>(
            new ZhsFontPathSet().GetPath(type), cacheMode: ResourceLoader.CacheMode.IgnoreDeep);
        return (vanilla, new FontVariation
        {
            BaseFont = MakeFile(((FontFile)vanilla.BaseFont).Data),
            VariationTransform = vanilla.VariationTransform,
        });
    }

    /// <summary>
    /// Lines are as high as the highest of their fonts, so another one would move the text on every page. Do this
    /// before the font has fallbacks.
    /// </summary>
    private static void FitLine(FontVariation font, float ascent, float descent)
    {
        TextServer server = TextServerManager.GetPrimaryInterface();
        Rid rid = font.GetRids()[0];
        server.FontSetAscent(rid, DrawnSize, ascent);
        server.FontSetDescent(rid, DrawnSize, descent);
    }

    /// <summary>One of the usual fonts of vanilla. Only its contents change, because many scenes have it.</summary>
    private sealed class Face(string file, string? shared, FontType type)
    {
        // Godot would load the vanilla files again if nobody held these.
        private FontFile? _font;
        private FontVariation? _shared;
        private byte[]? _vanilla;
        // The letters of vanilla, for what Philosopher does not have.
        private FontFile? _rest;
        private FontVariation? _names;
        private bool _isChanged;

        public string File => file;

        public FontType Type => type;

        public void Show()
        {
            if (!IsOn && !_isChanged)
            {
                return;
            }
            if (_font == null)
            {
                _font = ResourceLoader.Load<FontFile>(file);
                _vanilla = _font.Data;
                _rest = new FontFile { Data = _vanilla };
                _shared = shared == null ? null : ResourceLoader.Load<FontVariation>(shared);
            }
            if (_isChanged != IsOn)
            {
                _isChanged = IsOn;
                _font.Data = IsOn ? LoadFace($"Philosopher-{type}") : _vanilla;
            }
            _font.Fallbacks = IsOn ? [.. WithChinese(ref _names, type, 0f, _rest!)] : [];
            if (_shared != null)
            {
                // A variation of a variation only sees the fallbacks of the one that it derives from.
                _shared.Fallbacks = _font.Fallbacks;
            }
        }
    }

    /// <summary>A font that vanilla has for one language, with Philosopher before it. Texts keep it when the player chooses.</summary>
    private sealed class LocalFont(FontVariation vanilla, string language, FontType type)
    {
        private FontFile? _letters;
        private FontVariation? _names;

        public FontVariation Vanilla => vanilla;

        public FontVariation Font { get; } = new()
        {
            // In pixels at every size, and fonts do not take it over from their fallbacks.
            SpacingTop = vanilla.SpacingTop,
            SpacingBottom = vanilla.SpacingBottom,
            // Vanilla moves all text of a language, and figures have to stay in the middle of its characters.
            BaselineOffset = vanilla.BaselineOffset,
        };

        public void Show()
        {
            bool hasLetters = IsOn && HasLettersFor(language);
            Font.Fallbacks = [];
            Font.BaseFont = hasLetters ? _letters ??= MakeLetters() : vanilla.BaseFont;
            Font.VariationTransform = hasLetters ? Transform2D.Identity : vanilla.VariationTransform;
            if (IsOn)
            {
                float height = vanilla.GetHeight(DrawnSize) - vanilla.SpacingTop - vanilla.SpacingBottom;
                Font[] rest = hasLetters ? [vanilla] : [];
                Font.Fallbacks = [.. WithChinese(ref _names, type, vanilla.BaselineOffset * height, rest)];
            }
        }

        /// <summary>
        /// Chinese and Japanese share quotation marks, dashes and ellipses with Latin text, but there they have to be as
        /// wide as the other characters. A second set of the files leaves them out.
        /// </summary>
        private FontFile MakeLetters()
        {
            FontFile letters = MakeFile(LoadFace($"Philosopher-{type}" + (HasWidePunctuation(language) ? "-Letters" : "")));
            using FontVariation line = new() { BaseFont = letters };
            FitLine(line, vanilla.GetAscent(DrawnSize) - vanilla.SpacingTop, vanilla.GetDescent(DrawnSize) - vanilla.SpacingBottom);
            return letters;
        }
    }
}
