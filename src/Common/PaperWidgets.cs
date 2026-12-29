using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace CsUi;

/// <summary>What the small widgets of all screens are made of. All of them work on dark panels and on paper.</summary>
internal static class PaperWidgets
{
    public static readonly StringName Lit = "lit";
    public static readonly StringName V = "v";
    public static readonly Color Hover = new("8fd3d3");

    private static readonly Shader TickTile = Skin.LoadShader("tick_tile");
    private static readonly Shader Rail = Skin.LoadShader("bronze_rail");
    private static readonly Shader Bead = Skin.LoadShader("light_bead");
    private static readonly Shader Handle = Skin.LoadShader("scroll_handle");
    private static readonly Shader Arrow = Skin.LoadShader("paper_arrow");

    private static readonly Texture2D BlankGray = MakeGray();

    /// <summary>The black slot in which a value stands.</summary>
    public static readonly StyleBoxFlat Slot = MakeSlot();

    public static ShaderMaterial MakeRail(float marks, float reach, Color? paint = null)
    {
        ShaderMaterial material = new() { Shader = Rail };
        material.SetShaderParameter("marks", marks);
        material.SetShaderParameter("reach", reach);
        if (paint is { } color)
        {
            material.SetShaderParameter("paint", new Vector3(color.R, color.G, color.B));
        }
        return material;
    }

    public static ShaderMaterial MakeBead() => MakeLit(Bead);

    public static ShaderMaterial MakeHandle(Vector2 slip)
    {
        ShaderMaterial material = MakeLit(Handle);
        material.SetShaderParameter("slip", slip);
        return material;
    }

    /// <summary>An ink arrow to the left, on a round paper button if it has a disc.</summary>
    public static ShaderMaterial MakeArrow(bool hasDisc) => MakeAnimated(Arrow, "disc", hasDisc ? 1f : 0f);

    /// <summary>A pill for a node that is not an image. Keep its place up to date with <see cref="PlacePill"/>.</summary>
    public static ShaderMaterial MakePill() => MakeAnimated(Skin.PaperButton, "glow", 0f);

    public static void PlacePill(ShaderMaterial material, Rect2 pill) =>
        material.SetShaderParameter("pill", new Vector4(pill.Position.X, pill.Position.Y, pill.Size.X, pill.Size.Y));

    /// <summary>Makes an image a blank carrier for a shader.</summary>
    public static void Blank(TextureRect image)
    {
        image.Texture = Skin.BlankSquare;
        image.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        image.StretchMode = TextureRect.StretchModeEnum.Scale;
    }

    public static void PrintTickbox(Control visuals, TextureRect ticked, TextureRect notTicked)
    {
        visuals.Material = MakeAnimated(TickTile, V, 1f);
        Blank(ticked);
        Blank(notTicked);
        notTicked.Texture = BlankGray;
        ticked.Material = null;
        notTicked.Material = null;
        ticked.UseParentMaterial = true;
        notTicked.UseParentMaterial = true;
    }

    /// <summary>A value in a black slot.</summary>
    public static void PrintValue(Label label)
    {
        Paper.PrintTitle(label, Aspects.NumberColor);
        label.Modulate = label.Modulate with { R = 1f, G = 1f, B = 1f };
    }

    // Vanilla reads "v" before it tweens it, and a parameter that was never set reads as null.
    private static ShaderMaterial MakeAnimated(Shader shader, StringName parameter, float value)
    {
        ShaderMaterial material = new() { Shader = shader };
        material.SetShaderParameter(V, 1f);
        material.SetShaderParameter(parameter, value);
        return material;
    }

    private static ShaderMaterial MakeLit(Shader shader)
    {
        ShaderMaterial material = new() { Shader = shader };
        material.SetShaderParameter(Lit, 0f);
        return material;
    }

