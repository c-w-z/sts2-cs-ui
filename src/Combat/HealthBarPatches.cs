using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Redraws the health bar as a groove cut into stone with a flat strip of color in it. The vanilla nodes stay, so damage,
/// poison and doom previews keep working.
/// </summary>
[HarmonyPatch(typeof(NHealthBar))]
internal static class HealthBarPatches
{
    public const float BarHeight = 22f;

    private const int BlockMargin = 4;

    private static readonly Color VanillaRed = new("F1373E");
    private static readonly Color VanillaBlue = new("3B6FA3");
    public static readonly Color Coral = new("e5484f");
    public static readonly Color Steel = new("2f93b8");

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NHealthBar._Ready))]
    private static void BeforeReady(NHealthBar __instance)
    {
        Control bar = __instance.GetNode<Control>("%HpBarContainer");
        bar.Size = bar.Size with { Y = BarHeight };
        NinePatchRect groove = bar.GetNode<NinePatchRect>("HpBackground");
        groove.Modulate = Colors.White;
        SetTexture(groove, Skin.BarGroove);
        SetTexture(__instance.GetNode<NinePatchRect>("%BlockOutline"), Skin.BarOutline);
        SetTexture(__instance.GetNode<NinePatchRect>("%Mask"), Skin.BarMask);
        foreach (string strip in new[] { "%HpMiddleground", "%PoisonForeground", "%HpForeground", "%DoomForeground" })
        {
            SetTexture(__instance.GetNode<NinePatchRect>(strip), Skin.BarStrip);
        }

        Label number = __instance.GetNode<Label>("%HpLabel");
        number.AddThemeFontSizeOverride("font_size", 23);
        number.AddThemeConstantOverride("outline_size", 9);
        number.AddThemeColorOverride("font_shadow_color", Colors.Transparent);

        TextureRect shield = __instance.GetNode<TextureRect>("%BlockContainer/BlockIcon");
        shield.Texture = Skin.BlankSquare;
        shield.Material = Skin.BlockBadge;
        // Vanilla centers the shield on a slightly thinner bar.
        __instance.GetNode<Control>("%BlockContainer").Position += new Vector2(0f, (BarHeight - 16f) / 2f + BlockMargin / 2f);
    }

    // Before other mods, so that the colors that they choose stay.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.High)]
    [HarmonyPatch(nameof(NHealthBar.RefreshValues))]
    private static void AfterRefreshValues(Control ____hpForeground, MegaLabel ____hpLabel)
    {
        Color color = ____hpForeground.SelfModulate;
        if (color.IsEqualApprox(VanillaRed))
        {
            ____hpForeground.SelfModulate = Coral;
        }
        else if (color.IsEqualApprox(VanillaBlue))
        {
            ____hpForeground.SelfModulate = Steel;
        }
        ____hpLabel.AddThemeColorOverride("font_outline_color", Skin.Ink);
    }

    private static void SetTexture(NinePatchRect rect, Texture2D texture)
    {
        rect.Texture = texture;
        rect.PatchMarginLeft = Skin.BarPatchMargin;
        rect.PatchMarginRight = Skin.BarPatchMargin;
        rect.PatchMarginTop = Skin.BarPatchMargin;
        rect.PatchMarginBottom = Skin.BarPatchMargin;
    }
}
