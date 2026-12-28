using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// What is in front of what during a run, from the back to the front. Things on the table are spread over many vanilla
/// containers, whose order was made for a bar at the top of the screen, so everything that lies on the table or is taken
/// from it is put on one of these layers, whatever its parent is. Within a layer the order of the tree counts.
/// Vanilla draws the creatures of a fight on the layer of the table.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom._Ready))]
internal static class Layers
{
    /// <summary>The table, the creatures and rooms, and everything that lies there.</summary>
    public const int Table = -10;

    /// <summary>The windows of verbs, with the cards and the energy in them.</summary>
    public const int Windows = -9;

    /// <summary>The effects of a fight, with numbers and the names of powers, and hands that reach over the table.</summary>
    public const int Effects = -8;

    /// <summary>The hand, the map, and all screens and windows of the game.</summary>
    public const int Screens = 0;

    /// <summary>The buttons of the map, in front of what lies on the table then: <see cref="MapFront"/>.</summary>
    public const int Controls = 1;

    /// <summary>Cards on their way into a pile.</summary>
    public const int Falling = Controls;

    /// <summary>What the player holds up.</summary>
    public const int Held = 2;

    /// <summary>Hover tips, and what the player just got.</summary>
    public const int Tips = 3;

    /// <summary>Where small cards lie now. The map is a screen that lies on the table, so they lie in front of it.</summary>
    public static int Lying { get; set; } = Screens;

    public static void Put(CanvasItem item, int layer)
    {
        if (item.ZAsRelative || item.ZIndex != layer)
        {
            (item.ZAsRelative, item.ZIndex) = (false, layer);
        }
    }

    /// <summary>Puts something back in front of its parent, as in vanilla.</summary>
    public static void Return(CanvasItem item)
    {
        if (!item.ZAsRelative || item.ZIndex != 0)
        {
            (item.ZAsRelative, item.ZIndex) = (true, 0);
        }
    }

    [HarmonyPostfix]
    private static void AfterCombatRoom(NCombatRoom __instance)
    {
        Put(__instance.CombatVfxContainer, Effects);
        Put(__instance.Ui.PlayContainer, Windows);
    }
}
