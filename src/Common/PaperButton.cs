using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Buttons as pills of ivory paper. The nodes and tweens of the vanilla buttons stay, only what they draw changes: the
/// image becomes the pill, and the outline becomes a pale glow around it.
/// </summary>
internal static class PaperButton
{
    private static readonly StringName Pill = "pill";

    /// <summary>
    /// Turns the image of a button into a pill at a place in that image, in pixels. Call it before the vanilla _Ready of
    /// the button, which may keep the material to animate its "v" and "s".
    /// </summary>
    public static void Print(TextureRect image, Rect2 pill)
    {
        image.Texture = Skin.BlankSquare;
        image.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        image.StretchMode = TextureRect.StretchModeEnum.Scale;
        image.Material = MakeMaterial(pill, isGlow: false);
        PointerOrder.Add(image);
    }

    /// <summary>Changes the place of a pill or a glow.</summary>
    public static void Resize(TextureRect image, Rect2 pill) =>
        ((ShaderMaterial)image.Material).SetShaderParameter(Pill, ToVector(pill));

    /// <summary>
    /// Turns the outline of a button into a glow around its pill. Vanilla keeps fading it in and out. The place is
    /// measured in the outline, which often is not where the image is.
    /// </summary>
    public static void PrintGlow(TextureRect outline, Rect2 pill)
    {
        outline.Texture = Skin.BlankSquare;
        outline.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        outline.StretchMode = TextureRect.StretchModeEnum.Scale;
        outline.Material = MakeMaterial(pill, isGlow: true);
    }

    /// <summary>Prints the text of a button in ink, in the middle of a rectangle in its parent.</summary>
    public static void PrintLabel(Label label, Rect2 rect, Color? color = null)
    {
        Paper.PrintTitle(label, color ?? Skin.Ink);
        label.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        label.Position = rect.Position;
        label.Size = rect.Size;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
    }

    private static Vector4 ToVector(Rect2 pill) => new(pill.Position.X, pill.Position.Y, pill.Size.X, pill.Size.Y);

    private static ShaderMaterial MakeMaterial(Rect2 pill, bool isGlow)
    {
        ShaderMaterial material = new() { Shader = Skin.PaperButton };
        material.SetShaderParameter(Pill, ToVector(pill));
        material.SetShaderParameter("glow", isGlow ? 1f : 0f);
        return material;
    }
}

/// <summary>The buttons that many screens share: proceed, back, confirm and skip.</summary>
[HarmonyPatch]
internal static class CommonButtonPatches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NProceedButton), nameof(NProceedButton._Ready))]
    private static void BeforeProceed(NProceedButton __instance)
    {
        Rect2 pill = new(26f, 46f, 252f, 64f);
        TextureRect image = __instance.GetNode<TextureRect>("%Image");
        image.GetNode<CanvasItem>("Shadow").Visible = false;
        PaperButton.Print(image, pill);
        PaperButton.PrintGlow(__instance.GetNode<TextureRect>("%Outline"), pill);
        PaperButton.PrintLabel(__instance.GetNode<Label>("%Label"), pill.GrowIndividual(-18f, 0f, -18f, 0f));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBackButton), nameof(NBackButton._Ready))]
    private static void BeforeBack(NBackButton __instance) =>
        PrintIconButton(__instance, new Rect2(70f, 32f, 118f, 72f), new Vector2(3f, 3f));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NConfirmButton), nameof(NConfirmButton._Ready))]
    private static void BeforeConfirm(NConfirmButton __instance) =>
        PrintIconButton(__instance, new Rect2(68f, 32f, 118f, 72f), new Vector2(3f, 3f));

    /// <summary>Buttons at the edges of the screen, with an arrow or a tick.</summary>
    private static void PrintIconButton(Control button, Rect2 pill, Vector2 imageInOutline)
    {
        button.GetNode<CanvasItem>("Shadow").Visible = false;
        TextureRect image = button.GetNode<TextureRect>("Image");
        PaperButton.Print(image, pill);
        PaperButton.PrintGlow(button.GetNode<TextureRect>("Outline"), new Rect2(pill.Position + imageInOutline, pill.Size));
        image.GetNode<CanvasItem>("Icon").Modulate = Skin.Ink;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NChoiceSelectionSkipButton), nameof(NChoiceSelectionSkipButton._Ready))]
    private static void BeforeSkip(NChoiceSelectionSkipButton __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Image");
        Rect2 pill = new(Vector2.Zero, __instance.CustomMinimumSize);
        pill = pill.Grow(-6f);
        PaperButton.Print(image, pill);
        MegaLabel label = __instance.GetNode<MegaLabel>("Label");
        PaperButton.PrintLabel(label, pill);
        label.MaxFontSize = 30;
    }
}
