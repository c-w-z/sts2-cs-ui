using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

namespace CsUi;

[HarmonyPatch]
internal static class BlitzSheet
{
    [HarmonyPrefix, HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen._Ready))]
    private static void Print(NBlitzScreen __instance)
    {
        CharacterInfo(__instance.GetNode<Control>("InfoPanel"));
        CharacterRow.Fit(__instance.GetNode<HBoxContainer>("CharSelectButtons/ButtonContainer"), 1800);
        Control waiting = __instance.GetNode<Control>("ReadyAndWaitingPanel");
        WaitingNotice.Print(waiting, __instance.GetNode<Control>("%WaitingForPlayers"));
        waiting.Position -= new Vector2(0, 168);
    }

    internal static void CharacterInfo(Control panel)
    {
        panel.GetNode<Control>("NinePatchRect").Hide();
        Control column = panel.GetNode<Control>("VBoxContainer");
        ColorRect paper = LooseLeaf.Cover(panel);
        void Fit()
        {
            paper.Size = column.Size + new Vector2(84, 50);
            paper.Position = column.Position - new Vector2(52, 25);
        }
        column.Resized += Fit;
        Fit();
        foreach (Label label in column.FindChildren("*", "Label"))
            Paper.PrintTitle(label, Skin.Ink);
        foreach (RichTextLabel text in column.FindChildren("*", "RichTextLabel"))
            Paper.PrintText(text);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NBlitzInfoDisclaimer), nameof(NBlitzInfoDisclaimer._Ready))]
    private static void PrintDisclaimer(NBlitzInfoDisclaimer __instance) => Notice(__instance);

    internal static void Notice(Control screen)
    {
        TextureRect panel = screen.GetNode<TextureRect>("Image");
        panel.Texture = null;
        LooseLeaf.Cover(panel);
        Paper.PrintTitle(screen.GetNode<Label>("%Header"), Skin.Ink);
        Paper.PrintText(screen.GetNode<RichTextLabel>("%Description"));
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NDreadDisclaimerConfirmButton), nameof(NDreadDisclaimerConfirmButton._Ready))]
    private static void Confirm(NDreadDisclaimerConfirmButton __instance)
    {
        __instance.Set("texture", Skin.BlankSquare);
        ShaderMaterial pill = PaperWidgets.MakePill();
        PaperWidgets.PlacePill(pill, new Rect2(Vector2.Zero, __instance.Size));
        __instance.Material = pill;
        Paper.PrintTitle(__instance.GetNode<Label>("%Label"), Skin.Ink);
    }
}
