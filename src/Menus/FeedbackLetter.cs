using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.FeedbackScreen;

namespace CsUi;

[HarmonyPatch(typeof(NSendFeedbackScreen), nameof(NSendFeedbackScreen._Ready))]
internal static class FeedbackLetter
{
    private static void Postfix(NSendFeedbackScreen __instance)
    {
        Panel main = __instance.GetNode<Panel>("%MainPanel");
        StyleBoxEmpty blank = new();
        main.AddThemeStyleboxOverride("panel", blank);
        LooseLeaf.Cover(main, 20);
        Paper.PrintTitle(__instance.GetNode<Label>("%CategoryLabel"), Skin.Ink);
        Label caption = __instance.GetNode<Label>("%EmojiLabel");
        caption.Position -= new Vector2(0, 14);
        Paper.PrintTitle(caption, Skin.Ink);
        Control dropdown = __instance.GetNode<Control>("%CategoryDropdown");
        Panel list = dropdown.GetNode<Panel>("DropdownContainer/Highlight");
        list.Modulate = Colors.White;
        list.AddThemeStyleboxOverride("panel", blank);
        ColorRect menu = Paper.Make();
        list.AddChild(menu);
        menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        TextureRect arrow = dropdown.GetNode<TextureRect>("Arrow");
        PaperWidgets.Blank(arrow);
        arrow.Material = PaperWidgets.MakeArrow(false);
        TextEdit input = main.GetNode<TextEdit>("DescriptionInput/TextEdit");
        StyleBoxFlat well = (StyleBoxFlat)PaperWidgets.Slot.Duplicate();
        well.SetContentMarginAll(12);
        input.AddThemeStyleboxOverride("normal", well);
        input.AddThemeStyleboxOverride("focus", blank);
        input.AddThemeColorOverride("font_color", Aspects.NumberColor);
        input.AddThemeColorOverride("caret_color", Colors.White);
        foreach (Control choice in __instance.GetNode("%EmojiButtonContainer").GetChildren())
        {
            TextureRect image = choice.GetNode<TextureRect>("Image");
            Color color = choice.Name.ToString() switch
            {
                "HappyCultist" => new("23dbad"),
                "Heart" => new("f2606a"),
                "SlimeSad" => new("62a5fc"),
                "Exclaim" => new("e2cb1c"),
                _ => new("cf89fe"),
            };
            ColorRect tile = Aspects.MakeTile(68);
            choice.AddChild(tile);
            choice.MoveChild(tile, 0);
            tile.Position = new Vector2(6, 6);
            image.Material = SmallCard.IconPrint(color);
            image.Modulate = Colors.White;
            Aspects.Print(tile, image, color, Aspects.Pattern.Rays);
        }
        Pill(__instance.GetNode<Control>("%SendButton"), blank);
        Pill(__instance.GetNode<Control>("%ReturnToGameButton"), blank);
        Panel result = __instance.GetNode<Panel>("%SendPanel");
        result.AddThemeStyleboxOverride("panel", blank);
        LooseLeaf.Cover(result);
        Result(__instance.GetNode<Label>("%SuccessLabel"), Skin.Ink);
        Result(__instance.GetNode<Label>("%FailedLabel"), Paper.Warning);
        Paper.PrintText(__instance.GetNode<RichTextLabel>("%SendingLabel"));
    }

    private static void Result(Label label, Color color)
    {
        label.Modulate = Colors.White;
        Paper.PrintTitle(label, color);
    }

    private static void Pill(Control button, StyleBoxEmpty blank)
    {
        button.AddThemeStyleboxOverride("panel", blank);
        TextureRect face = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(face);
        button.MoveChild(face, 0);
        face.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        PaperButton.Print(face, new Rect2(Vector2.Zero, button.Size));
        Paper.PrintTitle(button.GetNode<Label>("Label"), Skin.Ink);
    }
}