    private static StyleBoxFlat MakeSlot()
    {
        StyleBoxFlat slot = new()
        {
            BgColor = new Color("04080c"),
            BorderColor = new Color("4d8f97"),
            ShadowColor = new Color(0.72f, 0.96f, 0.98f, 0.12f),
            ShadowSize = 5,
        };
        slot.SetBorderWidthAll(2);
        slot.SetCornerRadiusAll(6);
        return slot;
    }

    private static ImageTexture MakeGray()
    {
        using Image image = Image.CreateEmpty(16, 16, false, Image.Format.L8);
        image.Fill(new Color(0.5f, 0.5f, 0.5f));
        return ImageTexture.CreateFromImage(image);
    }
}

/// <summary>Tickboxes as slots for an aspect tile.</summary>
[HarmonyPatch(typeof(NTickbox), "ConnectSignals")]
internal static class TickboxPatch
{
    [HarmonyPrefix]
    private static void BeforeConnect(NTickbox __instance)
    {
        // Other mods and some screens bring their own images.
        if (__instance.GetNodeOrNull<Control>("%TickboxVisuals") is { } visuals
            && visuals.SceneFilePath == "res://scenes/ui/tickbox.tscn")
        {
            PaperWidgets.PrintTickbox(visuals, visuals.GetNode<TextureRect>("Ticked"), visuals.GetNode<TextureRect>("NotTicked"));
        }
    }
}

/// <summary>Sliders as a bronze ruler with a bead of light, and light on the part that the bead has passed.</summary>
[HarmonyPatch(typeof(NSlider), nameof(NSlider._Ready))]
internal static class SliderPatch
{
    private const float PassedHeight = 2f;

    [HarmonyPostfix]
    private static void AfterReady(NSlider __instance, Control ____handle)
    {
        if (__instance.GetNodeOrNull<CanvasItem>("SlideAreaBorder") is not { } border
            || __instance.GetNodeOrNull<CanvasItem>("SlideAreaFill") is not { } fill
            || ____handle.GetNodeOrNull<TextureRect>("Image") is not { } image)
        {
            return;
        }
        border.Visible = false;
        fill.Visible = false;

        ColorRect rail = MakeRail(PaperWidgets.MakeRail(10f, 0f));
        rail.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide);
        rail.OffsetTop = -4f;
        rail.OffsetBottom = 4f;
        __instance.AddChild(rail);
        __instance.MoveChild(rail, 0);
        ColorRect passed = MakeRail(PaperWidgets.MakeRail(0f, 0f, new Color("b7f5fa")));
        __instance.AddChild(passed);
        __instance.MoveChild(passed, 1);

        ShaderMaterial bead = PaperWidgets.MakeBead();
        PaperWidgets.Blank(image);
        image.Material = bead;
        image.Scale = Vector2.One;
        image.OffsetLeft = -32f;
        image.OffsetTop = -32f;
        image.OffsetRight = 32f;
        image.OffsetBottom = 32f;

        ____handle.ItemRectChanged += Follow;
        Follow();
        __instance.MouseEntered += () => bead.SetShaderParameter(PaperWidgets.Lit, 1f);
        __instance.MouseExited += () => bead.SetShaderParameter(PaperWidgets.Lit, 0f);

        void Follow()
        {
            float reach = ____handle.Position.X + ____handle.Size.X / 2f;
            passed.Position = new Vector2(0f, __instance.Size.Y / 2f - 1f);
            passed.Size = new Vector2(Mathf.Max(reach, PassedHeight), PassedHeight);
        }
    }

    private static ColorRect MakeRail(ShaderMaterial material) => new()
    {
        Name = "CsUiRail",
        Material = material,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };
}

/// <summary>Scrollbars as a thin bronze line with a slip of paper on it.</summary>
[HarmonyPatch(typeof(NScrollbar), nameof(NScrollbar._Ready))]
internal static class ScrollbarPatch
{
    private static readonly Vector2 Slip = new(12f, 33f);

