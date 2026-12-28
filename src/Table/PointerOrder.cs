using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace CsUi;

/// <summary>
/// Lets the pointer find what the player sees in front. Godot looks for it by the order of the tree and ignores
/// <see cref="Layers"/>, and in the tree the deck, the map and the small cards come after the rooms and most screens. So
/// they give way wherever a pill of paper is, a button of a screen that stands in front of the table, or something that
/// another mod added to the interface.
/// </summary>
[HarmonyPatch]
internal static class PointerOrder
{
    private static readonly StringName Pill = "pill";
    private static readonly HashSet<TextureRect> Pills = new();

    /// <summary>Keeps track of a pill for as long as it is in the tree.</summary>
    public static void Add(TextureRect pill)
    {
        if (pill.IsInsideTree())
        {
            Pills.Add(pill);
        }
        pill.TreeEntered += () => Pills.Add(pill);
        pill.TreeExiting += () => Pills.Remove(pill);
    }

    // Nodes get the input before Godot gives it to the control below the pointer.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NGame), nameof(NGame._Input))]
    private static void AfterInput(NGame __instance, InputEvent inputEvent)
    {
        // Not while something is dragged.
        if (inputEvent is not (InputEventMouseMotion { ButtonMask: 0 } or InputEventMouseButton { Pressed: true })
            || NRun.Instance?.GlobalUi is not { } ui)
        {
            return;
        }
        Vector2 at = ((InputEventMouse)inputEvent).Position;
        bool givesWay = FarSide.IsOnTable && IsButtonInFront(ui, at);
        if (givesWay != FarSide.GivesWay)
        {
            FarSide.GiveWay(ui, givesWay);
            // Godot has already chosen what is below the pointer, and only chooses again when it moves.
            __instance.GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
        }
    }

    private static bool IsButtonInFront(NGlobalUi ui, Vector2 at)
    {
        // The page that covers all others, if there is one. Their buttons may still be drawn.
        Control? page = ui.CapstoneContainer.InUse ? ui.CapstoneContainer : ui.MapScreen.IsOpen ? ui.MapScreen : null;
        foreach (TextureRect pill in Pills)
        {
            if (pill.IsVisibleInTree() && IsOnPill(pill, at) && (page == null || page.IsAncestorOf(pill))
                && !ui.TopBar.IsAncestorOf(pill) && IsEnabled(pill))
            {
                return true;
            }
        }
        return (page == null && HasButtonAt(ui.Overlays, at)) || (page is null or NMapScreen && HasPartOfModAt(ui, at));
    }

    private static bool HasPartOfModAt(NGlobalUi ui, Vector2 at)
    {
        for (int i = ui.GetChildCount() - 1; i >= 0; i--)
        {
            Node child = ui.GetChild(i);
            if (MapFront.IsOfMod(child) && TakesPointer(child, at))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TakesPointer(Node node, Vector2 at)
    {
        if (node is CanvasItem { Visible: false })
        {
            return false;
        }
        if (node is Control { MouseFilter: Control.MouseFilterEnum.Stop } part
            && new Rect2(Vector2.Zero, part.Size).HasPoint(part.GetGlobalTransform().AffineInverse() * at))
        {
            return true;
        }
        for (int i = node.GetChildCount() - 1; i >= 0; i--)
        {
            if (TakesPointer(node.GetChild(i), at))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsOnPill(TextureRect pill, Vector2 at)
    {
        Vector4 place = ((ShaderMaterial)pill.Material).GetShaderParameter(Pill).AsVector4();
        return new Rect2(place.X, place.Y, place.Z, place.W).HasPoint(pill.GetGlobalTransform().AffineInverse() * at);
    }

    /// <summary>Some pills are only a picture, and a click anywhere on their page does what they say.</summary>
    private static bool IsEnabled(Node pill)
    {
        for (Node? node = pill; node != null; node = node.GetParent())
        {
            if (node is NClickableControl button)
            {
                return button.IsEnabled;
            }
        }
        return true;
    }

    private static bool HasButtonAt(Node parent, Vector2 at)
    {
        for (int i = parent.GetChildCount() - 1; i >= 0; i--)
        {
            Node child = parent.GetChild(i);
            // Cards have many nodes, but their buttons are next to them.
            if (child is NCard or CanvasItem { Visible: false })
            {
                continue;
            }
            if (child is NClickableControl { IsEnabled: true } button && button.MouseFilter != Control.MouseFilterEnum.Ignore
                && new Rect2(Vector2.Zero, button.Size).HasPoint(button.GetGlobalTransform().AffineInverse() * at))
            {
                return true;
            }
            if (HasButtonAt(child, at))
            {
                return true;
            }
        }
        return false;
    }
}
