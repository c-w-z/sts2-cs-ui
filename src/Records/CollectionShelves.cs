using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.PotionLab;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;

namespace CsUi;

/// <summary>
/// The relic collection and the potion lab as cabinets on a wall: every group is a cabinet with a title, and what
/// was found stands on its shelves as small cards. Things that were not found leave an empty place, and locked ones
/// are cards that lie face down.
/// </summary>
[HarmonyPatch]
internal static class CollectionShelves
{
    private const int Columns = 13;
    private const int Gap = 16;
    private const int PadX = 28;
    private const int PadY = 24;
    private const int HeaderGap = 10;
    private const int GroupGap = 26;
    private const float TileSize = 50f;
    private const int HeaderIndent = 60;
    private const float HeaderHeight = 48f;

    // Matches catalogue_shelf.gdshader.
    private const int RowGap = 36;

    private const float BadgeSize = 20f;

    // The hovered card grows beyond the place that vanilla puts the tip next to.
    private const float TipGap = 26f;
    private static readonly AccessTools.FieldRef<Dictionary<Control, NHoverTipSet>> ActiveTips =
        AccessTools.StaticFieldRefAccess<Dictionary<Control, NHoverTipSet>>(
            AccessTools.Field(typeof(NHoverTipSet), "_activeHoverTips"));

    private static readonly Shader Shelf = Skin.LoadShader("catalogue_shelf");
    private static readonly Shader Card = Skin.LoadShader("catalogue_card");
    private static readonly ShaderMaterial Unseen = MakeFace(isLocked: false, isHovered: false);
    private static readonly ShaderMaterial UnseenHovered = MakeFace(isLocked: false, isHovered: true);
    private static readonly ShaderMaterial Locked = MakeFace(isLocked: true, isHovered: false);
    private static readonly ShaderMaterial LockedHovered = MakeFace(isLocked: true, isHovered: true);
    private static readonly Color Silhouette = new(0.4f, 0.66f, 0.7f, 0.75f);
    private static readonly string PaleTag = "[color=#" + SettingsWindow.Title.ToHtml(false) + "]";
    private static readonly StringName FaceName = "CsUiFace";
    private static readonly Dictionary<Color, StyleBoxFlat> Badges = new();

    /// <summary>The groups by the names of their nodes, which both screens share.</summary>
    private static readonly Dictionary<string, (CatalogueTile.Glyph Glyph, Color Color)> Groups = new()
    {
        ["Starter"] = (CatalogueTile.Glyph.Gate, new Color("f2606a")),
        ["Common"] = (CatalogueTile.Glyph.Ring, CatalogueTile.Common),
        ["Uncommon"] = (CatalogueTile.Glyph.Diamond, CatalogueTile.Uncommon),
        ["Rare"] = (CatalogueTile.Glyph.Star, CatalogueTile.Rare),
        ["Shop"] = (CatalogueTile.Glyph.Coin, new Color("e08a2c")),
        ["Ancient"] = (CatalogueTile.Glyph.Eye, new Color("a452f2")),
        ["Event"] = (CatalogueTile.Glyph.Moon, CatalogueTile.Other),
        ["Special"] = (CatalogueTile.Glyph.Moon, CatalogueTile.Other),
    };

