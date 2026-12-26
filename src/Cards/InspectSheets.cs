using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// A card or relic that is looked at closely, above a star chart in the dark. A relic is a card that is clipped to a
/// large sheet of paper with everything that is known about it. Paging, tips and animations stay vanilla.
/// </summary>
[HarmonyPatch]
internal static class InspectSheets
{
    // What vanilla shows in place of a relic that is still locked.
    private const string LockedPicture = "locked_model.png";
    private const float ChartSize = 1040f;
    private static readonly Color Night = new(0.012f, 0.032f, 0.042f);

    // In the vanilla popup. The arrows and the hover tips are to both sides of the sheet.
    private const float SheetLeft = 84f;
    private const float SheetWidth = 696f;
    private const float SheetMiddle = 400f;
    private const float MinHeight = 344f;
    private const float TextLeft = SheetLeft + 204f;
    private const float TextWidth = SheetWidth - 204f - 34f;
    private const float TextTop = 128f;
    // Relics that are not known have no rarity.
    private const float TextTopWithoutRarity = 92f;
    private const float Bottom = 34f;
    private const float FlavorGap = 40f;

    private const float CardScale = 1.9f;
    private const float CardTilt = -3f;
    private static readonly Vector2 CardMiddle = new(86f, 168f);
    private static readonly Vector2 ClipPlace = new(110f, -14f);
    private const float ClipScale = 1.6f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NInspectCardScreen), nameof(NInspectCardScreen._Ready))]
    private static void BeforeCard(NInspectCardScreen __instance)
    {
        Darken(__instance);
        CardTables.PrintHint(__instance.GetNode<Label>("%ShowUpgradeLabel"));
    }

    private static void Darken(Control screen)
    {
        // The node is a ColorRect, but its script is a button.
        Control backstop = screen.GetNode<Control>("Backstop");
        backstop.Set(ColorRect.PropertyName.Color, Night);
        // Vanilla only fades the alpha of its black color.
        backstop.Modulate = new Color(Colors.White, backstop.Modulate.A);
        VerbWindow.EngraveChart(backstop, ChartSize);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NInspectRelicScreen), nameof(NInspectRelicScreen._Ready))]
    private static void BeforeRelic(NInspectRelicScreen __instance)
    {
        Darken(__instance);
        Control popup = __instance.GetNode<Control>("%Popup");
        popup.GetNode<CanvasItem>("Bg").Visible = false;
        popup.GetNode<CanvasItem>("RelicFrame").Visible = false;
        ColorRect paper = Paper.Make();
        popup.AddChild(paper);
        popup.MoveChild(paper, 0);

        Label name = popup.GetNode<Label>("%RelicName");
        Paper.PrintTitle(name, Skin.Ink);
        name.CustomMinimumSize = Vector2.Zero;
        PlaceLine(name, 50f);
        Label rarity = popup.GetNode<Label>("%Rarity");
        Paper.PrintTitle(rarity, Skin.Ink);
        PlaceLine(rarity, 30f);
        Print(popup.GetNode<RichTextLabel>("%RelicDescription"));
        Print(popup.GetNode<RichTextLabel>("%FlavorText"));

        VBoxContainer text = popup.GetNode<VBoxContainer>("VBoxContainer");
        text.AddThemeConstantOverride("separation", 0);
        Control spacer = text.GetNode<Control>("Spacer");
        spacer.CustomMinimumSize = new Vector2(0f, FlavorGap);
        spacer.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        spacer.GetNode<CanvasItem>("NoiseMask").Visible = false;
        spacer.AddChild(Paper.MakeLine(new Rect2(0f, FlavorGap / 2f, TextWidth, 1.5f)));
    }

    private static void PlaceLine(Label label, float height)
    {
        label.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Size = new Vector2(TextWidth, height);
    }

    private static void Print(RichTextLabel text)
    {
        Paper.PrintText(text);
        text.CustomMinimumSize = new Vector2(TextWidth, 0f);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NInspectRelicScreen), "UpdateRelicDisplay")]
    private static void AfterRelic(
        Control ____popup, MegaLabel ____nameLabel, MegaLabel ____rarityLabel, MegaRichTextLabel ____description,
        MegaRichTextLabel ____flavor, TextureRect ____relicImage)
    {
        // Vanilla tints the rarity for a dark background.
        Color tint = ____rarityLabel.Modulate;
        ____rarityLabel.Modulate = Colors.White;
        ____rarityLabel.AddThemeColorOverride("font_color", tint.S < 0.2f ? new Color("6f6a58") : tint.Darkened(0.5f));

        bool hasFlavor = ____flavor.Text.Length > 0;
        ____flavor.GetParent<Control>().Visible = hasFlavor;
        VBoxContainer text = ____popup.GetNode<VBoxContainer>("VBoxContainer");
        text.GetNode<Control>("Spacer").Visible = hasFlavor;
        float height = HeightOf(____description) + (hasFlavor ? FlavorGap + HeightOf(____flavor) : 0f);
        float textTop = ____rarityLabel.Text.Length > 0 ? TextTop : TextTopWithoutRarity;
        float sheetHeight = Mathf.Max(MinHeight, textTop + height + Bottom);
        float top = SheetMiddle - sheetHeight / 2f;

        ColorRect paper = ____popup.GetNode<ColorRect>(Paper.NodeName);
        paper.Position = new Vector2(SheetLeft, top);
        paper.Size = new Vector2(SheetWidth, sheetHeight);
        ____nameLabel.Position = new Vector2(TextLeft, top + 26f);
        ____rarityLabel.Position = new Vector2(TextLeft, top + 78f);
        text.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        text.Position = new Vector2(TextLeft, top + textTop);
        text.Size = new Vector2(TextWidth, height);
        ClipCard(paper, ____relicImage, ____nameLabel);
    }

    private static float HeightOf(RichTextLabel text)
    {
        // The height of the text depends on its width, which the containers only set later in the frame.
        text.Size = text.CustomMinimumSize;
        text.UpdateMinimumSize();
        return text.GetContentHeight();
    }

    private static void ClipCard(ColorRect paper, TextureRect image, Label name)
    {
        while (paper.GetChildCount() > 0)
        {
            Node old = paper.GetChild(0);
            paper.RemoveChild(old);
            old.QueueFree();
        }
        bool isLocked = image.Texture.ResourcePath.EndsWith(LockedPicture);
        Control card = SmallCard.MakeUpright(
            paper, image.Texture, name.Text, MainColor.Of(image.Texture), isLocked ? Ground.Sealed : Ground.Planks, name.GetThemeFont("font"));
        if (isLocked)
        {
            Padlock.Print(card.GetNode<TextureRect>("CsUiIcon"));
        }
        card.Scale = Vector2.One * CardScale;
        card.RotationDegrees = CardTilt;
        card.Position = CardMiddle - SmallCard.Size / 2f;
        // Vanilla blackens relics that were not found yet.
        card.GetNode<CanvasItem>("CsUiIcon").SelfModulate = image.SelfModulate;
        ColorRect clip = Paper.MakeClip(ClipPlace);
        clip.Scale = Vector2.One * ClipScale;
        clip.RotationDegrees = -CardTilt;
        paper.AddChild(clip);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NGoldArrowButton), nameof(NGoldArrowButton._Ready))]
    private static void BeforeArrow(NGoldArrowButton __instance)
    {
        if (__instance.GetParent() is NInspectCardScreen or NInspectRelicScreen)
        {
            PaperGlyph.Print(
                __instance.GetNode<TextureRect>("TextureRect"),
                __instance.Name == "LeftArrow" ? PaperGlyph.Sign.Left : PaperGlyph.Sign.Right);
        }
    }
}

