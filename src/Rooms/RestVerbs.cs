using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The choices at the campfire are verbs: a drawing of the option is on the tile, its name is on a black plate at the
/// rim, and the rim closes while the option is carried out. Options of other mods show a print of their picture.
/// </summary>
[HarmonyPatch(typeof(NRestSiteButton))]
internal static class RestVerbs
{
    // Vanilla scales everything around this point.
    private static readonly Vector2 Middle = new(125f, 82f);
    private const float StoneWidth = 158f;

    // Fills the tile of verb_front.gdshader.
    private const float PictureWidth = StoneWidth * 0.62f;
    private const float GlyphWidth = StoneWidth * 0.5f;

    private const float PlateTop = 172f;
    private const float PlateHeight = 42f;
    private const float PlatePadding = 18f;
    private const float RingTime = 0.45f;

    private static readonly Color DisabledName = new("6f8686");
    private static readonly Shader Print = Skin.LoadShader("option_print");
    private static readonly ConditionalWeakTable<NRestSiteButton, Verb> Verbs = new();

    private static Glyph? PictureOf(string option) => option switch
    {
        "HEAL" => LicensedArt.Dream,
        "SMITH" => LicensedArt.Forge,
        "MEND" => OwnGlyphs.Health,
        "KINDLE" => LicensedArt.Lantern,
        _ => null,
    };

    private static (VerbGlyph.Kind Glyph, Color Color)? LooksOf(string option) => option switch
    {
        "DIG" => (VerbGlyph.Kind.Spade, new Color("d9a441")),
        "LIFT" => (VerbGlyph.Kind.Dumbbell, new Color("f0843a")),
        "COOK" => (VerbGlyph.Kind.Pot, new Color("e2cb1c")),
        "HATCH" => (VerbGlyph.Kind.Egg, new Color("18c1d0")),
        "CLONE" => (VerbGlyph.Kind.TwoCards, new Color("a452f2")),
        "EVOLVE" => (VerbGlyph.Kind.Feather, new Color("5a9cf0")),
        "RESTORE" => (VerbGlyph.Kind.Bone, new Color("a8a48f")),
        _ => null,
    };

    private sealed class Verb
    {
        public required ColorRect Block { get; init; }
        public required Panel Plate { get; init; }
        public bool IsBusy { get; set; }
        public Tween? Ring { get; set; }
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NRestSiteButton._Ready))]
    private static void BeforeReady(NRestSiteButton __instance)
    {
        Control visuals = __instance.GetNode<Control>("%Visuals");
        visuals.GetNode<CanvasItem>("%Outline").Visible = false;
        ColorRect block = VerbFront.Make(Middle, StoneWidth, MainColor.Neutral);
        visuals.AddChild(block);
        visuals.MoveChild(block, 0);

        TextureRect picture = __instance.GetNode<TextureRect>("%Icon");
        picture.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        picture.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        picture.StretchMode = TextureRect.StretchModeEnum.Scale;
        picture.SetAnchorsPreset(Control.LayoutPreset.TopLeft);

        MegaLabel name = __instance.GetNode<MegaLabel>("%Label");
        Paper.PrintTitle(name, Aspects.NumberColor);
        name.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        name.Size = new Vector2(Middle.X * 2f, PlateHeight);
        name.Position = new Vector2(0f, PlateTop);
        name.VerticalAlignment = VerticalAlignment.Center;
        Panel plate = new() { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        name.AddChild(plate);
        Verbs.Add(__instance, new Verb { Block = block, Plate = plate });
    }

    [HarmonyPostfix]
    [HarmonyPatch("Reload")]
    private static void AfterReload(
        NRestSiteButton __instance, RestSiteOption? ____option, TextureRect ____icon, MegaLabel ____label)
    {
        if (____option == null || !Verbs.TryGetValue(__instance, out Verb? verb) || ____label == null)
        {
            return;
        }
        (VerbGlyph.Kind Glyph, Color Color)? looks = LooksOf(____option.OptionId);
        Glyph? picture = PictureOf(____option.OptionId);
        Color color = looks?.Color ?? picture?.Color ?? MainColor.Of(____icon.Texture);
        if (picture != null)
        {
            ____icon.Texture = Skin.BlankSquare;
            ____icon.Material = picture.MakeInk();
        }
        else if (looks != null)
        {
            ____icon.Texture = Skin.BlankSquare;
            ____icon.Material = VerbGlyph.Make(looks.Value.Glyph);
        }
        else
        {
            ShaderMaterial print = new() { Shader = Print };
            print.SetShaderParameter("flat_color", color);
            ____icon.Material = print;
        }
        bool isPale = (picture != null || looks != null) && !____option.IsEnabled;
        ____icon.SelfModulate = new Color(1f, 1f, 1f, isPale ? 0.35f : 1f);
        ____icon.Size = Vector2.One * (looks != null ? GlyphWidth : PictureWidth);
        ____icon.Position = Middle - ____icon.Size / 2f;
        VerbFront.SetColor(verb.Block, color);
        VerbFront.SetSpent(verb.Block, !____option.IsEnabled);
        ____label.AddThemeColorOverride("font_color", ____option.IsEnabled ? Aspects.NumberColor : DisabledName);
        float width = ____label.GetThemeFont("font")
            .GetStringSize(____label.Text, HorizontalAlignment.Left, -1, ____label.GetThemeFontSize("font_size")).X;
        verb.Plate.Size = new Vector2(width + PlatePadding * 2f, PlateHeight);
        verb.Plate.Position = new Vector2((____label.Size.X - verb.Plate.Size.X) / 2f, 0f);
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    private static void AfterFocus(NRestSiteButton __instance) => SetLit(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch("OnUnfocus")]
    private static void AfterUnfocus(NRestSiteButton __instance) => SetLit(__instance, false);

    private static void SetLit(NRestSiteButton button, bool isLit)
    {
        if (Verbs.TryGetValue(button, out Verb? verb))
        {
            VerbFront.SetLit(verb.Block, isLit);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteButton.RefreshTextState))]
    private static void AfterRefresh(NRestSiteButton __instance, bool ____executingOption)
    {
        if (!Verbs.TryGetValue(__instance, out Verb? verb))
        {
            return;
        }
        if (verb.IsBusy != ____executingOption)
        {
            verb.IsBusy = ____executingOption;
            verb.Ring?.Kill();
            verb.Ring = verb.Block.CreateTween();
            verb.Ring.TweenProperty(verb.Block.Material, VerbFront.Ring, ____executingOption ? 1f : 0f, RingTime);
        }
    }
}

