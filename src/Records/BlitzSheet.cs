using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
#if !GAME_111
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
#endif

namespace CsUi;

[HarmonyPatch]
internal static class BlitzSheet
{
#if !GAME_111
    [HarmonyPrefix, HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen._Ready))]
    private static void Print(NBlitzScreen __instance) => LegacySheet.Layout(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen.SelectCharacter))]
    private static void AfterSelect(
        NBlitzScreen __instance, NCharacterSelectButton charSelectButton, MegaRichTextLabel ____relicTitle) =>
        LegacySheet.ShowRelic(__instance, charSelectButton, ____relicTitle.Text);
#endif

    internal static void CharacterInfo(Control panel)
    {
        panel.GetNode<Control>("NinePatchRect").Hide();
        Container column = panel.GetNode<Container>("VBoxContainer");
        ColorRect paper = Paper.MakeBehind(column);
        paper.Position = new Vector2(-52, -25);
        paper.AddChild(LooseLeaf.MakeClip());
        void Fit() => paper.Size = column.Size + new Vector2(84, 50);
        column.Resized += Fit;
        Fit();
        foreach (Label label in column.FindChildren("*", "Label"))
            Paper.PrintTitle(label, Skin.Ink);
        foreach (RichTextLabel text in column.FindChildren("*", "RichTextLabel"))
            Paper.PrintText(text);
        LegacySheet.PrintBelongings(column.GetNode<Control>("HpGoldSpacer/HpGold"));
        // As large as those above it, at the same left side.
        TextureRect floor = column.GetNode<TextureRect>("RunLocation/Icon");
        floor.Position += Vector2.Down * (floor.Size.Y - LegacySheet.AspectSize) / 2f;
        floor.Size = Vector2.One * LegacySheet.AspectSize;
        FloorSign.PutOnTile(floor, LegacySheet.AspectSize);
    }

#if !GAME_111
    [HarmonyPostfix, HarmonyPatch(typeof(NBlitzInfoDisclaimer), nameof(NBlitzInfoDisclaimer._Ready))]
    private static void PrintDisclaimer(NBlitzInfoDisclaimer __instance) => Notice(__instance);
#endif

    internal static void Notice(Control screen)
    {
        TextureRect panel = screen.GetNode<TextureRect>("Image");
        panel.Texture = null;
        LooseLeaf.Cover(panel);
        Paper.PrintTitle(screen.GetNode<Label>("%Header"), Skin.Ink);
        Paper.PrintText(screen.GetNode<RichTextLabel>("%Description"));
    }

#if !GAME_111
    [HarmonyPostfix, HarmonyPatch(typeof(NDreadDisclaimerConfirmButton), nameof(NDreadDisclaimerConfirmButton._Ready))]
    private static void Confirm(NDreadDisclaimerConfirmButton __instance)
    {
        __instance.Set("texture", Skin.BlankSquare);
        ShaderMaterial pill = PaperWidgets.MakePill();
        PaperWidgets.PlacePill(pill, new Rect2(Vector2.Zero, __instance.Size));
        __instance.Material = pill;
        Paper.PrintTitle(__instance.GetNode<Label>("%Label"), Skin.Ink);
    }
#endif
}
