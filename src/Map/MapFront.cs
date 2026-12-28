using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// Only the table, the sheet and the legend of the map screen are below the things on the table. Its buttons, and whatever
/// else the game or other mods add to the screen, stand in front of them.
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
internal static class MapFront
{
    private static bool _isInFront;

    [HarmonyPostfix]
    private static void AfterReady(NMapScreen __instance)
    {
        _isInFront = false;
        __instance.ChildEnteredTree += child =>
        {
            if (_isInFront)
            {
                Raise(child);
            }
        };
    }

    /// <summary>Runs every frame of a run. Windows, the deck and fades to black still cover the buttons.</summary>
    public static void Update(NGlobalUi ui)
    {
        NMapScreen map = ui.MapScreen;
        bool isInFront = map.IsOpen && ActiveScreenContext.Instance.IsCurrent(map)
            && !NGame.Instance!.Transition.InTransition && !ui.TimeoutOverlay.IsShown;
        if (isInFront == _isInFront)
        {
            return;
        }
        _isInFront = isInFront;
        foreach (Node child in map.GetChildren())
        {
            if (isInFront)
            {
                Raise(child);
            }
            else if (child is CanvasItem { ZAsRelative: false, ZIndex: Layers.Controls } part)
            {
                Layers.Return(part);
            }
        }
    }

    private static void Raise(Node child)
    {
        // Mods may have given a part a layer of its own.
        if (child is CanvasItem { ZAsRelative: true, ZIndex: 0 } part
            && part.Name.ToString() is not ("Backstop" or "TheMap" or "MapLegend"))
        {
            Layers.Put(part, Layers.Controls);
        }
    }
}
