using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The patch notes as a long letter, which moves with its text.</summary>
[HarmonyPatch]
internal static class PatchNotesSheet
{
    private const float Side = 72f;
    private const float Head = 150f;
    private const float Foot = 76f;

    // The distance between the letter and the edges of the screen when it is scrolled to an end.
    private const int Air = 70;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPatchNotesScreen), "CreateNewPatchEntry")]
    private static void AfterEntry(
        MarginContainer ____marginContainer, MegaRichTextLabel ____patchText, MegaLabel ____dateLabel)
    {
        ____marginContainer.AddThemeConstantOverride("margin_top", (int)Head + Air);
        ____marginContainer.AddThemeConstantOverride("margin_bottom", (int)Foot + Air);
        Paper.PrintText(____patchText);
        Paper.PrintTitle(____dateLabel, Skin.Ink);
        ____dateLabel.OffsetTop = -104f;
        ____dateLabel.OffsetBottom = -44f;
        ____dateLabel.CustomMinimumSize = Vector2.Zero;

        ColorRect sheet = Paper.Make();
        sheet.ShowBehindParent = true;
        ____patchText.AddChild(sheet);
        ____patchText.MoveChild(sheet, 0);
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        sheet.OffsetLeft = -Side;
        sheet.OffsetTop = -Head;
        sheet.OffsetRight = Side;
        sheet.OffsetBottom = Foot;
        sheet.AddChild(Paper.MakeClip(new Vector2(40f, -16f)));

        ColorRect line = Paper.MakeLine(default);
        ____patchText.AddChild(line);
        line.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        line.OffsetTop = -36f;
        line.OffsetBottom = -34f;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NGoldArrowButton), nameof(NGoldArrowButton._Ready))]
    private static void PrintArrow(NGoldArrowButton __instance)
    {
        if (__instance.GetParent() is NPatchNotesScreen)
        {
            TextureRect image = __instance.GetNode<TextureRect>("TextureRect");
            image.FlipH = false;
            PaperGlyph.Print(image, __instance.Name == "PrevButton" ? PaperGlyph.Sign.Left : PaperGlyph.Sign.Right);
        }
    }
}
