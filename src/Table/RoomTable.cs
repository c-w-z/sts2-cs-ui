using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace CsUi;

/// <summary>The table of the run in rooms without a fight. It is the same one as in fights and below the map.</summary>
internal static class RoomTable
{
    private static Control? _room;

    /// <summary>Whether the player is in a room with a table, even if another screen covers it.</summary>
    public static bool IsBehind => GodotObject.IsInstanceValid(_room) && _room!.IsInsideTree();

    /// <summary>Whether the table of a room is on the screen, and nothing in front of it.</summary>
    public static bool IsShown
    {
        get
        {
            if (!IsBehind)
            {
                return false;
            }
            IScreenContext? screen = ActiveScreenContext.Instance.GetCurrentScreen();
            NMerchantInventory? shop = _room switch
            {
                NMerchantRoom room => room.Inventory,
                NFakeMerchant room => room.Inventory,
                _ => null,
            };
            return screen != null && (screen == _room || screen == shop);
        }
    }

    /// <summary>Lays the table in front of everything that comes before an index in a room that fills the screen.</summary>
    public static void Lay(Control room, int index)
    {
        LayIn(room, index);
        Layers.Put(room, Layers.Table);
        // Events have their options instead.
        if (room.GetNodeOrNull<NProceedButton>("%ProceedButton") is { } proceed)
        {
            Layers.Put(proceed, Layers.Buttons);
        }
        _room = room;
    }

    /// <summary>The same without making it the table of a room.</summary>
    public static ShaderMaterial LayIn(Control parent, int index)
    {
        ColorRect table = Backdrop.LayTable(parent, index);
        ShaderMaterial material = (ShaderMaterial)table.Material;
        Backdrop.Widen(material);
        // The strip behind the far edge belongs to the room.
        Control surface = new() { Name = "CsUiSurface" };
        TablePan.Listen(surface);
        parent.AddChild(surface);
        parent.MoveChild(surface, index + 1);
        surface.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        surface.AnchorTop = 0.5f;
        surface.OffsetTop = TableView.FarEdge;
        return material;
    }
}
