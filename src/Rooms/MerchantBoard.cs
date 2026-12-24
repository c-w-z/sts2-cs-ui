using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The rug of the merchants in events and Blitz as a table that is tipped up towards the player. Every ware lies on a
/// place of its own, which stays empty after the ware is sold. The usual shop is a <see cref="ShopTable"/>.
/// </summary>
[HarmonyPatch]
internal static class MerchantBoard
{
    // The rug lies here on a 1920x1080 screen while it is open.
    private static readonly Vector2 RugAt = new(118f, 80f);
    private static readonly Rect2 Board = new(new Vector2(250f, 88f) - RugAt, new Vector2(1420f, 960f));

    private static readonly Vector2 HeaderAt = Board.Position + new Vector2(52f, 46f);
    private const float HeaderTile = 52f;

    // Wares are placed in rows around the middle of the board. Everything in vanilla slots is drawn at SlotScale.
    private const float WareScale = 1.1f;
    private const float SlotScale = 0.65f * WareScale;
    private const float RowMiddle = 960f - 118f;
    private const float ColumnWidth = 255f;
    private const float SmallColumnWidth = 146f;
    private const float FirstRow = 272f;
    private const float SecondRow = 668f;
    private const float SmallRowHeight = 207f;
    private const float FakeRowHeight = 246f;

    // The fake merchant only has relics, in rows like those that the controller moves through.
    private static readonly int[] FakeRows = { 2, 3, 1 };
    private const float FakeColumnWidth = 260f;
    private const float FakeScale = 1.35f;

    // The visible part of a card.
    private static readonly Vector2 CardSize = new(268f, 414f);
    private static readonly Color Night = new("09161d");
    private static readonly Color HandColor = new("2f8f9c");
    private static readonly Color RoomTint = new(0.62f, 0.76f, 0.8f);
    private static readonly Color TitleColor = new("9fdfe2");

    private static readonly Shader BoardShader = Skin.LoadShader("shop_board");
    private static readonly ShaderMaterial PlaceMaterial = new() { Shader = Skin.LoadShader("card_place") };

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory._Ready))]
    private static void BeforeReady(NMerchantInventory __instance)
    {
        // The hand is a Spine sprite, which ignores the material that other nodes use.
        __instance.GetNode("MerchantHandContainer").Set("normal_material", SmallCard.IconPrint(HandColor));
        if (ShopTable.IsOnTable(__instance))
        {
            ShopTable.ClearRug(__instance);
            return;
        }
        __instance.GetNode<ColorRect>("Backstop").Color = Night;
        TextureRect rug = __instance.GetNode<TextureRect>("%SlotsContainer");
        rug.Texture = null;
        ColorRect board = new()
        {
            Name = "CsUiBoard",
            Material = new ShaderMaterial { Shader = BoardShader },
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = Board.Position,
            Size = Board.Size,
        };
        rug.AddChild(board);
        rug.MoveChild(board, 0);
        MakeHeader(rug);

        if (__instance is NFakeMerchantInventory)
        {
            PlaceFakeRelics(rug.GetNode<Control>("%Relics"));
            return;
        }
        PlaceRow(rug.GetNodeOrNull<Control>("%CharacterCards"), new Vector2(RowMiddle, FirstRow), ColumnWidth, CardSize, 5);
        PlaceRow(
            rug.GetNodeOrNull<Control>("%ColorlessCards"),
            new Vector2(RowMiddle - ColumnWidth * 1.5f, SecondRow),
            ColumnWidth,
            CardSize,
            2);
        Vector2 small = new(RowMiddle + 100f, SecondRow - 88f);
        PlaceRow(rug.GetNodeOrNull<Control>("%Relics"), small, SmallColumnWidth, MerchantWares.SmallSize, 3);
        small.Y += SmallRowHeight;
        PlaceRow(rug.GetNodeOrNull<Control>("%Potions"), small, SmallColumnWidth, MerchantWares.SmallSize, 3);
        if (rug.GetNodeOrNull<Control>("%Potions") is { } potions)
        {
            // The price of a relic that is held up covers the potion below it.
            rug.MoveChild(potions, rug.GetNode("%Relics").GetIndex());
        }
        if (rug.GetNodeOrNull<Control>("%MerchantCardRemoval") is { } removal)
        {
            removal.Position = new Vector2(RowMiddle + 482f, SecondRow - 20f);
        }
        if (rug.GetNodeOrNull<RichTextLabel>("%BlitzSelectionText") is { } remaining)
        {
            remaining.AddThemeColorOverride("default_color", TitleColor);
            remaining.AddThemeColorOverride("font_outline_color", Skin.Ink);
        }
    }

    private static void MakeHeader(Control rug)
    {
        ColorRect tile = Aspects.MakeTile(HeaderTile);
        tile.Position = HeaderAt;
        TextureRect coin = MerchantWares.MakeCoin(HeaderTile);
        tile.AddChild(coin);
        Aspects.Print(tile, coin, MerchantWares.CoinColor, Aspects.Pattern.Circle);

        MegaLabel title = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = HeaderAt + new Vector2(HeaderTile + 14f, -4f),
            Size = new Vector2(420f, HeaderTile),
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 36,
        };
        title.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        rug.AddChild(title);
        rug.MoveChild(title, 1);
        rug.AddChild(tile);
        rug.MoveChild(tile, 1);
        ColorRect line = Paper.MakeLine(
            new Rect2(HeaderAt + new Vector2(HeaderTile, HeaderTile - 3f), new Vector2(Board.Size.X - 104f - HeaderTile, 2f)));
        line.Color = TitleColor with { A = 0.55f };
        rug.AddChild(line);
        rug.MoveChild(line, 1);
        Paper.PrintTitle(title, TitleColor);
        title.SetTextAutoSize(new LocString("static_hover_tips", "ROOM_MERCHANT.title").GetFormattedText());
    }

    /// <summary>Lays the slots of a container in a row. More slots than usual share the same width.</summary>
    private static void PlaceRow(Control? row, Vector2 middle, float columnWidth, Vector2 placeSize, int usualCount)
    {
        if (row == null)
        {
            return;
        }
        row.Position = middle;
        row.Scale = Vector2.One * WareScale;
        int count = row.GetChildCount();
        float step = columnWidth * Mathf.Min(1f, usualCount / (float)Mathf.Max(count, 1)) / WareScale;
        for (int i = 0; i < count; i++)
        {
            Vector2 at = new((i - (count - 1) / 2f) * step, 0f);
            row.GetChild<Control>(i).Position = at;
            MarkPlace(row, at, placeSize);
        }
    }

    private static void PlaceFakeRelics(Control relics)
    {
        relics.Position = new Vector2(RowMiddle, FirstRow - 20f);
        relics.Scale = Vector2.One * FakeScale;
        int index = 0;
        for (int row = 0; row < FakeRows.Length; row++)
        {
            for (int column = 0; column < FakeRows[row] && index < relics.GetChildCount(); column++)
            {
                Vector2 at = new Vector2((column - (FakeRows[row] - 1) / 2f) * FakeColumnWidth, row * FakeRowHeight) / FakeScale;
                relics.GetChild<Control>(index++).Position = at;
                MarkPlace(relics, at, MerchantWares.SmallSize);
            }
        }
    }

    // Behind the row, because vanilla finds the slots by their index.
    private static void MarkPlace(Control row, Vector2 middle, Vector2 size)
    {
        size *= SlotScale / WareScale;
        row.AddChild(new ColorRect
        {
            Name = "CsUiPlace",
            Material = PlaceMaterial,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = true,
            Position = middle - size / 2f,
            Size = size,
        });
    }

    /// <summary>The painted shop recedes behind the merchant and the characters.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantRoom), nameof(NMerchantRoom._Ready))]
    private static void AfterRoomReady(NMerchantRoom __instance)
    {
        if (__instance.GetNodeOrNull<CanvasItem>("SceneContainer/BgContainer") is { } painting)
        {
            painting.Modulate = RoomTint;
        }
    }
}

