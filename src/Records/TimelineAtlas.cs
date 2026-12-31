using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Timeline;

namespace CsUi;

/// <summary>
/// Columns of prints on a chart of the night, which faces the player and follows the timeline. Each era is a bright branch
/// in its own color that grows from its seal.
/// </summary>
[HarmonyPatch]
internal static class TimelineAtlas
{
    private static readonly Shader Frame = Skin.LoadShader("epoch_print");
    private static readonly Color[] Inks = [new("18c1d0"), new("e7ca20"), new("f2606a"), new("a77af8"), new("68ddb2"), new("f3954b")];

    // From the seal of an era to its topmost print, and from there to the end of the branch.
    private const float SlotPitch = 112f;
    private const float BranchEnd = 44f;
    private const float BranchWidth = 3.5f;
    private const float CapHalfWidth = 13f;
    private const float SlotTile = 58f;

    private static Color Ink(EpochEra era) => Inks[(uint)era % Inks.Length];

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTimelineScreen), nameof(NTimelineScreen._Ready))]
    private static void LayAtlas(NTimelineScreen __instance)
    {
        HangChart(__instance);
        __instance.GetNode<CanvasItem>("BgColorOverlay").Hide();
        __instance.GetNode<CanvasItem>("StarsFg").Hide();
        __instance.GetNode<CanvasItem>("StarsBg").Hide();
        __instance.GetNode<ColorRect>("%SharedBackstop").Color = new Color("02090dda");
        foreach (CanvasItem line in __instance.GetNode("%LineContainer").GetChildren())
        {
            line.Modulate = new Color("a88c5c");
        }
        __instance.GetNode<CanvasItem>("LeftGradient").Modulate = Colors.Black;
        __instance.GetNode<CanvasItem>("RightGradient").Modulate = Colors.Black;
        RichTextLabel reminder = __instance.GetNode<RichTextLabel>("%EpochReminderText/ReminderLabel");
        SettingsWindow.PrintLight(reminder, Aspects.NumberColor);
        Control reminderRow = reminder.GetParent<Control>();
        reminderRow.OffsetTop = -66f;
        reminderRow.OffsetBottom = -26f;
    }

    private static void HangChart(NTimelineScreen screen)
    {
        ShaderMaterial material = new() { Shader = Skin.LoadShader("star_chart") };
        ColorRect chart = new() { Name = "CsUiChart", Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(chart);
        screen.MoveChild(chart, 0);
        chart.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Control timeline = screen.GetNode<Control>("SlotsContainer/WhatsZoomed/WhatsMoved");
        Control line = timeline.GetNode<Control>("LineMask/LineContainer");
        void Follow()
        {
            material.SetShaderParameter("size", chart.Size);
            material.SetShaderParameter("moved", timeline.GlobalPosition.X);
            material.SetShaderParameter("base", line.GlobalPosition.Y);
        }
        timeline.ItemRectChanged += Follow;
        chart.Resized += Follow;
        Follow();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEraColumn), nameof(NEraColumn.Init))]
    private static void PrintEra(NEraColumn __instance, TextureRect ____icon, MegaLabel ____name, MegaLabel ____year)
    {
        Color tint = Ink(__instance.era);
        ____icon.Modulate = new Color(Colors.White, 0f);
        ____icon.SelfModulate = Colors.White;
        Aspects.PutOnTile(____icon, 48f, tint, Ground.Circle, PictureKind.Icon, share: 1f);
        ____name.Modulate = Colors.White;
        ____name.SelfModulate = new Color(Colors.White, 0f);
        ____year.Modulate = new Color(Colors.White, 0f);
        ____year.SelfModulate = Colors.White;
        ____name.CustomMinimumSize = ____year.CustomMinimumSize = new Vector2(162f, 60f);
        Paper.PrintTitle(____name, Skin.LightTitle);
        Paper.PrintTitle(____year, Skin.LightText);
        // The branch runs up behind the prints and ends in a short bar.
        __instance.Draw += () =>
        {
            Vector2 station = new(81f, __instance.Size.Y - 24f);
            // The first slot still has its pre-layout position on the frame the column is drawn.
            int slots = __instance.GetChildCount() - 1;
            Vector2 end = station + Vector2.Up * (slots * SlotPitch + BranchEnd);
            Vector2 cap = Vector2.Right * CapHalfWidth;
            __instance.DrawLine(station, end, new Color(tint, 0.14f), BranchWidth * 4f, true);
            __instance.DrawLine(station, end, tint, BranchWidth, true);
            __instance.DrawLine(end - cap, end + cap, tint, BranchWidth, true);
            __instance.DrawArc(station, 32f, 0f, Mathf.Tau, 64, tint, 2f, true);
        };
        __instance.Resized += __instance.QueueRedraw;
        __instance.ChildOrderChanged += __instance.QueueRedraw;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTimelineScreen), nameof(NTimelineScreen.OpenInspectScreen))]
    private static void FoldTip(NEpochSlot slot) => NHoverTipSet.Remove(slot);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochHighlightVfx), nameof(NEpochHighlightVfx.Create))]
    private static void TintHalo(NEpochHighlightVfx __result) =>
        __result.GetNode<GpuParticles2D>("GPUParticles2D").Modulate = new Color("83efef36");

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochOffscreenVfx), nameof(NEpochOffscreenVfx.Create))]
    private static void TintReminder(NEpochOffscreenVfx __result) =>
        __result.GetNode<GpuParticles2D>("GPUParticles2D").Modulate = new Color("83efef1c");

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochSlot), nameof(NEpochSlot.SetState))]
    private static void PrintSlot(NEpochSlot __instance, TextureRect ____slotImage, TextureRect ____outline, TextureRect ____chains)
    {
        ColorRect? frame = ____slotImage.GetNodeOrNull<ColorRect>("CsUiFrame");
        if (frame == null)
        {
            ____slotImage.Texture = Skin.BlankSquare;
            ____slotImage.StretchMode = TextureRect.StretchModeEnum.Scale;
            ____slotImage.SelfModulate = new Color(Skin.Ink, ____slotImage.SelfModulate.A);
            ____chains.SelfModulate = Colors.Transparent;
            ____outline.Texture = Skin.BlankSquare;
            ShaderMaterial pulse = new() { Shader = Frame };
            pulse.SetShaderParameter("pulse", true);
            ____outline.Material = pulse;
            ShaderMaterial face = new() { Shader = Frame };
            face.SetShaderParameter("tint", Ink(__instance.model.Era));
            frame = new ColorRect { Name = "CsUiFrame", Material = face, MouseFilter = Control.MouseFilterEnum.Ignore };
            ____slotImage.AddChild(frame);
            frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddTile(frame, "CsUiLocked", isLocked: true);
            AddTile(frame, "CsUiOpen", isLocked: false);
        }
        ShaderMaterial print = (ShaderMaterial)frame.Material;
        print.SetShaderParameter("hidden", __instance.State == EpochSlotState.NotObtained);
        print.SetShaderParameter("sealed", __instance.State == EpochSlotState.Obtained);
        frame.GetNode<CanvasItem>("CsUiLocked").Visible = __instance.State == EpochSlotState.NotObtained;
        frame.GetNode<CanvasItem>("CsUiOpen").Visible = __instance.State == EpochSlotState.Obtained;
    }

    /// <summary>A story is a book of the Secret Histories: locked, ready to be opened, or replaced by its picture.</summary>
    private static void AddTile(ColorRect frame, string name, bool isLocked)
    {
        ColorRect tile = LicensedArt.SecretHistories.MakeTile(SlotTile, isLocked);
        tile.Name = name;
        frame.AddChild(tile);
        tile.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
    }

    /// <summary>The tile on the tip of a story. Vanilla has a picture only for those that are open.</summary>
    public static ColorRect? TileFor(Control owner, float size) => owner is NEpochSlot slot
        ? LicensedArt.SecretHistories.MakeTile(size, isLocked: slot.State == EpochSlotState.NotObtained)
        : null;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochSlot), "OnFocus")]
    private static void Light(TextureRect ____slotImage) => Focus(____slotImage, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEpochSlot), "OnUnfocus")]
    private static void Dim(TextureRect ____slotImage) => Focus(____slotImage, false);

    private static void Focus(Control image, bool lit) =>
        ((ShaderMaterial)image.GetNode<ColorRect>("CsUiFrame").Material).SetShaderParameter("focused", lit);
}
