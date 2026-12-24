using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace CsUi;

/// <summary>The hollow base leaves the current place legible through the player's ink.</summary>
[HarmonyPatch]
internal sealed class MapPawn
{
    private static readonly Shader Print = Skin.LoadShader("map_pawn");
    private readonly ShaderMaterial _ink = new() { Shader = Print };
    private readonly NMapMarker _marker;
    private Vector2 _view;

    public MapPawn(NMapMarker marker)
    {
        _marker = marker;
        marker.Material = _ink;
        marker.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        marker.StretchMode = TextureRect.StretchModeEnum.Scale;
    }

    // Blitz uses a separate marker on the bar, not on the sheet.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.Initialize))]
    private static void Paint(NMapMarker __instance, Player player)
    {
        if (__instance.Material is ShaderMaterial ink && ink.Shader == Print)
        {
            __instance.Texture = Skin.BlankSquare;
            ink.SetShaderParameter("paint", Skin.Flat(player.Character.CardPool.DeckEntryCardColor));
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint))]
    private static void Center(NMapMarker __instance, Control node, ref Vector2 ____posOffset)
    {
        if (__instance.Material is not ShaderMaterial ink || ink.Shader != Print)
        {
            return;
        }
        float radius = node switch { NBossMapPoint => 180f, NAncientMapPoint => 90f, _ => 51f };
        float extent = radius + 70f;
        ink.SetShaderParameter("radius", radius);
        ink.SetShaderParameter("extent", extent);
        __instance.Size = Vector2.One * (2f * extent);
        __instance.PivotOffset = Vector2.One * extent;
        ____posOffset = node.PivotOffset - new Vector2(node.Size.X / 2f, 0f) - __instance.PivotOffset;
    }

    // Only move the drawing. Vanilla still tweens the marker in flat map coordinates.
    public void Lay(Vector2 middle, float unit, Vector2 view)
    {
        if (_view != view)
        {
            _view = view;
            _ink.SetShaderParameter("view", view);
        }
        Vector2 scale = TableView.Lying(unit, middle.Y - view.Y / 2f) * _marker.Scale;
        Vector2 origin = middle - _marker.GetParent<Control>().GlobalPosition - scale * _marker.PivotOffset;
        RenderingServer.CanvasItemSetTransform(_marker.GetCanvasItem(), new Transform2D(0f, scale, 0f, origin));
    }
}
