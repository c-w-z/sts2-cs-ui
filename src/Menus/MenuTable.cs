using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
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

    // In the lower left corner of the table, away from the menu.
    private static readonly Rect2 LogoArea = new(-900f, 352f, 150f, 106.5f);
    private static readonly Rect2 NoticeArea = new(-900f, 466f, 420f, 50f);
    private static readonly Color StampInk = new("7fb4b6");

    private static readonly Shader Print = Skin.LoadShader("spire_print");
    private static readonly ShaderMaterial Stamp = new() { Shader = Skin.LoadShader("logo_stamp") };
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
        };
        Vector2 screenMiddle = -new Vector2(____bg.OffsetLeft, ____bg.OffsetTop);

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
        Control licence = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        stage.AddChild(licence);
        StampLicence(licence);

        // The painting zooms in on narrow screens. Its frame and the licence must still fit on the table.
        Control bg = ____bg;
        void Fit()
        {
            stage.Scale = Vector2.One / bg.Scale;
            stage.Position = bg.PivotOffset + (screenMiddle - bg.PivotOffset) / bg.Scale;
            float half = stage.GetViewportRect().Size.X / 2f;
            float scale = Mathf.Min(1f, half / PrintArea.End.X);
            print.Scale = Vector2.One * scale;
            print.Position = PrintArea.Position * scale;
            licence.Position = new Vector2(Mathf.Max(0f, 32f - half - LogoArea.Position.X), 0f);
        }
        Viewport viewport = stage.GetViewport();
        viewport.SizeChanged += Fit;
        stage.TreeExiting += () => viewport.SizeChanged -= Fit;
        Fit();
    }

    /// <summary>The licence of the pictures in <see cref="LicensedArt"/> asks for this logo and for this notice.</summary>
    private static void StampLicence(Control stage)
    {
        Stamp.SetShaderParameter("ink", StampInk);
        stage.AddChild(new TextureRect
        {
            Texture = LicensedArt.Logo,
            Material = Stamp,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = LogoArea.Position,
            Size = LogoArea.Size,
        });
        bool isChinese = LocManager.Instance.Language.StartsWith("zh", StringComparison.Ordinal);
        Label notice = new()
        {
            Text = isChinese
                ? "非官方同人作品，与 Weather Factory Ltd 无关\n依 Sixth History Community Licence 发布"
                : "Unofficial fan work, not affiliated with Weather Factory Ltd.\nPublished under the Sixth History Community Licence.",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = NoticeArea.Position,
            Size = NoticeArea.Size,
        };
        notice.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        Paper.PrintTitle(notice, StampInk);
        notice.AddThemeFontSizeOverride("font_size", 16);
        stage.AddChild(notice);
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