    private static ShaderMaterial MakeFace(bool isLocked, bool isHovered)
    {
        ShaderMaterial material = new() { Shader = Card };
        material.SetShaderParameter("locked", isLocked ? 1f : 0f);
        material.SetShaderParameter("border", isHovered ? NCardHighlight.playableColor : Colors.Transparent);
        return material;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRelicCollection), nameof(NRelicCollection._Ready))]
    private static void BeforeRelics(NRelicCollection __instance) => HangWall(__instance);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPotionLab), nameof(NPotionLab._Ready))]
    private static void BeforePotions(NPotionLab __instance) => HangWall(__instance);

    private static void HangWall(Control screen)
    {
        screen.GetNode<CanvasItem>("ScreenContents/BorderGradient").Visible = false;
        MarginContainer content = screen.GetNode<MarginContainer>("ScreenContents/Content");
        CatalogueWall.Hang(screen, content);
        content.AddThemeConstantOverride("margin_top", 70);
        content.AddThemeConstantOverride("margin_bottom", 90);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollectionCategory), nameof(NRelicCollectionCategory._Ready))]
    private static void AfterRelicGroup(
        NRelicCollectionCategory __instance, RichTextLabel ____headerLabel, GridContainer ____relicsContainer, Control ____spacer) =>
        BuildCabinet(__instance, ____headerLabel, ____relicsContainer, ____spacer);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionLabCategory), nameof(NPotionLabCategory._Ready))]
    private static void AfterPotionGroup(
        NPotionLabCategory __instance, RichTextLabel ____headerLabel, GridContainer ____potionContainer) =>
        BuildCabinet(__instance, ____headerLabel, ____potionContainer, __instance.GetNode<Control>("Spacer"));

    private static void BuildCabinet(Control group, RichTextLabel header, GridContainer grid, Control spacer)
    {
        grid.Columns = Columns;
        grid.AddThemeConstantOverride("h_separation", Gap);
        grid.AddThemeConstantOverride("v_separation", RowGap);
        grid.CustomMinimumSize = new Vector2(Columns * (SmallCard.Size.X + Gap) - Gap, 0f);
        spacer.CustomMinimumSize = new Vector2(0f, GroupGap);

        MarginContainer margins = grid.GetParent<MarginContainer>();
        margins.AddThemeConstantOverride("margin_left", PadX);
        margins.AddThemeConstantOverride("margin_right", PadX);
        margins.AddThemeConstantOverride("margin_top", PadY + HeaderGap);
        margins.AddThemeConstantOverride("margin_bottom", PadY);
        ColorRect cabinet = new()
        {
            Name = "CsUiCabinet",
            Material = new ShaderMaterial { Shader = Shelf },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        margins.AddChild(cabinet);
        margins.MoveChild(cabinet, 0);

        SettingsWindow.PrintLight(header, SettingsWindow.Text);
        header.AddThemeColorOverride("font_outline_color", Skin.Ink);
        header.AddThemeConstantOverride("outline_size", 6);
        header.ApplyLocaleFontSubstitution(FontType.Bold, "bold_font");
        header.CustomMinimumSize = new Vector2(0f, HeaderHeight);
        header.VerticalAlignment = VerticalAlignment.Center;
        if (Groups.TryGetValue(group.Name, out (CatalogueTile.Glyph Glyph, Color Color) look))
        {
            header.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = HeaderIndent });
            ColorRect tile = CatalogueTile.Make(look.Glyph, look.Color, TileSize);
            tile.Position = new Vector2(0f, (HeaderHeight - TileSize) / 2f);
            header.AddChild(tile);
        }
    }

    // Vanilla waits for a frame at the end of loading, so this runs as soon as every entry exists.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollection), "LoadRelics")]
    private static void AfterRelicsLoaded(NRelicCollection __instance)
    {
        List<Pending> cards = new();
        foreach (Node group in __instance.GetNode("%Relics").GetChildren())
        {
            Fill((NRelicCollectionCategory)group, cards);
        }
        Shelves.Open(__instance, cards);
    }

    private static void Fill(NRelicCollectionCategory group, List<Pending> cards)
    {
        PrintHeader(group.GetNode<RichTextLabel>("%Header"));
        TextureRect icon = group.GetNode<TextureRect>("%Icon");
        if (icon is { Visible: true, Texture: not null })
        {
            PrintIcon(icon);
        }
        // Subcategories come before the empty grid of their parent.
        foreach (NRelicCollectionCategory part in group.GetChildren().OfType<NRelicCollectionCategory>())
        {
            Fill(part, cards);
        }
        GridContainer grid = group.GetNode<GridContainer>("%RelicsContainer");
        grid.GetParent<Control>().Visible = grid.GetChildCount() > 0;
        foreach (Node child in grid.GetChildren())
        {
            NRelicCollectionEntry entry = (NRelicCollectionEntry)child;
            if (entry.ModelVisibility == ModelVisibility.Visible)
            {
                cards.Add(new Pending(entry, entry.relic));
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionLab), "LoadPotions")]
    private static void AfterPotionsLoaded(NPotionLab __instance)
    {
        List<Pending> cards = new();
        foreach (NPotionLabCategory group in __instance.GetNode("ScreenContents/Content/PotionsContainer").GetChildren().OfType<NPotionLabCategory>())
        {
            PrintHeader(group.GetNode<RichTextLabel>("Header"));
            foreach (NLabPotionHolder holder in group.GetNode("%PotionsContainer").GetChildren().OfType<NLabPotionHolder>())
            {
                if (!holder.GetChild(0).GetChild(0).HasNode(new NodePath(FaceName)))
                {
                    cards.Add(new Pending(holder, holder.GetChild(0).GetChild<NPotion>(0).Model));
                }
            }
        }
        Shelves.Open(__instance, cards);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollection), nameof(NRelicCollection.OnSubmenuClosed))]
    private static void AfterRelicsClosed() => Shelves.Close();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionLab), nameof(NPotionLab.OnSubmenuClosed))]
    private static void AfterPotionsClosed() => Shelves.Close();

    private static void PrintHeader(RichTextLabel header) => header.Text = Pale(header.Text);

    /// <summary>Turns the colored titles of vanilla into those of a dark window.</summary>
    public static string Pale(string text) => text
        .Replace("[gold]", PaleTag).Replace("[/gold]", "[/color]")
        .Replace("[blue]", PaleTag).Replace("[/blue]", "[/color]");

    /// <summary>The face of an Ancient as an aspect in front of its name.</summary>
    private static void PrintIcon(TextureRect icon)
    {
        Color color = MainColor.Of(icon.Texture);
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", 0.8f);
        print.SetShaderParameter("middle", icon.CustomMinimumSize / 2f);
        icon.Material = print;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ColorRect tile = Aspects.MakeTile(icon.CustomMinimumSize.X);
        tile.ShowBehindParent = true;
        icon.AddChild(tile);
        Aspects.Print(tile, icon, color, Aspects.Pattern.Circle);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollectionEntry), nameof(NRelicCollectionEntry._Ready))]
    private static void AfterRelic(NRelicCollectionEntry __instance, Control ____relicHolder, Control ____relicNode)
    {
        PlaceOnCard(__instance, ____relicHolder, ____relicNode);
        if (____relicNode is NRelic relic)
        {
            PrintUnprinted(relic, relic.Icon, relic.Outline, __instance.ModelVisibility);
        }
        else
        {
            ____relicNode.Modulate = Colors.White;
            ____relicNode.SelfModulate = Colors.Transparent;
            AddFace(____relicNode, Locked);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NLabPotionHolder), nameof(NLabPotionHolder._Ready))]
    private static void AfterPotion(
        NLabPotionHolder __instance, Control ____potionHolder, NPotion ____potionNode, ModelVisibility ____visibility)
    {
        PlaceOnCard(__instance, ____potionHolder, ____potionNode);
        ____potionNode.Modulate = Colors.White;
        PrintUnprinted(____potionNode, ____potionNode.Image, ____potionNode.Outline, ____visibility);
    }

    /// <summary>
    /// Makes an entry as large as a small card. What it shows stays in the place of the print, and grows from the middle
    /// of the card when vanilla enlarges it.
    /// </summary>
    private static void PlaceOnCard(Control entry, Control holder, Control thing)
    {
        entry.CustomMinimumSize = SmallCard.Size;
        entry.PivotOffset = SmallCard.Size / 2f;
        holder.CustomMinimumSize = Vector2.Zero;
        holder.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        holder.Scale = Vector2.One;
        holder.Position = Vector2.Zero;
        holder.Size = SmallCard.Size;
        thing.Position = SmallCard.PrintMiddle - thing.Size / 2f;
        thing.PivotOffset = SmallCard.Size / 2f - thing.Position;
    }

    private static void PrintUnprinted(Control thing, CanvasItem icon, CanvasItem outline, ModelVisibility visibility)
    {
        if (visibility == ModelVisibility.NotSeen)
        {
            outline.Modulate = Colors.White;
            outline.SelfModulate = Silhouette;
            AddFace(thing, Unseen);
            return;
        }
        icon.Visible = false;
        outline.Visible = false;
        if (visibility == ModelVisibility.Locked)
        {
            AddFace(thing, Locked);
        }
    }

    private static void AddFace(Control thing, ShaderMaterial material)
    {
        ColorRect face = MakeQuad(material);
        face.ShowBehindParent = true;
        face.Position -= thing.Position;
        thing.AddChild(face);
    }

    private static ColorRect MakeQuad(ShaderMaterial material)
    {
        // The quad of small_card.gdshader.
        const float margin = 16f;
        return new ColorRect
        {
            Name = FaceName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -Vector2.One * margin,
            Size = SmallCard.Size + Vector2.One * margin * 2f,
        };
    }

    /// <summary>Prints the card of a thing that the player knows.</summary>
    private static void Print(Pending pending)
    {
        Control thing = pending.Entry.GetChild(0).GetChild<Control>(0);
        (Texture2D icon, string title, Color? owner) = pending.Model switch
        {
            RelicModel relic => (relic.BigIcon, relic.Title.GetFormattedText(), ModelDb.AllCharacterRelicPools
                .FirstOrDefault(pool => pool.AllRelicIds.Contains(relic.Id))?.LabOutlineColor),
            PotionModel potion => (potion.LargeImage, potion.Title.GetFormattedText(), ModelDb.AllCharacterPotionPools
                .FirstOrDefault(pool => pool.AllPotionIds.Contains(potion.Id))?.LabOutlineColor),
            _ => throw new System.ArgumentException("Collections only have relics and potions."),
        };
        Control card = WareCard.Make(
            thing, icon, title, pending.Model is PotionModel ? SmallCard.Pattern.Bands : SmallCard.Pattern.Rings);
        card.Position = -thing.Position;
        if (owner is { } color)
        {
            Panel badge = new()
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(SmallCard.Size.X - BadgeSize * 0.72f, -BadgeSize * 0.28f),
                Size = Vector2.One * BadgeSize,
            };
            badge.AddThemeStyleboxOverride("panel", BadgeOf(color));
            card.AddChild(badge);
        }
        if (pending.Entry.ZIndex > 0)
        {
            SmallCard.SetBorder(card, true);
        }
    }

    /// <summary>The seal of the character that a thing belongs to.</summary>
    private static StyleBoxFlat BadgeOf(Color owner)
    {
        if (!Badges.TryGetValue(owner, out StyleBoxFlat? badge))
        {
            badge = new StyleBoxFlat { BgColor = Skin.Flat(owner), BorderColor = Skin.Ink, CornerDetail = 8 };
            badge.SetBorderWidthAll(3);
            badge.SetCornerRadiusAll((int)(BadgeSize / 2f));
            Badges[owner] = badge;
        }
        return badge;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollectionEntry), "OnFocus")]
    private static void AfterRelicFocus(NRelicCollectionEntry __instance) => SetHovered(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicCollectionEntry), "OnUnfocus")]
    private static void AfterRelicUnfocus(NRelicCollectionEntry __instance) => SetHovered(__instance, false);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NLabPotionHolder), "OnFocus")]
    private static void AfterPotionFocus(NLabPotionHolder __instance) => SetHovered(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NLabPotionHolder), "OnUnfocus")]
    private static void AfterPotionUnfocus(NLabPotionHolder __instance) => SetHovered(__instance, false);

    private static void SetHovered(Control entry, bool isHovered)
    {
        entry.ZIndex = isHovered ? 1 : 0;
        if (isHovered && ActiveTips().TryGetValue(entry, out NHoverTipSet? tips))
        {
            bool isLeft = HoverTip.GetHoverTipAlignment(entry) == HoverTipAlignment.Left;
            tips.SetExtraFollowOffset(new Vector2(isLeft ? -TipGap : TipGap, 0f));
        }
        Node thing = entry.GetChild(0).GetChild(0);
        if (thing.GetNodeOrNull<ColorRect>(new NodePath(FaceName)) is { } face)
        {
            bool isLocked = face.Material == Locked || face.Material == LockedHovered;
            face.Material = isLocked ? (isHovered ? LockedHovered : Locked) : (isHovered ? UnseenHovered : Unseen);
        }
        else if (WareCard.In(thing) is { } card)
        {
            SmallCard.SetBorder(card, isHovered);
        }
    }

    private sealed record Pending(Control Entry, AbstractModel Model);

    /// <summary>
    /// Prints the cards of the open collection when they come near the screen, a few in every frame. Loading and
    /// measuring hundreds of large icons at once would hold up the screen.
    /// </summary>
    private static class Shelves
    {
        private const double Budget = 5.0;
        private const float Ahead = 500f;

        private static readonly List<Pending> Waiting = new();
        private static SceneTree? _tree;

        public static void Open(Control screen, List<Pending> cards)
        {
            Close();
            Waiting.AddRange(cards);
            _tree = screen.GetTree();
            _tree.ProcessFrame += Update;
        }

        public static void Close()
        {
            Waiting.Clear();
            if (_tree != null)
            {
                _tree.ProcessFrame -= Update;
                _tree = null;
            }
        }

        private static void Update()
        {
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < Waiting.Count;)
            {
                Pending pending = Waiting[i];
                if (!GodotObject.IsInstanceValid(pending.Entry) || !pending.Entry.IsInsideTree())
                {
                    Close();
                    return;
                }
                float top = pending.Entry.GlobalPosition.Y;
                if (top > pending.Entry.GetViewportRect().Size.Y + Ahead)
                {
                    // The entries are in the order of the page.
                    return;
                }
                if (top < -Ahead)
                {
                    i++;
                    continue;
                }
                Waiting.RemoveAt(i);
                Print(pending);
                if (Stopwatch.GetElapsedTime(start).TotalMilliseconds > Budget)
                {
                    return;
                }
            }
            if (Waiting.Count == 0)
            {
                Close();
            }
        }
    }
}
