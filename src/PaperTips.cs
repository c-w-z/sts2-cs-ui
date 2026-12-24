using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace CsUi;

/// <summary>
/// Hover tips as sheets of paper: a black title over dark teal text, and the icon as an aspect that is clipped to the
/// left edge. What they say and where they open stays vanilla.
/// </summary>
[HarmonyPatch]
internal static class PaperTips
{
    // The width of a vanilla tip without its shadow.
    private const float Width = 352f;
    private const int Left = 24;
    private const int LeftOfIconText = 58;
    private const int Top = 13;
    private const int Right = 22;
    private const int Bottom = 16;

    private const int TitleSize = 24;
    private const float TileSize = 54f;
    private const float TileTilt = -4f;
    private const float IconShare = 0.74f;

    // The tile reaches over the left edge of the paper.
    private static readonly Vector2 TilePosition = new(-14f, 12f);
    private static readonly Vector2 ClipSize = new(22f, 46f);
    private static readonly Vector2 ClipPosition = new(18f, -11f);
    private const float MinHeightWithIcon = TileSize + 26f;

    private const int Spacing = 8;
    // Room for the icons of the next column.
    private const int ColumnSpacing = 18;
    private const float ScreenMargin = 50f;

    private static readonly Color DebuffTitle = new("9a2620");

    private const string IntentTitle = "Title=intents.";

    private static int _sheets;

