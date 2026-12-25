using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Powers and intents as aspects: an icon printed on a small tile of one flat color with an ink border, and the number
/// next to it.
/// </summary>
internal static class Aspects
{
    /// <summary>Matches aspect.gdshader.</summary>
    public enum Pattern
    {
        Plain,
        Circle,
        Rays,
        ManyRays,
    }

    public static readonly Color NumberColor = new("b4e4e6");

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName PatternParameter = "pattern";

    public static ColorRect MakeTile(float size) => new()
    {
        Name = "CsUiAspect",
        Material = new ShaderMaterial { Shader = Skin.Aspect },
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Size = Vector2.One * size,
    };

    /// <summary>Puts a tile in the middle of an icon and hides the icon itself, so that its layout stays.</summary>
    public static ShaderMaterial CoverWithTile(TextureRect icon, float size)
    {
        icon.SelfModulate = Colors.Transparent;
        ColorRect tile = MakeTile(size);
        icon.AddChild(tile);
        tile.SetAnchorsPreset(Control.LayoutPreset.Center);
        tile.OffsetLeft = -size / 2f;
        tile.OffsetTop = -size / 2f;
        tile.OffsetRight = size / 2f;
        tile.OffsetBottom = size / 2f;
        return (ShaderMaterial)tile.Material;
    }

    /// <summary>Gives a tile and the icon on it their color.</summary>
    public static void Print(CanvasItem tile, CanvasItem icon, Color color, Pattern pattern)
    {
        ShaderMaterial material = (ShaderMaterial)tile.Material;
        material.SetShaderParameter(FlatColor, color);
        material.SetShaderParameter(PatternParameter, (int)pattern);
        ((ShaderMaterial)icon.Material).SetShaderParameter(FlatColor, color);
    }
}

/// <summary>Powers lie in centered rows in front of their creature. Hovering, flashing and pulsing stay vanilla.</summary>
[HarmonyPatch]
internal static class PowerAspects
{
    private const float TileSize = 40f;
    private const float IconScale = 0.76f;
    private const int NumberSize = 25;
    private const float NumberGap = 4f;
    private const float Gap = 9f;
    private const float RowPitch = 46f;

    // Vanilla makes the container this much wider than the creature.
    private const float VanillaPadding = 25f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPower), nameof(NPower._Ready))]
    private static void BeforeReady(NPower __instance)
    {
        // The tile follows the icon when vanilla drops it in and enlarges it.
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        ShaderMaterial print = new() { Shader = Skin.IconPrint };
        print.SetShaderParameter("inset", IconScale);
        print.SetShaderParameter("middle", Vector2.One * TileSize / 2f);
        icon.Material = print;
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.ShowBehindParent = true;
        icon.AddChild(tile);

        Label number = __instance.GetNode<Label>("%AmountLabel");
        number.Position = new Vector2(TileSize + NumberGap, 0f);
        number.Size = new Vector2(0f, TileSize);
        number.HorizontalAlignment = HorizontalAlignment.Left;
        number.ApplyLocaleFontSubstitution(FontType.Bold, "font");
        number.AddThemeFontSizeOverride("font_size", NumberSize);
        number.AddThemeColorOverride("font_outline_color", Skin.Ink);
        number.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPower), "Reload")]
    private static void AfterReload(NPower __instance, PowerModel? ____model, TextureRect ____icon)
    {
        if (____model != null && __instance.IsNodeReady())
        {
            Aspects.Print(
                ____icon.GetNode<ColorRect>("CsUiAspect"),
                ____icon,
                MainColor.Of(____model.BigIcon),
                ____model.Type == PowerType.Debuff ? Aspects.Pattern.ManyRays : Aspects.Pattern.Circle);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPower), "RefreshAmount")]
    private static void AfterRefreshAmount(NPower __instance, PowerModel? ____model, MegaLabel ____amountLabel)
    {
        // Vanilla uses red for amounts that hurt.
        if (____model?.AmountLabelColor == StsColors.cream)
        {
            ____amountLabel.AddThemeColorOverride("font_color", Aspects.NumberColor);
        }
        float width = TileSize;
        if (____amountLabel.Text.Length > 0)
        {
            width += NumberGap + ____amountLabel.GetThemeFont("font")
                .GetStringSize(____amountLabel.Text, HorizontalAlignment.Left, -1, NumberSize).X;
        }
        if (__instance.Size.X != width)
        {
            __instance.CustomMinimumSize = new Vector2(width, TileSize);
            __instance.Size = __instance.CustomMinimumSize;
            if (__instance.Container is { } container)
            {
                Arrange(container);
            }
        }
    }

    private static readonly System.Action<NPowerContainer> Arrange =
        AccessTools.MethodDelegate<System.Action<NPowerContainer>>(AccessTools.Method(typeof(NPowerContainer), "UpdatePositions"));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPowerContainer), "UpdatePositions")]
    private static bool InsteadOfUpdatePositions(NPowerContainer __instance, List<NPower> ____powerNodes)
    {
        float total = -Gap;
        foreach (NPower power in ____powerNodes)
        {
            total += power.Size.X + Gap;
        }
        // Large collections use two rows that are wider than the creature, like in vanilla.
        float limit = Mathf.Max(__instance.Size.X / __instance.Scale.X, total / 2f + TileSize);
        float middle = (__instance.Size.X - VanillaPadding) / 2f / __instance.Scale.X;

        int first = 0;
        for (int row = 0; first < ____powerNodes.Count; row++)
        {
            int last = first;
            float width = ____powerNodes[first].Size.X;
            while (last + 1 < ____powerNodes.Count && width + Gap + ____powerNodes[last + 1].Size.X <= limit)
            {
                width += Gap + ____powerNodes[++last].Size.X;
            }
            float x = middle - width / 2f;
            for (; first <= last; first++)
            {
                ____powerNodes[first].Position = new Vector2(x, row * RowPitch);
                x += ____powerNodes[first].Size.X + Gap;
            }
        }
        return false;
    }
}