    [HarmonyPostfix]
    private static void AfterReady(NScrollbar __instance, Control ____handle)
    {
        if (____handle is not NScrollbarTrain train
            || __instance.GetNodeOrNull<TextureRect>("TrackBody") is not { } body
            || __instance.GetNodeOrNull<CanvasItem>("TrackTop") is not { } top
            || __instance.GetNodeOrNull<CanvasItem>("TrackBot") is not { } bottom)
        {
            return;
        }
        top.Visible = false;
        bottom.Visible = false;
        PaperWidgets.Blank(body);
        body.Modulate = Colors.White;
        body.Material = PaperWidgets.MakeRail(0f, Slip.Y + 4f);

        ShaderMaterial slip = PaperWidgets.MakeHandle(Slip);
        PaperWidgets.Blank(train);
        train.Material = slip;
        train.MouseEntered += () => slip.SetShaderParameter(PaperWidgets.Lit, 1f);
        train.MouseExited += () => slip.SetShaderParameter(PaperWidgets.Lit, 0f);
    }
}

/// <summary>Paginators as a black slot for the value between two round paper buttons.</summary>
[HarmonyPatch]
internal static class PaginatorPatches
{
    private const float SlotHeight = 46f;
    private const float ArrowDrop = 3f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPaginator), "ConnectSignals")]
    private static void AfterConnect(MegaLabel ____label, MegaLabel ____vfxLabel)
    {
        PaperWidgets.PrintValue(____label);
        PaperWidgets.PrintValue(____vfxLabel);

        Control window = ____label.GetParent<Control>();
        Panel slot = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        slot.AddThemeStyleboxOverride("panel", PaperWidgets.Slot);
        window.AddChild(slot);
        window.MoveChild(slot, 0);
        slot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide);
        slot.OffsetLeft = 5f;
        slot.OffsetRight = -5f;
        slot.OffsetTop = -SlotHeight / 2f;
        slot.OffsetBottom = SlotHeight / 2f;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsPaginatorArrow), nameof(NSettingsPaginatorArrow._Ready))]
    private static void BeforeArrow(NSettingsPaginatorArrow __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Image");
        PaperWidgets.Blank(image);
        image.Material = null;
        image.UseParentMaterial = true;
        // The vanilla arrows have a shadow below them and stand a little too high without it.
        image.OffsetTop += ArrowDrop;
        image.OffsetBottom += ArrowDrop;
        __instance.Material = PaperWidgets.MakeArrow(hasDisc: true);
    }
}

