using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Nodes.TreasureRooms;

namespace CsUi;

/// <summary>The treasure room on the table of the run: a chest, and its relics in front of it.</summary>
[HarmonyPatch(typeof(NTreasureRoom))]
internal static class TreasureTable
{
    /// <summary>Where things come out of the open chest, in stage pixels from the middle of the screen.</summary>
    public static readonly Vector2 ChestMouth = new(0f, -152f);

    private static readonly Vector2 ChestPlace = new(0f, -76f);

    // The title stands in the dark behind the far edge.
    private const float BannerTop = -561f;
    private const float BannerHeight = 162f;
    private const float EmptyRow = 150f;

    private static readonly Color Night = new("09161d");
    private static readonly Color TitleColor = new("9fdfe2");

    /// <summary>The banner remembers its place when it gets ready, which is before the room.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NTreasureRoom._EnterTree))]
    private static void BeforeEnter(NTreasureRoom __instance)
    {
        NCommonBanner banner = __instance.GetNode<NCommonBanner>("%Banner");
        banner.OffsetTop = BannerTop;
        banner.OffsetBottom = BannerTop + BannerHeight;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NTreasureRoom._Ready))]
    private static void BeforeReady(NTreasureRoom __instance)
    {
        NTreasureRoom room = __instance;
        ColorRect floor = room.GetNode<ColorRect>("ColorRect");
        floor.Color = Night;
        RoomTable.Lay(room, floor.GetIndex() + 1);

        Label empty = room.GetNode<Label>("%EmptyLabel");
        PrintOnDark(empty);
        float height = empty.OffsetBottom - empty.OffsetTop;
        empty.OffsetTop = EmptyRow - height / 2f;
        empty.OffsetBottom = EmptyRow + height / 2f;
        empty.GetNode<Node2D>("%SmokePuffVfx").Position = new Vector2(empty.Size.X, height) / 2f + ChestMouth - new Vector2(0f, EmptyRow);
        PrintOnDark(room.GetNode<Label>("%FightLabel"));
        room.GetNode<ColorRect>("%FightBackstop").Color = Night with { A = 0.8f };
    }

    private static void PrintOnDark(Label label)
    {
        Paper.PrintTitle(label, TitleColor);
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        label.AddThemeConstantOverride("outline_size", 14);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NTreasureRoom._Ready))]
    private static void AfterReady(
        NTreasureRoom __instance,
        NTreasureButton ____chestButton,
        NCommonBanner ____banner,
        GpuParticles2D ____goldParticles,
        NTreasureRoomRelicCollection ____relicCollection)
    {
        NTreasureRoom room = __instance;
        TreasureChest chest = new(____chestButton);
        Vector2 laidIn = Vector2.Zero;
        float pan = 0f;
        void Update()
        {
            if (!room.IsVisibleInTree())
            {
                return;
            }
            Vector2 middle = room.Size / 2f;
            if (laidIn != room.Size || pan != TableView.Pan)
            {
                laidIn = room.Size;
                pan = TableView.Pan;
                chest.Place(ChestPlace + new Vector2(TableView.PanAt(ChestPlace.Y), 0f), middle);
                ____goldParticles.Position = middle + ChestMouth + new Vector2(TableView.PanAt(ChestMouth.Y), 0f);
                ____banner.Position = ____banner.Position with
                {
                    X = middle.X - ____banner.Size.X / 2f + TableView.PanAt(TableView.FarEdge),
                };
            }
            // Vanilla redraws the relics whenever it likes, which would take their shear away.
            for (int i = 0; i < ____relicCollection.HoldersInUse.Count; i++)
            {
                TreasureRelics.Of(____relicCollection.HoldersInUse[i])?.Place();
            }
        }
        SceneTree tree = room.GetTree();
        tree.ProcessFrame += Update;
        room.TreeExiting += () => tree.ProcessFrame -= Update;
        Update();
    }
}
