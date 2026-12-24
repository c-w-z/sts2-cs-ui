using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The choices of an event are strips of paper. What they give or cost lies on their right end as aspects. The nodes
/// that vanilla animates stay, and each of them carries a drawing instead of its texture.
/// </summary>
[HarmonyPatch(typeof(NEventOptionButton))]
internal static class EventOptions
{
    public const float Width = 924f;
    private const float Height = 92f;

    private const float TextLeft = 30f;
    private const float TextLeftOfRelic = 62f;
    private const float RelicTilt = -4f;
    private const float TextTop = 9f;
    private const float TextRight = 26f;
    private const float TextHeight = Height - TextTop * 2f;
    private const int SmallTextSize = 21;
    private const int SmallestTextSize = 12;
    private const float LockWidth = 58f;

    private const int MaxTiles = 3;
    private const float TileSize = 62f;
    private const float TileGap = 9f;
    private const float TilesRight = 18f;
    private const float IconShare = 0.78f;

    private const string VanillaTitle = "[gold][b]";
    private const string VanillaTitleEnd = "[/b][/gold]";
    // Becomes ink through the material of the text.
    private const string InkTitle = "[color=#505050][b]";
    private const string InkTitleEnd = "[/b][/color]";

    public static readonly Shader Slip = Skin.LoadShader("event_slip");
    public static readonly ShaderMaterial Light = MakeLight(new Color("b8f5fa"));
    private static readonly ShaderMaterial DeathLight = MakeLight(new Color("ff3b30"));

    /// <summary>Like <see cref="Skin.TipText"/>, but gray words become black.</summary>
    public static readonly ShaderMaterial Text = MakeText();

    private static int _slips;

