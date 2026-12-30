using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace CsUi;

/// <summary>Drawings lie on the sheet. The pen draws where the pointer touches it.</summary>
[HarmonyPatch]
internal static class MapInk
{
    private static readonly Shader Ink = Skin.LoadShader("map_drawing");

    [HarmonyPatch]
    private static class Pen
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(NMapDrawings), nameof(NMapDrawings.BeginLineLocal)),
            AccessTools.Method(typeof(NMapDrawings), nameof(NMapDrawings.UpdateCurrentLinePositionLocal)),
        ];

        private static void Prefix(NMapDrawings __instance, ref Vector2 position)
        {
            Transform2D sheet = __instance.GetGlobalTransform();
            position = sheet.AffineInverse() * MapTable.ToFlat(sheet * position, __instance.GetViewportRect().Size);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings._Ready))]
    private static void AfterReady(NMapDrawings __instance) => __instance.ChildEnteredTree += player =>
    {
        TextureRect drawing = player.GetNode<TextureRect>("DrawViewportTextureRect");
        ShaderMaterial material = new() { Shader = Ink };
        void Fit()
        {
            drawing.Material = MapTable.IsLying ? material : null;
            material.SetShaderParameter("size", drawing.Size);
            material.SetShaderParameter("view", drawing.GetViewportRect().Size);
        }
        drawing.Resized += Fit;
        drawing.Ready += Fit;
        // The map may have changed since it was last open.
        drawing.VisibilityChanged += Fit;
    };
}
