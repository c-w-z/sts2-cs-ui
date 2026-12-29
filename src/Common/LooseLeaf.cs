using Godot;

namespace CsUi;

/// <summary>A sheet of paper with a clip, for popups of the game that have a panel or a picture as their ground.</summary>
internal static class LooseLeaf
{
    public static ColorRect Cover(Control parent, int margin = 0)
    {
        ColorRect paper = Paper.Make();
        parent.AddChild(paper);
        parent.MoveChild(paper, 0);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: -margin);
        paper.AddChild(MakeClip());
        return paper;
    }

    public static ColorRect MakeClip() => Paper.MakeClip(new Vector2(34, -10));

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