/// <summary>Dropdowns as a paper pill that unrolls a sheet of paper.</summary>
[HarmonyPatch]
internal static class DropdownPatches
{
    private const float Inset = 5f;
    private const float WornEdge = 3f;
    private static readonly Color Cream = new("fff6e2");

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDropdown), "ConnectSignals")]
    private static void AfterConnect(
        NDropdown __instance, Control ____currentOptionHighlight, MegaLabel ____currentOptionLabel, Control ____dropdownContainer)
    {
        ShaderMaterial pill = PaperWidgets.MakePill();
        // The highlight is a colored rectangle on some screens and a panel on others.
        ColorRect paper = new() { Material = pill, MouseFilter = Control.MouseFilterEnum.Ignore };
        ____currentOptionHighlight.SelfModulate = Colors.Transparent;
        ____currentOptionHighlight.Modulate = Colors.White;
        ____currentOptionHighlight.AddChild(paper);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        paper.Resized += Place;
        Place();
        Paper.PrintTitle(____currentOptionLabel, Skin.Ink);
        ____currentOptionLabel.Modulate = Colors.White;
        if (__instance.GetNodeOrNull<TextureRect>("%Arrow") is { } arrow)
        {
            PaperWidgets.Blank(arrow);
            arrow.Material = PaperWidgets.MakeArrow(hasDisc: false);
        }
        if (____dropdownContainer.GetNodeOrNull<ColorRect>("ColorRect") is { } sheet)
        {
            sheet.Color = Colors.White;
            sheet.Material = Paper.Make().Material;
        }
        __instance.Connect(NClickableControl.SignalName.Focused, Callable.From<NClickableControl>(_ => pill.SetShaderParameter(PaperWidgets.V, 1.4f)));
        __instance.Connect(NClickableControl.SignalName.Unfocused, Callable.From<NClickableControl>(_ => pill.SetShaderParameter(PaperWidgets.V, 1f)));

        void Place() => PaperWidgets.PlacePill(pill, new Rect2(Vector2.Zero, paper.Size).GrowIndividual(0f, -Inset, 0f, -Inset));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDropdownItem), nameof(NDropdownItem._Ready))]
    private static void AfterItem(ColorRect ____highlight, MegaLabel? ____label, MegaRichTextLabel? ____richLabel)
    {
        ____highlight.Color = PaperWidgets.Hover;
        ____highlight.OffsetLeft = WornEdge;
        ____highlight.OffsetRight = -WornEdge;
        if (____label != null)
        {
            Paper.PrintTitle(____label, Skin.Ink);
        }
        if (____richLabel != null)
        {
            // The ink shader leaves pure white alone, because inline icons are white.
            ____richLabel.AddThemeColorOverride("default_color", Cream);
            Paper.PrintText(____richLabel);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDropdownScrollbar), nameof(NDropdownScrollbar._Ready))]
    private static void AfterScrollbar(NDropdownScrollbar __instance, Control ____train)
    {
        if (__instance.GetNodeOrNull<Control>("Track") is not { } track)
        {
            return;
        }
        foreach (Node child in track.GetChildren())
        {
            ((CanvasItem)child).Visible = false;
        }
        track.Modulate = Colors.White;
        ColorRect rail = new() { Material = PaperWidgets.MakeRail(0f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        track.AddChild(rail);
        rail.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.VcenterWide);
        rail.OffsetTop = 14f;
        rail.OffsetBottom = -24f;
        rail.OffsetLeft = -6f;
        rail.OffsetRight = 2f;

        ____train.SelfModulate = Colors.Transparent;
        ColorRect slip = new()
        {
            Name = "CsUiSlip",
            Material = PaperWidgets.MakeHandle(new Vector2(10f, 40f)),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        ____train.AddChild(slip);
        slip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        DropdownTrainPatch.ShowTrain(____train);
    }
}

/// <summary>Vanilla darkens the current option of some dropdowns.</summary>
[HarmonyPatch]
internal static class DropdownHoverPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.DeclaredMethod(typeof(NSettingsDropdown), "OnFocus"),
        AccessTools.DeclaredMethod(typeof(NSettingsDropdown), "OnUnfocus"),
#if !GAME_111
        AccessTools.DeclaredMethod(typeof(NCustomGameModeDropdown), "OnFocus"),
        AccessTools.DeclaredMethod(typeof(NCustomGameModeDropdown), "OnUnfocus"),
#endif
    ];

    [HarmonyPostfix]
    private static void AfterHover(Control ____currentOptionHighlight) => ____currentOptionHighlight.Modulate = Colors.White;
}

/// <summary>Lights up the handle in the list of a dropdown.</summary>
[HarmonyPatch]
internal static class DropdownTrainPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), nameof(NDropdownScrollbar.RefreshTrainBounds)),
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), "OnFocus"),
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), "OnUnfocus"),
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), "OnShow"),
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), "OnPress"),
        AccessTools.DeclaredMethod(typeof(NDropdownScrollbar), nameof(NDropdownScrollbar._Input)),
    ];

    [HarmonyPostfix]
    public static void ShowTrain(Control ____train)
    {
        // Vanilla paints the handle gold while it is hovered or held and fades it to a quarter otherwise. White means that
        // it did not paint anything since the last time.
        if (____train.Modulate == Colors.White)
        {
            return;
        }
        if (____train.GetNodeOrNull<ColorRect>("CsUiSlip")?.Material is ShaderMaterial slip)
        {
            slip.SetShaderParameter(PaperWidgets.Lit, ____train.Modulate == StsColors.gold ? 1f : 0f);
            ____train.Modulate = Colors.White;
        }
    }
}