/// <summary>What the merchant says is written on a slip of paper in the header of the board.</summary>
[HarmonyPatch(typeof(NMerchantDialogue))]
internal static class MerchantWords
{
    private static readonly Vector2 SlipSize = new(430f, 78f);
    private const float SlipY = 142f;

    // Vanilla places the words anywhere between these two.
    private const float VanillaLeft = 450f;
    private const float VanillaWidth = 1000f;

    // From the middle of the screen.
    private static readonly Vector2 AcrossTable = new(420f, 48f);
    private const float Left = -60f;
    private const float Width = 470f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NMerchantDialogue._Ready))]
    private static void AfterReady(NMerchantDialogue __instance, Sprite2D ____bubble, MegaRichTextLabel ____label)
    {
        ____bubble.SelfModulate = Colors.Transparent;
        ____bubble.GetNode<CanvasItem>("Shadow").Visible = false;
        ____bubble.Position = Vector2.Zero;
        ____bubble.Rotation = 0f;
        ColorRect slip = Paper.Make();
        slip.Size = SlipSize / ____bubble.Scale;
        slip.Position = -slip.Size / 2f;
        ____bubble.AddChild(slip);

        Control text = ____label.GetParent<Control>();
        text.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        text.Size = SlipSize - new Vector2(36f, 14f);
        text.Position = -text.Size / 2f;
        ____label.OffsetTop = 0f;
        ____label.OffsetBottom = 0f;
        ____label.Modulate = Colors.White;
        Paper.PrintText(____label);
        __instance.Position = __instance.Position with { Y = SlipY };
    }

    [HarmonyPostfix]
    [HarmonyPatch("ShowRandom")]
    private static void AfterShow(NMerchantDialogue __instance)
    {
        float middle = __instance.GetViewportRect().Size.X / 2f;
        if (ShopTable.IsOnTable(__instance))
        {
            __instance.Position = new Vector2(middle, 0f) + AcrossTable;
            return;
        }
        float part = (__instance.Position.X - VanillaLeft) / VanillaWidth;
        __instance.Position = __instance.Position with { X = middle + Left + Mathf.Clamp(part, 0f, 1f) * Width };
    }
}