    private readonly record struct Aspect(Texture2D Icon, Color Color, CardType? Card);

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEventOptionButton._Ready))]
    private static void BeforeReady(NEventOptionButton __instance)
    {
        NEventOptionButton button = __instance;
        _slips = (_slips + 1) % 64;
        ShaderMaterial slip = new() { Shader = Slip };
        slip.SetShaderParameter("seed", _slips);
        Draw(button.GetNode<NinePatchRect>("Image"), slip);
        Draw(button.GetNode<NinePatchRect>("Outline"), Light);
        Draw(button.GetNode<NinePatchRect>("RedFlash"), DeathLight);
        Draw(button.GetNode<NinePatchRect>("BlueFlash"), Light);
        button.GetNodeOrNull<CanvasItem>("Shadow")?.Hide();

        button.CustomMinimumSize = new Vector2(Width, Height);
        button.Size = button.CustomMinimumSize;
        button.PivotOffset = button.Size / 2f;

        bool isAncient = button.HasNode("HBoxContainer/Text");
        float left = TextLeft;
        if (isAncient && button.Option.Relic is { } relic)
        {
            // The choices of an Ancient are relics, so they look like the tips of relics.
            left = TextLeftOfRelic;
            ClipRelic(button, relic);
        }

        List<Aspect> aspects = AspectsOf(button.Option, isAncient);
        float right = 0f;
        // From the right end, but the first aspect is the main one and comes first in the row.
        for (int i = 0; i < aspects.Count; i++)
        {
            ColorRect tile = MakeTile(aspects[aspects.Count - 1 - i]);
            right = TilesRight + (i + 1) * (TileSize + TileGap);
            PlaceTile(tile, Width - right + TileGap);
            button.AddChild(tile);
            tile.Modulate = button.Option.IsLocked ? new Color(1f, 1f, 1f, 0.45f) : Colors.White;
        }
        // Votes stay in front of the tiles.
        button.GetNode<Control>("PlayerVoteContainer").MoveToFront();
        if (button.Option.IsLocked)
        {
            slip.SetShaderParameter("lock_inset", right + LockWidth / 2f + 8f);
            // Vanilla mirrors the nodes of the button, but not what a shader draws.
            slip.SetShaderParameter("lock_side", LocManager.Instance.IsRtl ? -1f : 1f);
            right += LockWidth;
        }

        Vector2 size = new(Width - left - TextRight - right, TextHeight);
        Control text = button.GetNode<Control>(isAncient ? "HBoxContainer/Text" : "Text");
        ((MegaRichTextLabel)text).MinFontSize = SmallTextSize;
        if (isAncient)
        {
            text.CustomMinimumSize = size;
            text = text.GetParent<Control>();
            text.GetNode<CanvasItem>("Spacer").Visible = false;
        }
        text.Position = new Vector2(left, TextTop);
        text.Size = size;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NEventOptionButton._Ready))]
    private static void AfterReady(NEventOptionButton __instance, NinePatchRect ____image, MegaRichTextLabel ____label)
    {
        // Vanilla colors the image like the painting of the event.
        ____image.Modulate = Colors.White;
        if (__instance.GetNodeOrNull<CanvasItem>("HBoxContainer/RelicIcon") is { } vanillaRelic)
        {
            vanillaRelic.Visible = false;
        }
        Paper.PrintText(____label, Text);
        // Vanilla fades the text of locked choices. Here the paper is dull instead, and the reason stays readable.
        ____label.Modulate = Colors.White;
        string text = ____label.Text;
        if (text.StartsWith(VanillaTitle, System.StringComparison.Ordinal))
        {
            int end = text.IndexOf(VanillaTitleEnd, System.StringComparison.Ordinal);
            ____label.Text = InkTitle + text[VanillaTitle.Length..end] + InkTitleEnd + text[(end + VanillaTitleEnd.Length)..];
        }
        float missing = ____label.GetContentHeight() - TextHeight;
        if (missing > 0f)
        {
            SetTextHeight(__instance, TextHeight + missing);
        }
    }

    /// <summary>Makes a strip as high as usual, with smaller text, for pages without room for higher strips.</summary>
    public static void Tighten(NEventOptionButton button)
    {
        MegaRichTextLabel label = button.GetNode<MegaRichTextLabel>("%Text");
        SetTextHeight(button, TextHeight);
        label.MinFontSize = SmallestTextSize;
        label.SetTextAutoSize(label.Text);
    }

    private static void SetTextHeight(NEventOptionButton button, float height)
    {
        Control text = button.GetNode<Control>("%Text");
        text.CustomMinimumSize = text.CustomMinimumSize with { Y = height };
        text.Size = text.Size with { Y = height };
        if (text.GetParent() is HBoxContainer row)
        {
            row.Size = row.Size with { Y = height };
        }
        button.CustomMinimumSize = new Vector2(Width, height + TextTop * 2f);
        button.Size = button.CustomMinimumSize;
        button.PivotOffset = button.Size / 2f;
        foreach (NinePatchRect light in button.GetChildren().OfType<NinePatchRect>())
        {
            light.PivotOffset = button.PivotOffset;
        }
    }

    /// <summary>Keeps a node for the vanilla animations, but draws something else in the place of the whole button.</summary>
    private static void Draw(NinePatchRect node, Material material)
    {
        node.Texture = null;
        // These also set the smallest size of the node.
        node.PatchMarginLeft = 0;
        node.PatchMarginTop = 0;
        node.PatchMarginRight = 0;
        node.PatchMarginBottom = 0;
        node.Material = material;
        node.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        node.PivotOffset = new Vector2(Width, Height) / 2f;
        ColorRect drawing = new() { UseParentMaterial = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        node.AddChild(drawing);
        drawing.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    private static void ClipRelic(Control button, RelicModel relic)
    {
        ColorRect tile = MakeTile(new Aspect(relic.BigIcon, MainColor.Of(relic.BigIcon), null));
        PlaceTile(tile, -18f);
        tile.PivotOffset = tile.Size / 2f;
        tile.RotationDegrees = RelicTilt;
        button.AddChild(tile);
        ColorRect clip = Paper.MakeClip(new Vector2(TileSize - 28f, -21f));
        tile.AddChild(clip);
    }

    /// <summary>In the middle of a strip, which can be higher than usual.</summary>
    private static void PlaceTile(Control tile, float left)
    {
        tile.AnchorTop = 0.5f;
        tile.AnchorBottom = 0.5f;
        tile.OffsetLeft = left;
        tile.OffsetTop = -TileSize / 2f;
        tile.OffsetRight = left + TileSize;
        tile.OffsetBottom = TileSize / 2f;
    }

    private static List<Aspect> AspectsOf(EventOption option, bool isRelicShown)
    {
        List<Aspect> aspects = [];
        HashSet<ModelId> seen = [];
        if (option.Relic is { } relic && seen.Add(relic.Id) && !isRelicShown)
        {
            aspects.Add(new Aspect(relic.BigIcon, MainColor.Of(relic.BigIcon), null));
        }
        foreach (IHoverTip tip in option.HoverTips)
        {
            if (tip.CanonicalModel is not { } model || aspects.Count == MaxTiles || !seen.Add(model.Id))
            {
                continue;
            }
            switch (model)
            {
                case RelicModel given:
                    aspects.Add(new Aspect(given.BigIcon, MainColor.Of(given.BigIcon), null));
                    break;
                case PotionModel potion:
                    aspects.Add(new Aspect(potion.LargeImage, MainColor.Of(potion.LargeImage), null));
                    break;
                case CardModel card:
                    aspects.Add(new Aspect(card.Portrait, CardPatches.PrintColor(card.Portrait, card.Type), card.Type));
                    break;
            }
        }
        return aspects;
    }

    private static ColorRect MakeTile(Aspect aspect)
    {
        ColorRect tile = Aspects.MakeTile(TileSize);
        bool isCard = aspect.Card != null;
        // The picture of a card fills the tile up to its border.
        float share = isCard ? 0.83f : IconShare;
        TextureRect icon = new()
        {
            Texture = aspect.Icon,
            Material = new ShaderMaterial { Shader = isCard ? Skin.CardPortrait : Skin.IconPrint },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = isCard
                ? TextureRect.StretchModeEnum.KeepAspectCovered
                : TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile.Size * share,
            Position = tile.Size * (1f - share) / 2f,
        };
        tile.AddChild(icon);
        Aspects.Print(tile, icon, aspect.Color, isCard ? Aspects.Pattern.Plain : Aspects.Pattern.Circle);
        return tile;
    }

    private static ShaderMaterial MakeLight(Color color)
    {
        ShaderMaterial light = new() { Shader = Slip };
        light.SetShaderParameter("glow", 1f);
        light.SetShaderParameter("light", color);
        return light;
    }

    private static ShaderMaterial MakeText()
    {
        ShaderMaterial text = (ShaderMaterial)Skin.TipText.Duplicate();
        text.SetShaderParameter("faded", Skin.Ink);
        return text;
    }
}
