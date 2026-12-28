using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game.PeerInput;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;

namespace CsUi;

/// <summary>
/// The hands with which several players point at the relics of a chest. The tip of the finger is where the pointer is, and
/// everyone sees it on the same relic, although the relics lie somewhere else without this mod.
/// </summary>
[HarmonyPatch(typeof(NHandImage), nameof(NHandImage._Ready))]
internal static class TreasureHands
{
    // Below the topmost pixel of the finger, in stage pixels.
    private const float TipDepth = 10f;

    // Texture path to how far the tip is from where vanilla expects it.
    private static readonly Dictionary<string, Vector2> Shifts = new();

    /// <summary>Moves the whole picture, so that the poses of a fight and the relic in the hand still fit together.</summary>
    [HarmonyPostfix]
    private static void AfterReady(TextureRect ____textureRect, Marker2D ____grabMarker, ref Vector2 ____originalPosition)
    {
        if (____textureRect.Texture is not { } texture)
        {
            return;
        }
        if (!Shifts.TryGetValue(texture.ResourcePath, out Vector2 shift))
        {
            Shifts[texture.ResourcePath] = shift = ShiftFor(texture, ____textureRect);
        }
        ____textureRect.Position += shift;
        ____textureRect.PivotOffset -= shift;
        ____grabMarker.Position += shift;
        ____originalPosition += shift;
    }

    private static Vector2 ShiftFor(Texture2D texture, TextureRect rect)
    {
        if (texture.GetImage() is not { } image || (image.IsCompressed() && image.Decompress() != Error.Ok))
        {
            return Vector2.Zero;
        }
        // The picture is fitted into the middle of the control.
        Vector2 size = image.GetSize();
        float scale = Mathf.Min(rect.Size.X / size.X, rect.Size.Y / size.Y);
        for (int y = 0; y < image.GetHeight(); y++)
        {
            if (MiddleOf(image, y) == null)
            {
                continue;
            }
            int row = Mathf.Min(y + (int)(TipDepth / scale), image.GetHeight() - 1);
            Vector2 tip = new(MiddleOf(image, row) ?? size.X / 2f, row);
            return -(rect.Position + (rect.Size - size * scale) / 2f + tip * scale);
        }
        return Vector2.Zero;
    }

    /// <summary>The middle of what is drawn in a row of a picture.</summary>
    private static float? MiddleOf(Image image, int row)
    {
        int first = -1;
        int last = -1;
        for (int x = 0; x < image.GetWidth(); x++)
        {
            if (image.GetPixel(x, row).A > 0.5f)
            {
                first = first < 0 ? x : first;
                last = x;
            }
        }
        return first < 0 ? null : (first + last) / 2f;
    }
}

/// <summary>Translates what players point at between the places of the relics here and those in vanilla.</summary>
[HarmonyPatch]
internal static class TreasurePointing
{
    // Farther away from all relics than this, positions stay as they are.
    private const float Reach = 350f;

    // Half of what the pointer finds around a relic in vanilla.
    private const float VanillaHalf = 68f;

    private static Vector2 _mouse;
    private static Vector2 _mouseSent;
    private static Vector2 _focus;
    private static Vector2 _focusSent;

    private static bool IsPointing(PeerInputSynchronizer inputs, ulong player) =>
        inputs.GetScreenType(player) == NetScreenType.SharedRelicPicking;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PeerInputSynchronizer), nameof(PeerInputSynchronizer.SyncLocalMousePos))]
    private static void BeforeMouse(PeerInputSynchronizer __instance, ref Vector2 mouseScreenPos, Control? rootControl) =>
        Send(__instance, ref mouseScreenPos, rootControl, ref _mouse, ref _mouseSent);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PeerInputSynchronizer), nameof(PeerInputSynchronizer.SyncLocalControllerFocus))]
    private static void BeforeFocus(PeerInputSynchronizer __instance, ref Vector2 focusPosition, Control? rootControl) =>
        Send(__instance, ref focusPosition, rootControl, ref _focus, ref _focusSent);

    private static void Send(
        PeerInputSynchronizer inputs, ref Vector2 position, Control? root, ref Vector2 own, ref Vector2 sent)
    {
        if (root == null || !IsPointing(inputs, inputs.NetService.NetId))
        {
            return;
        }
        own = position;
        position = sent = Translate(position, root.Size / 2f, isSent: true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PeerInputSynchronizer), nameof(PeerInputSynchronizer.GetControlSpaceFocusPosition))]
    private static void AfterReceive(
        PeerInputSynchronizer __instance, ulong playerId, Control? rootControl, ref Vector2 __result)
    {
        if (rootControl == null || !IsPointing(__instance, playerId))
        {
            return;
        }
        if (playerId == __instance.NetService.NetId)
        {
            // The own hand is exactly where the pointer is.
            __result = __result.DistanceSquaredTo(_mouseSent) < 1f ? _mouse
                : __result.DistanceSquaredTo(_focusSent) < 1f ? _focus
                : __result;
            return;
        }
        __result = Translate(__result, rootControl.Size / 2f, isSent: false);
    }

    private static Vector2 Translate(Vector2 position, Vector2 middle, bool isSent)
    {
        Vector2 stage = position - middle;
        // On a relic, it is the same point of the same relic. Vanilla may have them in another order, so elsewhere every
        // relic pulls the position to its own place, the nearest one by far the most.
        float total = 1f / (Reach * Reach * Reach * Reach);
        Vector2 sum = stage * total;
        foreach (TreasureRelic relic in TreasureRelics.InUse)
        {
            (Vector2 from, Vector2 to) = isSent ? (relic.Middle, relic.VanillaMiddle) : (relic.VanillaMiddle, relic.Middle);
            Vector2 offset = stage - from;
            Vector2 half = relic.Touch / 2f;
            Vector2 moved = to + (isSent ? offset * VanillaHalf / half : offset * half / VanillaHalf);
            Vector2 area = isSent ? half : Vector2.One * VanillaHalf;
            if (Mathf.Abs(offset.X) <= area.X && Mathf.Abs(offset.Y) <= area.Y)
            {
                return moved + middle;
            }
            float distance = Mathf.Max(offset.LengthSquared(), 1f);
            float weight = 1f / (distance * distance);
            total += weight;
            sum += moved * weight;
        }
        return sum / total + middle;
    }
}
