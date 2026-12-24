using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Ftue;

namespace CsUi;

internal static class LooseLeaf
{
    public static ColorRect Cover(Control parent, int margin = 0)
    {
        ColorRect paper = Paper.Make();
        parent.AddChild(paper);
        parent.MoveChild(paper, 0);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: -margin);
        paper.AddChild(Paper.MakeClip(new Vector2(34, -10)));
        return paper;
    }

    public static void Print(TextureRect popup)
    {
        popup.Texture = null;
        popup.Material = null;
        Cover(popup);
        Paper.PrintTitle(popup.GetNode<Label>("Header"), Skin.Ink);
        foreach (Node text in popup.FindChildren("*", "RichTextLabel"))
            Paper.PrintText((RichTextLabel)text);
    }
}

[HarmonyPatch]
internal static class TutorialSheets
{
    [HarmonyPrefix, HarmonyPatch(typeof(NFtueConfirmButton), nameof(NFtueConfirmButton._Ready))]
    private static void Confirm(NFtueConfirmButton __instance)
    {
        Vector2 size = __instance.Size;
        Rect2 pill = new(6, (size.Y - 60) / 2, size.X - 12, 60);
        __instance.Set("texture", Skin.BlankSquare);
        ShaderMaterial face = PaperWidgets.MakePill();
        PaperWidgets.PlacePill(face, pill);
        __instance.Material = face;
        PaperButton.PrintGlow(__instance.GetNode<TextureRect>("Outline"), pill);
        Paper.PrintTitle(__instance.GetNode<Label>("%Label"), Skin.Ink);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NFtue), nameof(NFtue._EnterTree))]
    private static void BindSheet(NFtue __instance)
    {
        if (__instance is NAcceptTutorialsFtue) return; // Already a shared vertical popup.
        __instance.Ready += () =>
        {
            if (__instance is NCombatRulesFtue rules)
            {
                ColorRect sheet = LooseLeaf.Cover(rules);
                sheet.SetAnchorsPreset(Control.LayoutPreset.Center);
                sheet.Size = new Vector2(1440, 740);
                sheet.Position = (rules.Size - sheet.Size) / 2;
                sheet.AddChild(Paper.MakeLine(new Rect2(50, 610, 1340, 1)));
                Label title = rules.GetNode<Label>("Header");
                Label page = rules.GetNode<Label>("PageCount");
                title.Position -= new Vector2(0, 14);
                page.Position -= new Vector2(0, 10);
                Paper.PrintTitle(title, Skin.Ink);
                Paper.PrintTitle(page, Skin.Ink);
                Paper.PrintText(rules.GetNode<RichTextLabel>("%Description"));
                PaperGlyph.Print(rules.GetNode<TextureRect>("LeftArrow/TextureRect"), PaperGlyph.Sign.Left);
                PaperGlyph.Print(rules.GetNode<TextureRect>("RightArrow/TextureRect"), PaperGlyph.Sign.Right);
                return;
            }
            if (__instance.FindChild("FtuePopup") is TextureRect popup)
                LooseLeaf.Print(popup);
            else if (__instance is NAscensionSingleplayerFtue or NAscensionMultiplayerFtue)
                LooseLeaf.Print(__instance.GetNode<TextureRect>("VerticalPopup"));
        };
    }
}