/// <summary>Intents float upright above their creature. Their animation, tips and fades stay vanilla.</summary>
[HarmonyPatch(typeof(NIntent))]
internal static class IntentAspects
{
    private const float TileSize = 52f;
    private const float Height = 64f;
    private const int NumberSize = 32;
    private const float NumberGap = 6f;
    private const int Gap = 10;

    // The number of hits is part of the localized text.
    private const string VanillaRepeatSize = "[font_size=18]";
    private const string RepeatSize = "[font_size=26]";

    // Vanilla moves intents up and down around this height. Tiles in a row only move a little.
    private const float Rest = -8f;
    private const float Bob = 0.3f;

    private static readonly Vector2 Middle = new(TileSize / 2f, Height / 2f);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NIntent._Ready))]
    private static void AfterReady(
        NIntent __instance,
        Control ____intentHolder,
        Sprite2D ____intentSprite,
        MegaRichTextLabel ____valueLabel,
        CpuParticles2D ____intentParticle)
    {
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.Position = Middle - tile.Size / 2f;
        ____intentHolder.AddChild(tile);
        ____intentHolder.MoveChild(tile, 0);
        ____intentSprite.Material = new ShaderMaterial { Shader = Skin.IconPrint };
        ____intentSprite.Position = Middle;
        ____intentParticle.Position = Middle;

        ____valueLabel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        ____valueLabel.Position = new Vector2(TileSize + NumberGap, 0f);
        ____valueLabel.Size = new Vector2(120f, Height);
        ____valueLabel.VerticalAlignment = VerticalAlignment.Center;
        ____valueLabel.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        ____valueLabel.AddThemeFontSizeOverride("normal_font_size", NumberSize);
        ____valueLabel.AddThemeColorOverride("default_color", Aspects.NumberColor);
        ____valueLabel.AddThemeColorOverride("font_outline_color", Skin.Ink);

        if (__instance.GetParent() is HBoxContainer row)
        {
            row.AddThemeConstantOverride("separation", Gap);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("UpdateVisuals")]
    private static void AfterUpdateVisuals(
        NIntent __instance,
        Control ____intentHolder,
        Sprite2D ____intentSprite,
        MegaRichTextLabel ____valueLabel,
        string? ____animationName)
    {
        (Color color, Aspects.Pattern pattern) = LooksOf(____animationName);
        // The vanilla icons fill their frames to different degrees.
        ____intentSprite.Scale = Vector2.One * ____animationName switch
        {
            "stun" => 0.58f,
            { } name when name.StartsWith("attack") => 0.92f,
            _ => 0.76f,
        };
        Aspects.Print(____intentHolder.GetNode<ColorRect>("CsUiAspect"), ____intentSprite, color, pattern);
        ____valueLabel.Text = ____valueLabel.Text.Replace(VanillaRepeatSize, RepeatSize);
        float number = ____valueLabel.Text.Length > 0 ? NumberGap + ____valueLabel.GetContentWidth() : 0f;
        __instance.CustomMinimumSize = new Vector2(TileSize + number, Height);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NIntent._Process))]
    private static void AfterProcess(Control ____intentHolder) =>
        ____intentHolder.Position = new Vector2(0f, Mathf.Lerp(Rest, ____intentHolder.Position.Y, Bob));

    // The main colors of the vanilla icons. They are frames in one large atlas, which is too slow to measure in a fight.
    public static (Color Color, Aspects.Pattern Pattern) LooksOf(string? animation) => animation switch
    {
        "buff" => (new Color("56a6d6"), Aspects.Pattern.Circle),
        "defend" => (new Color("72b1d6"), Aspects.Pattern.Circle),
        "heal" => (new Color("7fcf5a"), Aspects.Pattern.Circle),
        "summon" => (new Color("9974d6"), Aspects.Pattern.Circle),
        "card_debuff" => (new Color("d66e2f"), Aspects.Pattern.ManyRays),
        "debuff" or "debuff_strong" => (new Color("d6362f"), Aspects.Pattern.ManyRays),
        "status" => (new Color("8757d6"), Aspects.Pattern.ManyRays),
        "stun" => (new Color("d6c22f"), Aspects.Pattern.ManyRays),
        "escape" => (new Color("d63e35"), Aspects.Pattern.Plain),
        "sleep" => (new Color("d6bf66"), Aspects.Pattern.Plain),
        "unknown" => (new Color("d6c96d"), Aspects.Pattern.Plain),
        { } name when name.StartsWith("attack") || name == "death_blow" => (new Color("e0584a"), Aspects.Pattern.ManyRays),
        _ => (MainColor.Neutral, Aspects.Pattern.Plain),
    };
}
