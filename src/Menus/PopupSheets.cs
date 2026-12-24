using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;

namespace CsUi;

/// <summary>
/// Popups as the sheets that describe cards and aspects: a tile clipped to the corner, the title and the text next to it,
/// and a darker strip at the bottom, which holds the buttons.
/// </summary>
[HarmonyPatch]
internal static class PopupSheets
{
    private enum Glyph
    {
        Eye,
        ClosedEye,
        Skull,
        Triangle,
    }

    private const float Left = 96f;
    private const float Right = 34f;
    private const float TitleTop = 16f;
    private const float TitleHeight = 62f;
    private const float TextTop = 84f;
    private const float TextBottom = 30f;
    private const float Strip = 92f;
    private const float TextLimit = 420f;
    private const float MinHeight = 270f;
    private const float NarrowBy = 47f;

    private const float TileSize = 104f;
    private const float TileTilt = -0.05f;
    private static readonly Vector2 TilePosition = new(-34f, 24f);
    private static readonly Vector2 ClipPosition = new(34f, -10f);

    private static readonly Color StripColor = new("c9bb9b", 0.62f);
    private static readonly Vector2 ButtonSize = new(180f, 72f);
    private static readonly Vector2 PillInset = new(4f, 7f);

    private static readonly Color Calm = new("18c1d0");
    private static readonly Color Danger = new("f2606a");
    private static readonly Color Caution = new("e2cb1c");
    private static readonly Color Asleep = new("8fb0c4");

