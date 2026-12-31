using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;

namespace CsUi;

/// <summary>
/// The run history as a page of a journal on the wall: the way through the Spire is a line of printed places, relics and
/// potions are aspects, and the deck is a list of very small cards.
/// </summary>
[HarmonyPatch]
internal static class RunJournal
{
    private const int PageTop = 92;
    private const int PageBottom = 58;
    private const float PageHeight = 860f;
    private const float NumberTile = 46f;
    private const int NumberGap = 4;
    private const int NumberTileGap = 10;
    private const float PortraitTile = 66f;
    private const float FlameGap = 12f;
    private const float RelicTile = 58f;
    private const float PotionTile = 50f;
    private const float EmptyPlace = 42f;
    // The boxes of the icons, as parts of their tiles.
    private const float PortraitShare = 0.698f;
    private const float RelicShare = 0.745f;
    private const float PotionShare = 0.864f;
    private const float CardSize = 40f;

    // The distance of two places in a row of the way, and from the name of the act to the middle of the first.
    private const float PlacePitch = 64f;
    private const float FirstPlace = 36f;
    private const float PlaceScale = 1.25f;
    private const float PlaceInset = 0.84f;

    private static readonly Color WayInk = new("18264a");
    private static readonly Color BossColor = new("d9689c");
    private static readonly Color AncientColor = new("5fa8dc");
    private static readonly Color Ivory = new("f6f0de");
    private static readonly Color Upgraded = new("2f7d4e");
    private static readonly Color Enchanted = new("7d3aa8");
    private static readonly Color Asleep = new(0.62f, 0.62f, 0.62f, 0.55f);
    private const int SmallestCardName = 17;
    private static readonly char[] ListEnd = [' ', ',', '，', '、', '،'];
    private static readonly Regex CountSpace = new(@"(?<=\d) (?=\S)");
    private static readonly Shader LedgerCard = Skin.LoadShader("ledger_card");
    private static readonly StyleBoxFlat Empty = MakeEmpty();

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRunHistory), nameof(NRunHistory._Ready))]
    private static void BeforePage(NRunHistory __instance)
    {
        MarginContainer content = __instance.GetNode<MarginContainer>("ScreenContents/Content");
        content.AddThemeConstantOverride("margin_top", PageTop);
        content.AddThemeConstantOverride("margin_bottom", PageBottom);
        Control page = content.GetNode<Control>("Container");
        page.CustomMinimumSize = page.CustomMinimumSize with { Y = PageHeight };
        RecordParts.Spread(RecordParts.AddLayer(content), Paper.Make(), 46f, 52f, 14f, 22f);
        CatalogueWall.Hang(__instance, content);

        Control scrollbar = __instance.GetNode<Control>("ScreenContents/Scrollbar");
        scrollbar.OffsetLeft += 12f;
        scrollbar.OffsetRight += 12f;

        PrintNumbers(page.GetNode<Control>("TopSection/LeftAlignedStuff"));
        foreach (string name in new[] { "%DateLabel", "%SeedLabel", "%GameModeLabel", "%BuildLabel", "%DeathQuoteLabel" })
        {
            Paper.PrintText(__instance.GetNode<RichTextLabel>(name));
        }
        PrintList(__instance.GetNode("%RelicHistory"), 6);
        PrintList(__instance.GetNode("%DeckHistory"), 14);
        PrintStamp(__instance.GetNode<Label>("%OutOfDateVisual/Label"));
    }

    /// <summary>Prints the header of the relics or of the deck, with a line under it and a gap before the entries.</summary>
    internal static void PrintList(Node list, int gap)
    {
        RichTextLabel header = list.GetNode<RichTextLabel>("Header");
        Paper.PrintText(header);
        header.ApplyLocaleFontSubstitution(FontType.Bold, "bold_font");
        ColorRect line = Paper.MakeLine(default);
        header.AddChild(line);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        line.OffsetTop = 2f;
        line.OffsetBottom = 3.5f;
        list.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_top", gap);
    }

    /// <summary>Takes a list out of the scene of the run history, which is the only place that has it.</summary>
    internal static T Take<T>(Node journal, string path, string list, Node target)
        where T : Control
    {
        T section = journal.GetNode<T>(path);
        section.GetParent().RemoveChild(section);
        section.Owner = null;
        // Vanilla finds the list by its unique name.
        Node container = section.GetNode(list);
        container.Owner = section;
        container.UniqueNameInOwner = true;
        target.AddChild(section);
        return section;
    }

    /// <summary>
    /// A line of the header does not end between a count and what it counts, and the list of counts has no comma at the end.
    /// </summary>
    internal static void TidyHeader(Node list)
    {
        MegaRichTextLabel header = list.GetNode<MegaRichTextLabel>("Header");
        header.Text = CountSpace.Replace(header.Text.TrimEnd(ListEnd), "\u00a0");
    }

    private static void PrintNumbers(Control row)
    {
        LicensedArt.Health.Cover(row.GetNode<TextureRect>("Hp/HpIcon"), NumberTile);
        LicensedArt.Time.Cover(row.GetNode<TextureRect>("TimeContainer/TimerIcon"), NumberTile);
        Coin.PutOnTile(row.GetNode<TextureRect>("Gold/GoldIcon"), NumberTile);
        FloorSign.PutOnTile(row.GetNode<TextureRect>("%FloorNumLabel/../FloorIconPositioner/FloorInfoIcon"), NumberTile);
        row.GetNode<CanvasItem>("%FloorNumLabel/../FloorIconPositioner/FloorInfoIcon/FloorInfoIcon2").Visible = false;
        foreach (string number in new[] { "%HpLabel", "%GoldLabel", "%FloorNumLabel", "%RunTimeLabel" })
        {
            Paper.PrintTitle(row.GetNode<Label>(number), Skin.Ink);
        }
        foreach (HBoxContainer group in new[] { "Hp", "Gold", "TimeContainer" }.Select(name => row.GetNode<HBoxContainer>(name)))
        {
            group.AddThemeConstantOverride("separation", NumberTileGap);
        }
        // The flame of the ascension reaches over the edge of the last portrait.
        Control flame = new() { CustomMinimumSize = new Vector2(FlameGap - NumberTileGap, 0f) };
        row.GetNode("Hp").AddChild(flame);
        row.GetNode("Hp").MoveChild(flame, 0);
        // Room for more players and modifiers before the date.
        row.AddThemeConstantOverride("separation", NumberGap);
        row.GetNode<Control>("Spacer").CustomMinimumSize = new Vector2(NumberGap, 0f);
        Control potions = row.GetNode<Control>("%PotionContainer");
        potions.GetNode<CanvasItem>("PotionBg").SelfModulate = Colors.Transparent;
        potions.GetNode<CanvasItem>("PotionErrorBg").Visible = false;
    }

    /// <summary>A note across the page of a run that this version of the game cannot read.</summary>
    private static void PrintStamp(Label stamp)
    {
        Paper.PrintTitle(stamp, Paper.Warning);
        ColorRect slip = Paper.Make();
        slip.ShowBehindParent = true;
        stamp.AddChild(slip);
        slip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        slip.OffsetTop = -14f;
        slip.OffsetBottom = 14f;
    }

    // Vanilla mirrors the picture of the right arrow.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NGoldArrowButton), nameof(NGoldArrowButton._Ready))]
    private static void BeforeArrow(NGoldArrowButton __instance)
    {
        if (__instance is NRunHistoryArrowButton)
        {
            PaperGlyph.Print(__instance.GetNode<TextureRect>("TextureRect"), PaperGlyph.Sign.Left);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NActHistoryEntry), nameof(NActHistoryEntry._Ready))]
    private static void AfterAct(MegaLabel ____actLabel, IReadOnlyList<MapPointHistoryEntry> ____entries)
    {
        Paper.PrintTitle(____actLabel, Skin.Ink);
        ColorRect way = new() { Color = WayInk, MouseFilter = Control.MouseFilterEnum.Ignore };
        ____actLabel.AddChild(way);
        way.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        way.OffsetLeft = FirstPlace;
        way.OffsetRight = FirstPlace + (____entries.Count - 1) * PlacePitch;
        way.OffsetTop = -1.25f;
        way.OffsetBottom = 1.25f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapPointHistoryEntry), nameof(NMapPointHistoryEntry._Ready))]
    private static void AfterPlace(MapPointHistoryEntry ____entry, TextureRect ____texture, TextureRect ____outline)
    {
        ____outline.SelfModulate = Colors.Transparent;
        MapEmblems.PrintSample(____texture, ____entry.MapPointType);
        ColorRect disc = ____texture.GetNode<ColorRect>("CsUiEmblem");
        disc.PivotOffset = disc.Size / 2f;
        disc.Scale = Vector2.One * PlaceScale;
        ShaderMaterial ink = (ShaderMaterial)____texture.Material;
        if (____entry.MapPointType is MapPointType.Boss or MapPointType.Ancient)
        {
            // These are small pictures instead of signs.
            ink = SmallCard.IconPrint(____entry.MapPointType == MapPointType.Boss ? BossColor : AncientColor, PictureKind.Map);
            ink.SetShaderParameter("middle", ____texture.Size / 2f);
            ____texture.Material = ink;
        }
        else if (____entry.Rooms[0].RoomType == RoomType.Event)
        {
            // This sign has no dark parts, so its whole shape is printed.
            ink.SetShaderParameter("bare", 2f);
        }
        ink.SetShaderParameter("inset", PlaceInset);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRunHistoryPlayerIcon), nameof(NRunHistoryPlayerIcon._Ready))]
    private static void BeforePlayer(NRunHistoryPlayerIcon __instance)
    {
        // The row is higher than the portraits, which stay at its top like the number.
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        icon.AnchorBottom = 0f;
        icon.OffsetBottom = icon.PivotOffset.Y * 2f;

        Padlock.Print(__instance.GetNode<TextureRect>("%AchievementLock"), Ivory);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRunHistoryPlayerIcon), nameof(NRunHistoryPlayerIcon.LoadRun))]
    private static void AfterPlayer(RunHistoryPlayer player, TextureRect ____icon)
    {
        CharacterModel character = SaveUtil.CharacterOrDeprecated(player.Character);
        Aspects.PutOnTile(
            ____icon,
            PortraitTile,
            Skin.Flat(character.CardPool.DeckEntryCardColor),
            Ground.Plain,
            PictureKind.Character,
            PortraitShare);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRunHistoryPlayerIcon), nameof(NRunHistoryPlayerIcon.Select))]
    private static void AfterSelect(TextureRect ____icon) => ____icon.Modulate = Colors.White;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRunHistoryPlayerIcon), nameof(NRunHistoryPlayerIcon.Deselect))]
    private static void AfterDeselect(TextureRect ____icon) => ____icon.Modulate = Asleep;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRunHistory), "LoadGoldHpAndPotionInfo")]
    private static void AfterPotions(Control ____potionHolder)
    {
        foreach (NPotionHolder holder in ____potionHolder.GetChildren().OfType<NPotionHolder>())
        {
            PrintPotion(holder);
        }
    }

    /// <summary>A place on paper is only a line. A dark one would look like something larger than a potion.</summary>
    private static StyleBoxFlat MakeEmpty()
    {
        StyleBoxFlat place = new() { BgColor = new Color("6b5f4514"), BorderColor = new Color("8d8369") };
        place.SetBorderWidthAll(2);
        place.SetCornerRadiusAll(6);
        return place;
    }

    /// <summary>Prints the place of a potion, with the potion in it.</summary>
    internal static void PrintPotion(NPotionHolder holder)
    {
        TextureRect empty = holder.GetNode<TextureRect>("%EmptyIcon");
        empty.SelfModulate = Colors.Transparent;
        Panel place = new() { Size = Vector2.One * EmptyPlace, MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddThemeStyleboxOverride("panel", Empty);
        empty.AddChild(place);
        place.Position = (holder.CustomMinimumSize - place.Size) / 2f - empty.Position;
        if (holder.Potion is not { } potion)
        {
            return;
        }
        Color color = MainColor.Of(potion.Model.LargeImage);
        Aspects.PutOnTile(potion.Image, PotionTile, color, Ground.Bands, PictureKind.Potion, PotionShare);
        PrintOutline(potion.Outline, potion.Image);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicHistory), nameof(NRelicHistory.LoadRelics))]
    private static void AfterRelics(Control ____relicsContainer)
    {
        foreach (NRelicBasicHolder holder in ____relicsContainer.GetChildren().OfType<NRelicBasicHolder>())
        {
            if (holder.IsQueuedForDeletion())
            {
                continue;
            }
            NRelic relic = holder.Relic;
            Aspects.PutOnTile(
                relic.Icon, RelicTile, MainColor.Of(relic.Model.BigIcon), Ground.Planks, PictureKind.Relic, RelicShare);
            PrintOutline(relic.Outline, relic.Icon);
        }
    }

    /// <summary>Printed like the icon, so that it shrinks with it.</summary>
    private static void PrintOutline(TextureRect outline, TextureRect icon)
    {
        outline.StretchMode = icon.StretchMode;
        outline.Material = icon.Material;
        outline.Modulate = Colors.White;
        outline.SelfModulate = Skin.Ink;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDeckHistoryEntry), nameof(NDeckHistoryEntry._Ready))]
    private static void AfterCard(NDeckHistoryEntry __instance, MegaLabel ____titleLabel, NTinyCard ____cardImage)
    {
        CardModel model = __instance.Card;
        foreach (CanvasItem part in ____cardImage.GetChildren().OfType<CanvasItem>())
        {
            part.Visible = part.Name == "Enchantment" && model.Enchantment != null;
        }
        ShaderMaterial print = new() { Shader = LedgerCard };
        print.SetShaderParameter("print_color", CardPatches.PrintColor(model.Portrait, model.Type));
        print.SetShaderParameter("paper_color", Ivory.Lerp(RarityColor(model.Rarity), 0.55f));
        print.SetShaderParameter("foot_color", Skin.Flat(model.VisualCardPool.DeckEntryCardColor));
        print.SetShaderParameter("type", model.Type switch { CardType.Skill => 0, CardType.Attack => 1, CardType.Power => 2, _ => 3 });
        ColorRect card = new()
        {
            Material = print,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = (____cardImage.Size - Vector2.One * CardSize) / 2f,
            Size = Vector2.One * CardSize,
        };
        ____cardImage.AddChild(card);
        ____cardImage.MoveChild(card, 0);
        // In vanilla the longest names end in dots.
        ____titleLabel.MinFontSize = SmallestCardName;
        Paper.PrintTitle(
            ____titleLabel, model.Enchantment != null ? Enchanted : model.CurrentUpgradeLevel > 0 ? Upgraded : Skin.Ink);
    }

    private static Color RarityColor(CardRarity rarity) => rarity switch
    {
        CardRarity.Uncommon => CatalogueTile.Uncommon,
        CardRarity.Rare => CatalogueTile.Rare,
        CardRarity.Basic or CardRarity.Common => Ivory,
        _ => CatalogueTile.Other,
    };
}
