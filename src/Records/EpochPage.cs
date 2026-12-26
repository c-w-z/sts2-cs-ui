using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;

namespace CsUi;

/// <summary>An illustrated page lifted out of the timeline, with the unlock recorded in the margin.</summary>
[HarmonyPatch]
internal static class EpochPage
{
    private const float RewardTile = 40f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NGoldArrowButton), nameof(NGoldArrowButton._Ready))]
    private static void PrintArrow(NGoldArrowButton __instance)
    {
        if (__instance is not NEpochPaginateButton)
        {
            return;
        }
        TextureRect image = __instance.GetNode<TextureRect>("TextureRect");
        image.FlipH = false;
        PaperGlyph.Print(image, __instance.Name == "PrevChapterButton" ? PaperGlyph.Sign.Left : PaperGlyph.Sign.Right);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochInspectScreen), nameof(NEpochInspectScreen._Ready))]
    private static void PrintPage(NEpochInspectScreen __instance)
    {
        ColorRect paper = Paper.Make();
        __instance.AddChild(paper);
        __instance.MoveChild(paper, 0);
        paper.SetAnchorsPreset(Control.LayoutPreset.Center);
        paper.OffsetLeft = -574f;
        paper.OffsetRight = 574f;
        paper.OffsetTop = -456f;
        paper.OffsetBottom = 514f;
        paper.AddChild(Paper.MakeLine(new Rect2(42f, 115f, 1064f, 1.5f)));
        paper.AddChild(new ColorRect
        {
            Position = new Vector2(4f, 811f), Size = new Vector2(1140f, 155f),
            Color = new Color("a28c674d"), MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        Control nav = __instance.GetNode<Control>("%StoryNav");
        nav.OffsetTop = -451f;
        nav.OffsetBottom = -345f;
        Label chapter = __instance.GetNode<Label>("%ChapterLabel");
        Label story = __instance.GetNode<Label>("%StoryLabel");
        chapter.Material = story.Material = null;
        Paper.PrintTitle(chapter, Skin.Ink);
        Paper.PrintTitle(story, new Color("2a5c61"));
        TextureRect mask = __instance.GetNode<TextureRect>("%Mask");
        mask.Texture = Skin.BlankSquare;
        RichTextLabel text = __instance.GetNode<RichTextLabel>("%FancyText");
        Paper.PrintText(text);
        text.OffsetTop = 90f;
        text.OffsetBottom = 346f;
        text.OffsetLeft = -520f;
        text.OffsetRight = 520f;
        Control close = __instance.GetNode<Control>("%CloseButton");
        close.OffsetTop = -114f;
        close.OffsetBottom = -56f;
        PaperButton.Print(close.GetNode<TextureRect>("Image"), new Rect2(0f, 0f, 260f, 58f));
        PaperButton.PrintLabel(close.GetNode<Label>("%CloseLabel"), new Rect2(22f, 0f, 216f, 58f));
        Control info = __instance.GetNode<Control>("%UnlockInfo");
        info.SetAnchorsPreset(Control.LayoutPreset.Center);
        info.OffsetLeft = -524f;
        info.OffsetRight = 524f;
        info.OffsetTop = 359f;
        info.OffsetBottom = 427f;
        TextureRect icon = info.GetNode<TextureRect>("%Icon");
        icon.CustomMinimumSize = Vector2.One * RewardTile;
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        LicensedArt.SecretHistories.Cover(icon, RewardTile);
        MegaRichTextLabel reward = info.GetNode<MegaRichTextLabel>("%Text");
        Paper.PrintText(reward);
        reward.FitContent = false;
        reward.AutoSizeEnabled = true;
        reward.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        reward.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        reward.VerticalAlignment = VerticalAlignment.Center;
    }
}