    // The tips are counted again after vanilla is done with them.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHoverTipSet), "Init")]
    private static void BeforeInit(ref IEnumerable<IHoverTip> hoverTips) =>
        hoverTips = IHoverTip.RemoveDupes(hoverTips).ToList();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHoverTipSet), "Init")]
    private static void AfterInit(
        NHoverTipSet __instance, IEnumerable<IHoverTip> hoverTips, VFlowContainer ____textHoverTipContainer)
    {
        VFlowContainer container = ____textHoverTipContainer;
        float height = 0f;
        float limit = __instance.GetViewportRect().Size.Y - ScreenMargin;
        container.Alignment = FlowContainer.AlignmentMode.Begin;
        container.AddThemeConstantOverride("v_separation", Spacing);
        container.AddThemeConstantOverride("h_separation", ColumnSpacing);
        int index = 0;
        foreach (HoverTip tip in hoverTips.OfType<HoverTip>())
        {
            MarginContainer sheet = container.GetChild<MarginContainer>(index++);
            Restyle(sheet, tip);
            if (height + sheet.Size.Y + Spacing < limit)
            {
                height += sheet.Size.Y + Spacing;
            }
            else
            {
                container.Alignment = FlowContainer.AlignmentMode.Center;
            }
        }
        if (index > 0)
        {
            container.Size = new Vector2(NHoverTipSet.hoverTipWidth, height);
        }
    }

    private static void Restyle(MarginContainer sheet, HoverTip tip)
    {
        int left = tip.Icon == null ? Left : LeftOfIconText;
        ColorRect paper = LayPaper(sheet, left);

        Label title = sheet.GetNode<Label>("%Title");
        PrintTitle(title, tip.IsDebuff ? DebuffTitle : Skin.Ink);
        title.AddThemeFontSizeOverride("font_size", TitleSize);

        RichTextLabel description = sheet.GetNode<RichTextLabel>("%Description");
        PrintText(description, Skin.TipText);
        description.CustomMinimumSize = new Vector2(Width - left - Right, 0f);
        // The height of the text depends on its width, which the containers only set later in the frame.
        description.Size = description.CustomMinimumSize;
        description.UpdateMinimumSize();

        if (tip.Icon != null)
        {
            sheet.GetNode<TextureRect>("%Icon").Visible = false;
            sheet.CustomMinimumSize = new Vector2(0f, MinHeightWithIcon);
            ClipIcon(paper, tip);
        }
        sheet.ResetSize();
    }

    /// <summary>Puts paper in place of the vanilla background.</summary>
    private static ColorRect LayPaper(MarginContainer sheet, int left)
    {
        sheet.GetNode<CanvasItem>("Shadow").Visible = false;
        sheet.GetNode<CanvasItem>("%Bg").Visible = false;
        // Vanilla lets the shadow stick out of the tip.
        sheet.AddThemeConstantOverride("margin_right", 0);
        sheet.AddThemeConstantOverride("margin_bottom", 0);
        ColorRect paper = new()
        {
            Name = "CsUiPaper",
            Material = MakePaper(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        sheet.AddChild(paper);
        sheet.MoveChild(paper, 0);

        MarginContainer text = sheet.GetNode<MarginContainer>("TextContainer");
        text.AddThemeConstantOverride("margin_left", left);
        text.AddThemeConstantOverride("margin_top", Top);
        text.AddThemeConstantOverride("margin_right", Right);
        text.AddThemeConstantOverride("margin_bottom", Bottom);
        return paper;
    }

    private static ShaderMaterial MakePaper()
    {
        _sheets = (_sheets + 1) % 64;
        ShaderMaterial paper = new() { Shader = Skin.TipPaper };
        paper.SetShaderParameter("seed", _sheets);
        return paper;
    }

    private static void PrintTitle(Label title, Color color)
    {
        title.ApplyLocaleFontSubstitution(FontType.Bold, "font");
        title.AddThemeColorOverride("font_color", color);
        title.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    private static void PrintText(RichTextLabel text, Material ink)
    {
        text.Material = ink;
        text.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    private static void ClipIcon(ColorRect paper, HoverTip tip)
    {
        (Color? color, Aspects.Pattern pattern) = LooksOf(tip);
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.Position = TilePosition;
        tile.PivotOffset = tile.Size / 2f;
        tile.RotationDegrees = TileTilt;
        TextureRect icon = new()
        {
            Texture = tip.Icon,
            Material = new ShaderMaterial { Shader = Skin.IconPrint },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile.Size * IconShare,
            Position = tile.Size * (1f - IconShare) / 2f,
        };
        tile.AddChild(icon);
        Aspects.Print(tile, icon, color ?? MainColor.Neutral, pattern);
        if (color == null)
        {
            // Printed in a color that does not belong to it, an icon is hard to recognize.
            icon.Material = null;
        }
        paper.AddChild(tile);
        paper.AddChild(new ColorRect
        {
            Material = Skin.PaperClip,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = ClipPosition,
            Size = ClipSize,
            RotationDegrees = -TileTilt,
        });
    }

    /// <summary>
    /// The same looks that the aspect has next to its creature. The color is null when there is no quick way to find it.
    /// </summary>
    private static (Color? Color, Aspects.Pattern Pattern) LooksOf(HoverTip tip)
    {
        int intent = tip.Id.IndexOf(IntentTitle, System.StringComparison.Ordinal);
        if (intent >= 0)
        {
            string key = tip.Id[(intent + IntentTitle.Length)..];
            return IntentAspects.LooksOf(key[..key.IndexOf('.')].ToLowerInvariant());
        }
        Aspects.Pattern pattern = tip.IsDebuff ? Aspects.Pattern.Rays : Aspects.Pattern.Circle;
        // Power icons are part of one large atlas, but their large version is not.
        if (tip.Icon is AtlasTexture)
        {
            PowerModel? power = tip.Id.StartsWith("LocString")
                ? null
                : ModelDb.GetByIdOrNull<PowerModel>(ModelId.Deserialize(tip.Id));
            return (power == null ? null : MainColor.Of(power.BigIcon), pattern);
        }
        return (MainColor.Of(tip.Icon!), pattern);
    }

    /// <summary>The summary of a visited place on the map.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapPointHistoryHoverTip), nameof(NMapPointHistoryHoverTip._Ready))]
    private static void AfterHistoryReady(NMapPointHistoryHoverTip __instance)
    {
        LayPaper(__instance, Left);
        foreach (Node node in __instance.FindChildren("*", owned: false))
        {
            if (node is Label title)
            {
                PrintTitle(title, Skin.Ink);
            }
            else if (node is RichTextLabel text)
            {
                PrintText(text, Skin.HistoryText);
            }
        }
    }
}
