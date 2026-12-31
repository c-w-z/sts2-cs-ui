using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// An aspect: an icon on a small tile of one flat color with an ink border. The icon lies in a box in the middle of the
/// tile, whatever the size and the shape of its picture, because other mods bring pictures of any size.
/// </summary>
internal static class Aspects
{
    public static readonly Color NumberColor = new("b4e4e6");

    // The box of the icon, as a part of the side of the tile.
    private const float IconShare = 0.78f;

    private static readonly NodePath TileName = "CsUiAspect";
    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName GroundParameter = "ground";
    private static readonly StringName Inset = "inset";
    private static readonly StringName Middle = "middle";

    /// <summary>A new tile with a new icon on it. It keeps its size in a container.</summary>
    public static ColorRect Make(
        Texture2D? picture, float size, Color color, Ground ground, PictureKind kind, float share = IconShare, ShaderMaterial? print = null)
    {
        ColorRect tile = MakeTile(size);
        tile.CustomMinimumSize = tile.Size;
        TextureRect icon = new()
        {
            Name = "Icon",
            Texture = picture,
            Material = print ?? SmallCard.IconPrint(color, kind),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        tile.AddChild(icon);
        Seat(tile, icon, share);
        Print(tile, color, ground);
        return tile;
    }

    /// <summary>
    /// Prints an icon of the game and puts a tile behind it, which moves with it. The icon keeps its place in the layout.
    /// Doing it again only changes the color. Another <paramref name="makePrint"/> has to know the same parameters.
    /// </summary>
    public static void PutOnTile(
        TextureRect icon,
        float size,
        Color color,
        Ground ground,
        PictureKind kind,
        float share = IconShare,
        Func<Color, ShaderMaterial>? makePrint = null)
    {
        if (TileOf(icon) == null)
        {
            icon.Material = makePrint?.Invoke(color) ?? SmallCard.IconPrint(color, kind);
            KeepInBox(icon, size * share);
        }
        Print(LayTile(icon, size), icon, color, ground);
    }

    /// <summary>Moves an icon of the game onto a tile of its own.</summary>
    public static void Seat(ColorRect tile, TextureRect icon, float share = IconShare)
    {
        if (icon.GetParent() != tile)
        {
            icon.Reparent(tile, keepGlobalTransform: false);
        }
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.CustomMinimumSize = Vector2.Zero;
        icon.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        icon.Size = tile.Size * share;
        icon.Position = tile.Size * (1f - share) / 2f;
    }

    /// <summary>
    /// Draws an icon in a box in its middle, for a material with "inset" and "middle". Its place in the layout can have
    /// any other size.
    /// </summary>
    public static void KeepInBox(TextureRect icon, float side)
    {
        ShaderMaterial print = (ShaderMaterial)icon.Material;
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        // Godot draws it again after every change of its size or its picture.
        icon.Draw += () =>
        {
            if (icon.Texture is not { } picture)
            {
                return;
            }
            Vector2 size = picture.GetSize();
            Vector2 room = icon.Size / size;
            print.SetShaderParameter(Inset, side / (Mathf.Min(room.X, room.Y) * Mathf.Max(size.X, size.Y)));
            print.SetShaderParameter(Middle, icon.Size / 2f);
        };
    }

    /// <summary>The tile in the middle of a control and behind it.</summary>
    public static ColorRect LayTile(Control control, float size)
    {
        if (TileOf(control) is { } tile)
        {
            return tile;
        }
        tile = MakeTile(size);
        tile.ShowBehindParent = true;
        AddToMiddle(control, tile);
        control.MoveChild(tile, 0);
        return tile;
    }

    public static ColorRect? TileOf(Node parent) => parent.GetNodeOrNull<ColorRect>(TileName);

    public static ColorRect MakeTile(float size) => new()
    {
        Name = TileName.ToString(),
        Material = new ShaderMaterial { Shader = Skin.Aspect },
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Size = Vector2.One * size,
    };

    /// <summary>Puts a tile in the middle of an icon and hides the icon itself, so that its layout stays.</summary>
    public static ShaderMaterial CoverWithTile(TextureRect icon, float size)
    {
        icon.SelfModulate = Colors.Transparent;
        ColorRect tile = MakeTile(size);
        AddToMiddle(icon, tile);
        return (ShaderMaterial)tile.Material;
    }

    /// <summary>Gives a tile and the icon on it their color.</summary>
    public static void Print(CanvasItem tile, CanvasItem icon, Color color, Ground ground)
    {
        Print(tile, color, ground);
        ((ShaderMaterial)icon.Material).SetShaderParameter(FlatColor, color);
    }

    public static void Print(CanvasItem tile, Color color, Ground ground)
    {
        ShaderMaterial material = (ShaderMaterial)tile.Material;
        material.SetShaderParameter(FlatColor, color);
        material.SetShaderParameter(GroundParameter, (int)ground);
    }

    private static void AddToMiddle(Control parent, ColorRect tile)
    {
        Vector2 half = tile.Size / 2f;
        parent.AddChild(tile);
        tile.SetAnchorsPreset(Control.LayoutPreset.Center);
        tile.OffsetLeft = -half.X;
        tile.OffsetTop = -half.Y;
        tile.OffsetRight = half.X;
        tile.OffsetBottom = half.Y;
    }
}

/// <summary>Powers lie in centered rows in front of their creature. Hovering, flashing and pulsing stay vanilla.</summary>
[HarmonyPatch]
internal static class PowerAspects
{
    private const float TileSize = 40f;
    private const float IconShare = 0.76f;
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
        Label number = __instance.GetNode<Label>("%AmountLabel");
        number.Position = new Vector2(TileSize + NumberGap, 0f);
        number.Size = new Vector2(0f, TileSize);
        number.HorizontalAlignment = HorizontalAlignment.Left;
        number.SetBold("font");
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
            Aspects.PutOnTile(
                ____icon,
                TileSize,
                MainColor.Of(____model.BigIcon),
                ____model.Type == PowerType.Debuff ? Ground.ManyRays : Ground.Circle,
                PictureKind.Power,
                IconShare);
        }
    }

    // Other mods replace the text of the amount, and the width has to fit the final one.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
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

    private static readonly Action<NPowerContainer> Arrange =
        AccessTools.MethodDelegate<Action<NPowerContainer>>(AccessTools.Method(typeof(NPowerContainer), "UpdatePositions"));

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
        ____intentSprite.Material = SmallCard.IconPrint(MainColor.Neutral, PictureKind.Power);
        ____intentSprite.Position = Middle;
        ____intentParticle.Position = Middle;

        ____valueLabel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        ____valueLabel.Position = new Vector2(TileSize + NumberGap, 0f);
        ____valueLabel.Size = new Vector2(120f, Height);
        ____valueLabel.VerticalAlignment = VerticalAlignment.Center;
        ____valueLabel.SetBold("normal_font");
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
        (Color color, Ground ground) = LooksOf(____animationName);
        // The vanilla icons fill their frames to different degrees.
        ____intentSprite.Scale = Vector2.One * ____animationName switch
        {
            "stun" => 0.58f,
            { } name when name.StartsWith("attack") => 0.92f,
            _ => 0.76f,
        };
        Aspects.Print(Aspects.TileOf(____intentHolder)!, ____intentSprite, color, ground);
        ____valueLabel.Text = ____valueLabel.Text.Replace(VanillaRepeatSize, RepeatSize);
        float number = ____valueLabel.Text.Length > 0 ? NumberGap + ____valueLabel.GetContentWidth() : 0f;
        __instance.CustomMinimumSize = new Vector2(TileSize + number, Height);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NIntent._Process))]
    private static void AfterProcess(Control ____intentHolder) =>
        ____intentHolder.Position = new Vector2(0f, Mathf.Lerp(Rest, ____intentHolder.Position.Y, Bob));

    // The main colors of the vanilla icons. They are frames in one large atlas, which is too slow to measure in a fight.
    public static (Color Color, Ground Ground) LooksOf(string? animation) => animation switch
    {
        "buff" => (new Color("56a6d6"), Ground.Circle),
        "defend" => (new Color("72b1d6"), Ground.Circle),
        "heal" => (new Color("7fcf5a"), Ground.Circle),
        "summon" => (new Color("9974d6"), Ground.Circle),
        "card_debuff" => (new Color("d66e2f"), Ground.ManyRays),
        "debuff" or "debuff_strong" => (new Color("d6362f"), Ground.ManyRays),
        "status" => (new Color("8757d6"), Ground.ManyRays),
        "stun" => (new Color("d6c22f"), Ground.ManyRays),
        "escape" => (new Color("d63e35"), Ground.Plain),
        "sleep" => (new Color("d6bf66"), Ground.Plain),
        "unknown" => (new Color("d6c96d"), Ground.Plain),
        { } name when name.StartsWith("attack") || name == "death_blow" => (new Color("e0584a"), Ground.ManyRays),
        _ => (MainColor.Neutral, Ground.Plain),
    };
}