/// <summary>The description of the hovered option lies below the verbs on a sheet that is as large as its text.</summary>
[HarmonyPatch(typeof(NRestSiteRoom))]
internal static class RestSitePaper
{
    private const float HeaderTop = -442f;
    private const float HeaderHeight = 64f;
    private const float ChoicesTop = -322f;
    private const float DescriptionTop = -62f;
    // Many options move closer together, to stay on the screen.
    private const float Separation = 60f;
    private const float MaxWidth = 1640f;

    private static readonly Vector2 Padding = new(34f, 20f);
    private const float MinWidth = 300f;

    private static readonly Color TitleColor = new("9fdfe2");
    private static readonly Color RoomTint = new(0.74f, 0.88f, 0.96f);

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NRestSiteRoom._Ready))]
    private static void BeforeReady(NRestSiteRoom __instance)
    {
        Label header = __instance.GetNode<Label>("%Header");
        Paper.PrintTitle(header, TitleColor);
        header.AddThemeColorOverride("font_outline_color", Skin.Ink);
        header.AddThemeConstantOverride("outline_size", 12);
        Move(header, HeaderTop, HeaderHeight);
        Control choices = __instance.GetNode<Control>("%ChoicesContainer");
        Move(choices, ChoicesTop, choices.OffsetBottom - choices.OffsetTop);

        RichTextLabel description = __instance.GetNode<RichTextLabel>("%Description");
        Move(description, DescriptionTop, description.OffsetBottom - description.OffsetTop);
        Paper.PrintText(description);
        ColorRect sheet = Paper.Make();
        sheet.ShowBehindParent = true;
        description.AddChild(sheet);
        sheet.AddChild(Paper.MakeClip(new Vector2(20f, -14f)));
    }

    private static void Move(Control control, float top, float height)
    {
        control.OffsetTop = top;
        control.OffsetBottom = top + height;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteRoom._Ready))]
    private static void AfterReady(NRestSiteRoom __instance)
    {
        // Vanilla puts the painting of the act below the characters.
        __instance.GetNode("BgContainer").GetChild<CanvasItem>(0).Modulate = RoomTint;
    }

    [HarmonyPostfix]
    [HarmonyPatch("UpdateRestSiteOptions")]
    private static void AfterUpdateOptions(NRestSiteRoom __instance, Control ____choicesContainer)
    {
        int count = __instance.Options.Count;
        if (count > 1 && ____choicesContainer.GetChildCount() > 0)
        {
            float width = ____choicesContainer.GetChild<Control>(-1).CustomMinimumSize.X;
            float separation = Mathf.Min(Separation, (MaxWidth - width * count) / (count - 1));
            ____choicesContainer.AddThemeConstantOverride("separation", (int)separation);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteRoom.SetText))]
    private static void AfterSetText(NRestSiteRoom __instance)
    {
        RichTextLabel description = __instance.GetNode<RichTextLabel>("%Description");
        ColorRect sheet = description.GetNode<ColorRect>(Paper.NodeName);
        float width = Mathf.Max(MinWidth, description.GetContentWidth() + Padding.X * 2f);
        sheet.Size = new Vector2(width, description.GetContentHeight() + Padding.Y * 2f);
        sheet.Position = new Vector2((description.Size.X - width) / 2f, -Padding.Y);
    }
}
