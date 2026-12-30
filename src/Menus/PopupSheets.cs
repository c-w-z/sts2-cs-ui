using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;

namespace CsUi;

/// <summary>
/// Popups as the sheets that describe cards and aspects: a tile clipped to the corner, the title and the text next to it,
/// and a darker strip at the bottom, which holds the buttons. Other mods change the text, move the parts or add buttons after
/// the popup is ready, so everything gets its place again whenever the text was laid out.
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
    private const float LabelInset = 14f;
    private const float ButtonGap = 12f;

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
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.VerticalAlignment = VerticalAlignment.Center;

        RichTextLabel text = __instance.GetNode<RichTextLabel>("Description");
        Paper.PrintText(text);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.VerticalAlignment = VerticalAlignment.Top;
        // It must not take the clicks of the buttons that lie on it when the sheet is short.
        text.MouseFilter = Control.MouseFilterEnum.Ignore;
        text.Finished += () => Callable.From(() => Arrange(__instance)).CallDeferred();

        bool isDangerous = glyph is Glyph.Skull or Glyph.ClosedEye;
        PrintLabel(__instance.GetNode<Control>("NoButton"), Skin.Ink);
        PrintLabel(__instance.GetNode<Control>("YesButton"), isDangerous ? Paper.Warning : Skin.Ink);
    }

    /// <summary>Puts everything in its place, on a sheet as tall as the text needs, around the same middle.</summary>
    public static void Arrange(NVerticalPopup popup)
    {
        if (!GodotObject.IsInstanceValid(popup) || !popup.HasNode(Paper.NodeName))
        {
            return;
        }
        Label title = popup.GetNode<Label>("Header");
        Place(title, Control.LayoutPreset.TopWide, new Rect2(Left, TitleTop, -Right - Left, TitleHeight));
        // The text always has the room of the longest one, so that its size does not depend on the size of the sheet.
        RichTextLabel text = popup.GetNode<RichTextLabel>("Description");
        // A title with two lines makes its label taller.
        float textTop = TextTop + title.Size.Y - TitleHeight;
        Place(text, Control.LayoutPreset.TopWide, new Rect2(Left, textTop, -Right - Left, TextLimit));

        float height = Mathf.Max(MinHeight, textTop + Mathf.Min(text.GetContentHeight(), TextLimit) + TextBottom + Strip);
        float change = Mathf.Round((height - popup.Size.Y) / 2f);
        popup.OffsetTop -= change;
        popup.OffsetBottom += change;

        Control no = popup.GetNode<Control>("NoButton");
        Control yes = popup.GetNode<Control>("YesButton");
        float top = -(Strip + ButtonSize.Y) / 2f;
        Place(no, Control.LayoutPreset.BottomLeft, new Rect2(new Vector2(Left - PillInset.X, top), ButtonSize));
        Place(yes, Control.LayoutPreset.BottomRight, new Rect2(new Vector2(-Right - ButtonSize.X + PillInset.X, top), ButtonSize));
        FitPill(no);
        FitPill(yes);
        PlaceAddedButtons(popup, no, yes, top);
    }

    private static void Place(Control part, Control.LayoutPreset anchors, Rect2 offsets)
    {
        part.SetAnchorsPreset(anchors);
        part.OffsetLeft = offsets.Position.X;
        part.OffsetTop = offsets.Position.Y;
        part.OffsetRight = offsets.End.X;
        part.OffsetBottom = offsets.End.Y;
    }

    /// <summary>Buttons of other mods share the room between the two of vanilla.</summary>
    private static void PlaceAddedButtons(NVerticalPopup popup, Control no, Control yes, float top)
    {
        NClickableControl[] added = [.. popup.GetChildren().OfType<NClickableControl>()
            .Where(button => button != no && button != yes && button.Visible)];
        if (added.Length == 0)
        {
            return;
        }
        float left = no.Visible ? no.Position.X + ButtonSize.X : Left;
        float right = yes.Visible ? yes.Position.X : popup.Size.X - Right;
        float room = (right - left - ButtonGap) / added.Length;
        for (int i = 0; i < added.Length; i++)
        {
            Vector2 size = new(Mathf.Min(added[i].Size.X, room - ButtonGap), ButtonSize.Y);
            float middle = left + ButtonGap / 2f + room * (i + 0.5f);
            Place(added[i], Control.LayoutPreset.BottomLeft, new Rect2(new Vector2(middle - size.X / 2f, top), size));
            if (added[i] is NMainMenuTextButton entry)
            {
                MenuPills.Print(entry, size - 2f * PillInset);
            }
        }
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

    // The vanilla images are a little larger than the buttons.
    private static Rect2 PillIn(Control visuals) =>
        new Rect2(-visuals.Position, ButtonSize).GrowIndividual(-PillInset.X, -PillInset.Y, -PillInset.X, -PillInset.Y);

    private static void FitPill(Control button)
    {
        Control visuals = button.GetNode<Control>("Visuals");
        Rect2 pill = PillIn(visuals);
        PaperButton.Resize(visuals.GetNode<TextureRect>("Image"), pill);
        PaperButton.Resize(visuals.GetNode<TextureRect>("Outline"), pill);
        Label label = visuals.GetNode<Label>("Label");
        label.Position = pill.Position + new Vector2(LabelInset, 0f);
        label.Size = pill.Size - new Vector2(2f * LabelInset, 0f);
    }

    private static void PrintLabel(Control button, Color color)
    {
        Control visuals = button.GetNode<Control>("Visuals");
        Label label = visuals.GetNode<Label>("Label");
        label.CustomMinimumSize = Vector2.Zero;
        PaperButton.PrintLabel(label, PillIn(visuals).GrowIndividual(-LabelInset, 0f, -LabelInset, 0f), color);
    }

    // The buttons get ready before the popup.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPopupYesNoButton), nameof(NPopupYesNoButton._Ready))]
    private static void BeforeButton(NPopupYesNoButton __instance)
    {
        Control visuals = __instance.GetNode<Control>("%Visuals");
        PaperButton.Print(visuals.GetNode<TextureRect>("Image"), PillIn(visuals));
    }

    // Vanilla keeps the material of the outline, which has to be there while the button gets ready.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPopupYesNoButton), nameof(NPopupYesNoButton._Ready))]
    private static void AfterButton(Control ____visuals, Control ____outline, Control ____image)
    {
        PaperButton.PrintGlow((TextureRect)____outline, PillIn(____visuals), ____image);
        ____outline.SelfModulate = Colors.Transparent;
    }

    // Vanilla paints the outline gold on hover and black otherwise.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPopupYesNoButton), "OnFocus")]
    private static void AfterFocus(Control ____outline) => ____outline.SelfModulate = Colors.White;
}

/// <summary>Vanilla sets the text before or after the popup is ready. Without this it would be wrong for one frame.</summary>
[HarmonyPatch]
internal static class PopupTextPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetDeclaredMethods(typeof(NVerticalPopup))
            .Where(method => method.Name is nameof(NVerticalPopup._Ready) or nameof(NVerticalPopup.SetText));

    [HarmonyPostfix]
    private static void AfterText(NVerticalPopup __instance) => PopupSheets.Arrange(__instance);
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
