using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The title at the start of an act, in pale ink on a dark band. Its fades stay vanilla.</summary>
[HarmonyPatch(typeof(NActBanner), nameof(NActBanner._Ready))]
internal static class ActTitle
{
    private static readonly Color NameColor = new("f1ecd9");
    private static readonly Color NumberColor = new("9fdfe2");

    private static readonly ShaderMaterial Band = new() { Shader = Skin.LoadShader("act_title") };

    private static void Prefix(NActBanner __instance)
    {
        __instance.GetNode<CanvasItem>("%Banner").Material = Band;
        Paper.PrintTitle(__instance.GetNode<Label>("ActNumber"), NumberColor);
        MegaLabel name = __instance.GetNode<MegaLabel>("ActName");
        Paper.PrintTitle(name, NameColor);
        // Smaller and lower than in vanilla: fallback fonts for other scripts are taller and would touch the number.
        name.MaxFontSize = 92;
        name.OffsetTop = -72f;
        name.OffsetBottom = 120f;
    }
}
