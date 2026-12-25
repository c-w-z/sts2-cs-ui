using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;

namespace CsUi;

/// <summary>
/// Moves the camera back, so that the fight takes place in the middle of the table. Vanilla spreads the creatures out to
/// fit the scale it is given.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom))]
internal static class CameraPatches
{
    /// <summary>The scale of creatures, unless an encounter has a scale of its own.</summary>
    public const float Zoom = 0.82f;

    // The row of the creatures' feet: in the coordinates of the vanilla scene and in stage pixels.
    private const float VanillaFeet = 200f;
    private const float Feet = 112f;

    private static readonly Action<NCombatRoom> AdjustCreatures = AccessTools.MethodDelegate<Action<NCombatRoom>>(
        AccessTools.Method(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio"));

    [HarmonyPrefix]
    [HarmonyPatch("PositionEnemies")]
    private static void BeforePositionEnemies(ref float scaling) => scaling *= Zoom;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCombatRoom.PositionPlayersAndPets))]
    private static void BeforePositionPlayers(ref float scaling, bool fullyCenterPlayers)
    {
        // The Kaiser Crab is the one encounter with the players in the middle, and it keeps the vanilla camera.
        if (!fullyCenterPlayers)
        {
            scaling *= Zoom;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCombatRoom._Ready))]
    private static void AfterReady(NCombatRoom __instance, ICombatRoomVisuals ____visuals)
    {
        if (____visuals.Encounter.FullyCenterPlayers)
        {
            return;
        }
        Control scene = __instance.SceneContainer;
        scene.Scale *= Zoom;
        scene.Position = scene.Position with { Y = Feet - VanillaFeet * scene.Scale.Y };
        AdjustCreatures(__instance);
        // Screen shake returns to the position it saw when it was given its target.
        NGame.Instance!.SetScreenShakeTarget(scene);
    }
}