    private static readonly Shader Tile = Skin.LoadShader("popup_tile");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NVerticalPopup), nameof(NVerticalPopup._Ready))]
    private static void BeforeReady(NVerticalPopup __instance)
    {
        (Glyph glyph, Color paint) = __instance.GetParent() switch
        {
            NAbandonRunConfirmPopup => (Glyph.Skull, Danger),
            NDisconnectConfirmPopup => (Glyph.ClosedEye, Asleep),
            NErrorPopup => (Glyph.Triangle, Danger),
            NConfirmModLoadingPopup => (Glyph.Triangle, Caution),
            _ => (Glyph.Eye, Calm),
        };
        // One popup has a second vanilla sheet around this one, which is narrower than the others.
        if (__instance.GetParent() is NSettingsScreenPopup outer)
        {
            outer.SelfModulate = Colors.Transparent;
            __instance.OffsetLeft -= NarrowBy / 2f;
            __instance.OffsetRight += NarrowBy / 2f;
        }
        __instance.SelfModulate = Colors.Transparent;
        LaySheet(__instance, glyph, paint);

        Label title = __instance.GetNode<Label>("Header");
        Paper.PrintTitle(title, glyph is Glyph.Skull or Glyph.Triangle ? Paper.Warning : Skin.Ink);
        title.OffsetLeft = Left;
        title.OffsetRight = -Right;
        title.OffsetTop = TitleTop;
        title.OffsetBottom = TitleTop + TitleHeight;
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.VerticalAlignment = VerticalAlignment.Center;

        RichTextLabel text = __instance.GetNode<RichTextLabel>("Description");
        Paper.PrintText(text);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.VerticalAlignment = VerticalAlignment.Top;
        // The text always has the room of the longest one, so that its size does not depend on the size of the sheet.
        // It must not take the clicks of the buttons that lie on it when the sheet is short.
        text.AnchorBottom = 0f;
        text.OffsetLeft = Left;
        text.OffsetRight = -Right;
        text.OffsetTop = TextTop;
        text.OffsetBottom = TextTop + TextLimit;
        text.MouseFilter = Control.MouseFilterEnum.Ignore;

        bool isDangerous = glyph is Glyph.Skull or Glyph.ClosedEye;
        PlaceButton(__instance.GetNode<Control>("NoButton"), Left - PillInset.X, Skin.Ink);
        PlaceButton(__instance.GetNode<Control>("YesButton"), -Right - ButtonSize.X + PillInset.X, isDangerous ? Paper.Warning : Skin.Ink);
    }

    /// <summary>Makes the sheet as tall as its text needs, around the same middle.</summary>
    public static void FitSheet(NVerticalPopup popup)
    {
        if (!popup.HasNode(Paper.NodeName))
        {
            return;
        }
        float text = popup.GetNode<RichTextLabel>("Description").GetContentHeight();
        float height = Mathf.Max(MinHeight, TextTop + Mathf.Min(text, TextLimit) + TextBottom + Strip);
        float change = Mathf.Round((height - popup.Size.Y) / 2f);
        popup.OffsetTop -= change;
        popup.OffsetBottom += change;
    }

    private static void LaySheet(Control popup, Glyph glyph, Color paint)
    {
        ColorRect sheet = Paper.Make();
        popup.AddChild(sheet);
        popup.MoveChild(sheet, 0);
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        ColorRect strip = new() { Color = StripColor, MouseFilter = Control.MouseFilterEnum.Ignore };
        sheet.AddChild(strip);
        strip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        strip.OffsetLeft = 3f;
        strip.OffsetRight = -3f;
        strip.OffsetTop = -Strip;
        strip.OffsetBottom = -3f;

        ShaderMaterial material = new() { Shader = Tile };
        material.SetShaderParameter("glyph", (int)glyph);
        material.SetShaderParameter("paint", new Vector3(paint.R, paint.G, paint.B));
        ColorRect tile = new()
        {
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = TilePosition,
            Size = new Vector2(TileSize, TileSize),
            PivotOffset = new Vector2(TileSize, TileSize) / 2f,
            Rotation = TileTilt,
        };
        sheet.AddChild(tile);
        sheet.AddChild(Paper.MakeClip(ClipPosition));
    }

    private static void PlaceButton(Control button, float left, Color color)
    {
        button.OffsetLeft = left;
        button.OffsetRight = left + ButtonSize.X;
        button.OffsetTop = -(Strip + ButtonSize.Y) / 2f;
        button.OffsetBottom = button.OffsetTop + ButtonSize.Y;

        // The vanilla images are a little larger than the buttons.
        Control visuals = button.GetNode<Control>("Visuals");
        Rect2 pill = new Rect2(-visuals.Position, ButtonSize).GrowIndividual(-PillInset.X, -PillInset.Y, -PillInset.X, -PillInset.Y);
        TextureRect image = visuals.GetNode<TextureRect>("Image");
        PaperButton.Print(image, pill);
        ShaderMaterial material = (ShaderMaterial)image.Material;
        material.SetShaderParameter(PaperWidgets.V, 1f);
        material.SetShaderParameter("s", 1f);
        Label label = visuals.GetNode<Label>("Label");
        label.CustomMinimumSize = Vector2.Zero;
        PaperButton.PrintLabel(label, pill.GrowIndividual(-14f, 0f, -14f, 0f), color);
    }

    // Vanilla keeps the material of the outline, which has to be there while the button gets ready.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPopupYesNoButton), nameof(NPopupYesNoButton._Ready))]
    private static void AfterButton(NPopupYesNoButton __instance, Control ____visuals, Control ____outline)
    {
        Rect2 pill = new Rect2(-____visuals.Position, ButtonSize).GrowIndividual(-PillInset.X, -PillInset.Y, -PillInset.X, -PillInset.Y);
        PaperButton.PrintGlow((TextureRect)____outline, pill);
        ____outline.SelfModulate = Colors.Transparent;
    }

    // Vanilla paints the outline gold on hover and black otherwise.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPopupYesNoButton), "OnFocus")]
    private static void AfterFocus(Control ____outline) => ____outline.SelfModulate = Colors.White;
}

/// <summary>Vanilla sets the text before or after the popup is ready.</summary>
[HarmonyPatch]
internal static class PopupTextPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetDeclaredMethods(typeof(NVerticalPopup))
            .Where(method => method.Name is nameof(NVerticalPopup._Ready) or nameof(NVerticalPopup.SetText));

    [HarmonyPostfix]
    private static void AfterText(NVerticalPopup __instance) => PopupSheets.FitSheet(__instance);
}

/// <summary>Takes the glow away from the buttons of popups.</summary>
[HarmonyPatch]
internal static class PopupButtonRestPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.DeclaredMethod(typeof(NPopupYesNoButton), "OnUnfocus"),
        AccessTools.DeclaredMethod(typeof(NPopupYesNoButton), "OnRelease"),
    ];

    [HarmonyPostfix]
    private static void AfterRest(Control ____outline) => ____outline.SelfModulate = Colors.Transparent;
}
