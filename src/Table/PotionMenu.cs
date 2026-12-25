using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace CsUi;

/// <summary>The menu to use or discard a potion, as a sheet of paper with two lines to choose from.</summary>
[HarmonyPatch]
internal static class PotionMenu
{
    // Where the buttons are in the vanilla menu, below its arrow.
    private static readonly Rect2 Sheet = new(8f, 46f, 243f, 190f);
    private static readonly Rect2 Divider = new(26f, 139f, 207f, 1.5f);
    private static readonly Color Hover = new("2a7c82");
    private const float DisabledText = 0.35f;

    /// <summary>The height of the arrow that the paper does not have.</summary>
    public const float ArrowHeight = 44f;

    /// <summary>The lower end of the paper, from the top of the menu.</summary>
    public static float End => Sheet.End.Y;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionPopup), nameof(NPotionPopup._Ready))]
    [HarmonyPriority(Priority.High)]
    private static void AfterReady(NPotionPopup __instance)
    {
        TextureRect container = __instance.GetNode<TextureRect>("%Container");
        container.SelfModulate = Colors.Transparent;
        ColorRect paper = Paper.Make();
        paper.Position = Sheet.Position;
        paper.Size = Sheet.Size;
        container.AddChild(paper);
        container.MoveChild(paper, 0);
        ColorRect divider = Paper.MakeLine(Divider);
        container.AddChild(divider);
        container.MoveChild(divider, 1);
        Print(__instance.GetNode<Control>("%UseButton"), Skin.Ink);
        Print(__instance.GetNode<Control>("%DiscardButton"), Paper.Warning);
        __instance.GlobalPosition -= new Vector2(0f, ArrowHeight);
    }

    private static void Print(Control button, Color color)
    {
        Paper.PrintTitle(button.GetNode<Label>("Label"), color);
        TextureRect background = button.GetNode<TextureRect>("Background");
        background.Texture = Skin.BlankSquare;
        background.SelfModulate = Hover;
        background.Position = new Vector2(1f, 1f);
        background.Size = button.Size - new Vector2(4f, 2f);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionPopupButton), "OnDisable")]
    private static void AfterDisable(TextureRect ____background, Label ____label)
    {
        ____background.Modulate = Colors.Transparent;
        ____label.Modulate = new Color(1f, 1f, 1f, DisabledText);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionPopupButton), "OnEnable")]
    private static void AfterEnable(Label ____label) => ____label.Modulate = Colors.White;
}
