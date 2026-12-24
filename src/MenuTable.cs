using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace CsUi;

/// <summary>
/// The table before the game begins. The painting behind the main menu lies on it as a print, and only the logo stays
/// in front.
/// </summary>
[HarmonyPatch]
internal static class MenuTable
{
    // Around the sheet of spire_print.gdshader and its shadow, in stage pixels from the middle of the screen.
    private static readonly Rect2 PrintArea = new(270f, -525f, 690f, 1065f);

    private static readonly Shader Print = Skin.LoadShader("spire_print");
    private static readonly ShaderMaterial Logo = new() { Shader = Skin.LoadShader("logo_print") };

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuBg), nameof(NMainMenuBg._Ready))]
    private static void LayPrint(Control ____bg, Node2D ____logo)
    {
        ____logo.Set("normal_material", Logo);

        // The painting is larger than the screen and not in its middle, but the table is.
        Control stage = new()
        {
            Name = "CsUiMenuTable",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Scale = Vector2.One / ____bg.Scale,
        };
        Vector2 screenMiddle = -new Vector2(____bg.OffsetLeft, ____bg.OffsetTop);
        stage.Position = ____bg.PivotOffset + (screenMiddle - ____bg.PivotOffset) / ____bg.Scale;

        // The table covers the painting that the print shows, so the print needs a copy of the screen from before.
        BackBufferCopy painting = new() { CopyMode = BackBufferCopy.CopyModeEnum.Viewport };
        ShaderMaterial material = new() { Shader = Print };
        material.SetShaderParameter("origin", PrintArea.Position);
        material.SetShaderParameter("size", PrintArea.Size);
        ColorRect print = new()
        {
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = PrintArea.Position,
            Size = PrintArea.Size,
        };
        ____bg.AddChild(stage);
        ____bg.MoveChild(stage, ____logo.GetParent().GetIndex());
        Backdrop.LayTable(stage);
        stage.AddChild(print);
        stage.AddChild(painting);
        stage.MoveChild(painting, 0);
    }

    /// <summary>Screens above the menu blur what is on the screen by then, not the painting.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
    private static void RenewCopy(NMainMenu __instance)
    {
        BackBufferCopy menu = new() { CopyMode = BackBufferCopy.CopyModeEnum.Viewport };
        __instance.AddChild(menu);
        __instance.MoveChild(menu, __instance.GetNode("BlurBackstop").GetIndex());
    }
}
