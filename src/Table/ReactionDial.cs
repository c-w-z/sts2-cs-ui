using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Reaction;

namespace CsUi;

/// <summary>Eight movable verbs around a brass dial. The reaction texture is also the payload sent to peers.</summary>
[HarmonyPatch]
internal static class ReactionDial
{
    private static readonly Vector2 Hub = Vector2.One * 250f;

    [HarmonyPrefix, HarmonyPatch(typeof(NReactionWheelWedge), nameof(NReactionWheelWedge._Ready))]
    private static void Place(NReactionWheelWedge __instance)
    {
        const float radius = 184f;
        Vector2 center = __instance.Size / 2f;
        // Vanilla caches absolute tween origins before the parent finishes its layout.
        __instance.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        __instance.Size = center * 2f;
        __instance.Position = Hub + (Vector2.Right * radius - center).Rotated(__instance.Rotation);
        __instance.Texture = null;
        __instance.GetNode<Control>("Shadow").Hide();

        TextureRect icon = __instance.GetNode<TextureRect>("TextureRect");
        Color color = MainColor.Of(icon.Texture);
        ColorRect verb = VerbFront.Make(center, 112f, color);
        verb.Rotation = -__instance.Rotation;
        __instance.AddChild(verb);
        __instance.MoveChild(verb, 0);
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.Size = Vector2.One * 64f;
        icon.Position = center - (icon.Size / 2f).Rotated(icon.Rotation);
        icon.Material = SmallCard.IconPrint(color, PictureKind.Icon);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NReactionWheel), nameof(NReactionWheel._Ready))]
    private static void Dial(NReactionWheel __instance, TextureRect ____marker)
    {
        __instance.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        __instance.Size = Hub * 2f;
        __instance.VisibilityChanged += () =>
        {
            if (__instance.IsVisibleInTree())
            {
                Callable.From(() => Fit(__instance)).CallDeferred();
            }
        };
        ColorRect face = new()
        {
            Material = new ShaderMaterial { Shader = Skin.LoadShader("reaction_dial") },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        __instance.AddChild(face);
        __instance.MoveChild(face, 0);
        face.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        face.OffsetLeft = face.OffsetTop = -276f;
        face.OffsetRight = face.OffsetBottom = 276f;
        ____marker.Material = SmallCard.IconPrint(PaperWidgets.Hover, PictureKind.Icon);
    }

    private static void Fit(NReactionWheel wheel)
    {
        Vector2 margin = Vector2.One * 28f * wheel.Scale;
        wheel.GlobalPosition = wheel.GlobalPosition.Clamp(margin, wheel.GetViewportRect().Size - wheel.Size * wheel.Scale - margin);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NReactionWheelWedge), nameof(NReactionWheelWedge.OnSelected))]
    private static void Light(NReactionWheelWedge __instance) => VerbFront.SetLit(__instance.GetNode<ColorRect>("CsUiVerb"), true);

    [HarmonyPostfix, HarmonyPatch(typeof(NReactionWheelWedge), nameof(NReactionWheelWedge.OnDeselected))]
    private static void Dim(NReactionWheelWedge __instance) => VerbFront.SetLit(__instance.GetNode<ColorRect>("CsUiVerb"), false);
}
