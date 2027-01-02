using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// Only the table, the sheet and the legend of the map screen are below the things on the table, and what other mods put
/// behind the sheet. The buttons, and whatever else the game or other mods add to the screen, stand in front of them. So does what other mods add next to it, like
/// lists of the players.
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
internal static class MapFront
{
    private static bool _isInFront;

    /// <summary>Where the settings and the list of the players are now.</summary>
    public static int Buttons => _isInFront ? Layers.Controls : Layers.Lying == Layers.Table ? Layers.Buttons : Layers.Screens;

    [HarmonyPostfix]
    private static void AfterReady(NMapScreen __instance)
    {
        _isInFront = false;
        // Mods only move a new part to its place after they have added it.
        __instance.ChildEnteredTree += child => Callable.From(() =>
        {
            if (_isInFront && GodotObject.IsInstanceValid(child) && child.IsInsideTree())
            {
                Raise(child);
            }
        }).CallDeferred();
        __instance.GetParent().ChildEnteredTree += child =>
        {
            if (_isInFront && IsOfMod(child))
            {
                Raise(child);
            }
        };
    }

    /// <summary>Whether another mod added this to the interface of a run. Vanilla only adds effects of its own classes.</summary>
    public static bool IsOfMod(Node child) =>
        child.Owner == null && child.GetType().Assembly != typeof(NGlobalUi).Assembly
        && !child.Name.ToString().StartsWith("CsUi", StringComparison.Ordinal)
        // The relics lie on the table, whatever they are in.
        && !(child.GetParent() is NGlobalUi ui && child.IsAncestorOf(ui.RelicInventory));

    /// <summary>Runs every frame of a run. Windows, the deck and relics that are spread out still cover the buttons.</summary>
    public static void Update(NGlobalUi ui)
    {
        NMapScreen map = ui.MapScreen;
        bool isInFront = map.IsOpen && ActiveScreenContext.Instance.IsCurrent(map)
            && !ui.TimeoutOverlay.IsShown && RelicCards.Pile is not { IsShading: true };
        if (isInFront == _isInFront)
        {
            return;
        }
        _isInFront = isInFront;
        foreach (Node child in map.GetChildren())
        {
            Move(child);
        }
        foreach (Node child in ui.GetChildren())
        {
            if (IsOfMod(child))
            {
                Move(child);
            }
        }
    }

    private static void Move(Node child)
    {
        if (_isInFront)
        {
            Raise(child);
        }
        else if (child is CanvasItem { ZAsRelative: false, ZIndex: Layers.Controls } part)
        {
            Layers.Return(part);
        }
    }

    private static bool IsBehindSheet(Node child) =>
        child.GetParent() is NMapScreen map && child.GetIndex() <= map.GetNode("TheMap").GetIndex();

    private static void Raise(Node child)
    {
        // Mods may have given a part a layer of its own.
        if (child is CanvasItem { ZAsRelative: true, ZIndex: 0 } part
            && part.Name != "MapLegend" && !IsBehindSheet(part))
        {
            Layers.Put(part, Layers.Controls);
        }
    }
}
