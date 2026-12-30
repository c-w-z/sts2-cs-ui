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
    public enum State
    {
        Resting,
        /// <summary>Under the pointer, for a button that stays lit while its page is open.</summary>
        HalfLit,
        Lit,
        Pressed,
        Spent,
    }

    private static readonly StringName Pill = "pill";
    private static readonly StringName Value = "v";
    private static readonly StringName Saturation = "s";
    private static readonly StringName Chosen = "chosen";

    /// <summary>
    /// Turns the image of a button into a pill at a place in that image, in pixels. Call it before the vanilla _Ready of
    /// the button, which may keep the material to animate its "v" and "s". For a button that vanilla does not animate, see
    /// <see cref="Show(ShaderMaterial, State)"/>.
    /// </summary>
    public static void Print(TextureRect image, Rect2 pill)
    {
        image.Texture = Skin.BlankSquare;
        image.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        image.StretchMode = TextureRect.StretchModeEnum.Scale;
        image.Material = MakePill(pill);
        PointerOrder.Add(image);
    }

    /// <summary>A pill for a node that is not an image. Keep its place up to date with <see cref="Place"/>.</summary>
    public static ShaderMaterial MakePill(Rect2 pill = default) => MakeMaterial(pill, isGlow: false);

    /// <summary>Changes the place of a pill or a glow.</summary>
    public static void Place(ShaderMaterial material, Rect2 pill) =>
        material.SetShaderParameter(Pill, new Vector4(pill.Position.X, pill.Position.Y, pill.Size.X, pill.Size.Y));

    /// <summary>Changes the place of a pill or a glow.</summary>
    public static void Resize(TextureRect image, Rect2 pill) => Place((ShaderMaterial)image.Material, pill);

    /// <summary>Shows the state of a button that vanilla does not animate.</summary>
    public static void Show(ShaderMaterial pill, State state)
    {
        pill.SetShaderParameter(Value, state switch
        {
            State.HalfLit => 1.12f,
            State.Lit => 1.4f,
            State.Pressed => 0.7f,
            State.Spent => 0.5f,
            _ => 1f,
        });
        pill.SetShaderParameter(Saturation, state == State.Spent ? 0f : 1f);
    }

    /// <inheritdoc cref="Show(ShaderMaterial, State)"/>
    public static void Show(CanvasItem pill, State state) => Show((ShaderMaterial)pill.Material, state);

    /// <summary>Keeps a pill lit while vanilla goes on animating it, for the tab that is open.</summary>
    public static void Choose(CanvasItem pill, bool isChosen) =>
        ((ShaderMaterial)pill.Material).SetShaderParameter(Chosen, isChosen ? 1f : 0f);

    /// <summary>
    /// Turns the outline of a button into a glow around its pill. Vanilla keeps fading it in and out. The place is
    /// measured in the outline, which often is not where the image is. The outline is a child or a sibling of the node with
    /// the pill, and gets in front of it: vanilla has it behind, where the shadow of the pill would darken it.
    /// </summary>
    public static void PrintGlow(TextureRect outline, Rect2 pill, CanvasItem around)
    {
        Node parent = outline.GetParent();
        bool isChild = parent == around;
        outline.ShowBehindParent = !isChild && around.ShowBehindParent;
        if (!isChild && outline.GetIndex() < around.GetIndex())
        {
            parent.MoveChild(outline, around.GetIndex());
        }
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

    private static ShaderMaterial MakeMaterial(Rect2 pill, bool isGlow)
    {
        ShaderMaterial material = new() { Shader = Skin.PaperButton };
        Place(material, pill);
        material.SetShaderParameter("glow", isGlow ? 1f : 0f);
        // Vanilla reads these before it tweens them, and a parameter that was never set reads as null.
        material.SetShaderParameter(Value, 1f);
        material.SetShaderParameter(Saturation, 1f);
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
        PaperButton.PrintGlow(__instance.GetNode<TextureRect>("%Outline"), pill, image);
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
        PaperButton.PrintGlow(button.GetNode<TextureRect>("Outline"), new Rect2(pill.Position + imageInOutline, pill.Size), image);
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