/// <summary>Relics to choose from are small cards that are held up.</summary>
[HarmonyPatch]
internal static class RelicChoice
{
    private const string CardName = "CsUiRelicCard";
    // Vanilla enlarges the holders and leaves little space between them.
    private const float RestScale = 0.86f;
    private const float HoverScale = 1f;
    private const float TipGap = 12f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NChooseARelicSelection), nameof(NChooseARelicSelection._Ready))]
    private static void AfterReady(NChooseARelicSelection __instance, Control ____relicRow, NCommonBanner ____banner)
    {
        foreach (Node child in ____relicRow.GetChildren())
        {
            if (child is NRelicBasicHolder holder)
            {
                LayCard(holder, ____banner.label.GetThemeFont("font"));
            }
        }
    }

    private static void LayCard(NRelicBasicHolder holder, Font font)
    {
        RelicModel model = holder.Relic.Model;
        // The tips are placed next to the relic, so it only becomes invisible.
        holder.Relic.Modulate = Colors.Transparent;
        Control card = SmallCard.MakeUpright(
            holder, model.BigIcon, model.Title.GetFormattedText(), MainColor.Of(model.BigIcon), Ground.Planks, font);
        card.Name = CardName;
        card.Position = (holder.CustomMinimumSize - SmallCard.Size) / 2f;
        card.Scale = Vector2.One * RestScale;
        holder.Focused += _ => Hold(card, true);
        holder.Unfocused += _ => Hold(card, false);
    }

    private static void Hold(Control card, bool isHeld)
    {
        SmallCard.SetBorder(card, isHeld);
        card.Scale = Vector2.One * (isHeld ? HoverScale : RestScale);
        card.GetParent<CanvasItem>().ZIndex = isHeld ? 1 : 0;
    }

    /// <summary>Moves the tips of a relic below its card.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
    private static void AfterTips(NRelic relic, Control ____textHoverTipContainer, Control ____cardHoverTipContainer)
    {
        if (relic.GetParent() is NRelicBasicHolder holder && holder.GetNodeOrNull<Control>(CardName) is { } card)
        {
            // Measured without the hover scale, which may be set before or after this.
            Vector2 below = holder.GetGlobalTransform() * ((holder.Size + new Vector2(-SmallCard.Size.X, SmallCard.Size.Y)) / 2f);
            Vector2 move = below + new Vector2(0f, TipGap) - ____textHoverTipContainer.GlobalPosition;
            ____textHoverTipContainer.GlobalPosition += move;
            ____cardHoverTipContainer.GlobalPosition += move;
        }
    }
}
