using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline.UnlockScreens;

namespace CsUi;

/// <summary>The results of opening an epoch: a tray of cards, a new portrait, or a note.</summary>
[HarmonyPatch]
internal static class UnlockPages
{
    private const float Pitch = 350f;
    private static readonly Color Teal = new("2a5c61");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NUnlockConfirmButton), nameof(NUnlockConfirmButton._Ready))]
    private static void PrintConfirm(NUnlockConfirmButton __instance)
    {
        PaperButton.Print(__instance.GetNode<TextureRect>("Image"), new Rect2(0f, 0f, 260f, 58f));
        PaperButton.PrintLabel(__instance.GetNode<Label>("Label"), new Rect2(18f, 0f, 224f, 58f));
        if (__instance.GetParent() is NUnlockMiscScreen)
        {
            Center(__instance, 260f, 58f, 105f);
        }
    }

    private static void Center(Control control, float width, float height, float top)
    {
        control.SetAnchorsPreset(Control.LayoutPreset.Center);
        control.OffsetLeft = -width / 2f;
        control.OffsetRight = width / 2f;
        control.OffsetTop = top;
        control.OffsetBottom = top + height;
    }

    private static void Behind(Control screen, Control background)
    {
        screen.GetNode<GpuParticles2D>("GPUParticles2D").Emitting = false;
        background.MouseFilter = Control.MouseFilterEnum.Ignore;
        screen.AddChild(background);
        screen.MoveChild(background, 0);
    }

    private static void Tray(Control screen, Control row)
    {
        int count = row.GetChildCount();
        float width = Mathf.Clamp(count * Pitch + 112f, 1060f, 1760f);
        Control tray = new();
        Behind(screen, tray);
        Center(tray, width, 790f, -320f);
        ColorRect window = VerbWindow.Open(tray, 94f, 136f);
        VerbWindow.EngraveChart(window, 580f);
        VerbWindow.HangTile(window, LicensedArt.SecretHistories);
        Control banner = screen.GetNode<Control>("%Banner");
        banner.GetChild<CanvasItem>(0).Hide();
        MegaLabel title = banner.GetNode<MegaLabel>("%Label");
        title.MaxFontSize = 40;
        title.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        title.OffsetLeft = -width / 2f + 76f;
        title.OffsetRight = width / 2f - 76f;
        title.OffsetTop = 26f;
        title.OffsetBottom = 96f;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        RichTextLabel description = screen.GetNode<RichTextLabel>("%ExplanationText");
        SettingsWindow.PrintLight(description, Aspects.NumberColor);
        Center(description, width - 104f, 102f, 224f);
        description.VerticalAlignment = VerticalAlignment.Center;
        row.Scale = Vector2.One * Mathf.Min(1f, (width - 64f) / (Pitch * count));
        if (screen is NUnlockPotionsScreen or NUnlockRelicsScreen)
        {
            row.Position -= SmallCard.Size * row.Scale / 2f;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NUnlockCardsScreen), nameof(NUnlockCardsScreen.Open))]
    private static void Cards(NUnlockCardsScreen __instance, Control ____cardRow) => Tray(__instance, ____cardRow);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NUnlockPotionsScreen), nameof(NUnlockPotionsScreen.Open))]
    private static void Potions(NUnlockPotionsScreen __instance, Control ____potionRow)
    {
        Tray(__instance, ____potionRow);
        // The native tween always starts one pitch to the left, regardless of the number of potions.
        ____potionRow.Position += Vector2.Right * (3 - ____potionRow.GetChildCount()) * Pitch * 0.5f * ____potionRow.Scale.X;
        foreach (NPotionHolder holder in ____potionRow.GetChildren())
        {
            NPotion potion = holder.Potion!;
            potion.Modulate = Colors.Transparent;
            PrintWare(holder, potion.Model.LargeImage, potion.Model.Title.GetFormattedText(), Ground.Bands, PictureKind.Potion);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NUnlockRelicsScreen), nameof(NUnlockRelicsScreen.Open))]
    private static void Relics(NUnlockRelicsScreen __instance, Control ____relicRow)
    {
        Tray(__instance, ____relicRow);
        foreach (NRelicBasicHolder holder in ____relicRow.GetChildren())
        {
            NRelic relic = holder.Relic;
            relic.Modulate = Colors.Transparent;
            PrintWare(holder, relic.Model.BigIcon, relic.Model.Title.GetFormattedText(), Ground.Planks, PictureKind.Relic);
        }
    }

    private static void PrintWare(NClickableControl holder, Texture2D image, string title, Ground ground, PictureKind kind)
    {
        holder.Scale = Vector2.One * 2.2f;
        holder.Size = SmallCard.Size;
        holder.PivotOffset = SmallCard.Size / 2f;
        Control card = WareCard.Make(holder, image, title, ground, kind);
        holder.Focused += _ => SmallCard.SetBorder(card, true);
        holder.Unfocused += _ => SmallCard.SetBorder(card, false);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NUnlockCharacterScreen), nameof(NUnlockCharacterScreen._Ready))]
    private static void Portrait(NUnlockCharacterScreen __instance, MegaRichTextLabel ____topLabel, MegaRichTextLabel ____bottomLabel, Control ____spineAnchor)
    {
        ShaderMaterial sun = new() { Shader = EndingPage.Print };
        sun.SetShaderParameter("won", true);
        sun.SetShaderParameter("foot", 258f);
        ColorRect print = new() { Material = sun };
        Behind(__instance, print);
        Center(print, 724f, 930f, -455f);
        Center(____spineAnchor, 0f, 0f, 145f);
        __instance.GetNode<GpuParticles2D>("%RareGlow").Hide();
        Center(____topLabel, 596f, 78f, 228f);
        Center(____bottomLabel, 596f, 68f, 306f);
        ____bottomLabel.VerticalAlignment = VerticalAlignment.Center;
        ____topLabel.MaxFontSize = 36;
        ____bottomLabel.MinFontSize = 18;
        SettingsWindow.PrintLight(____topLabel, EndingPage.CardText);
        SettingsWindow.PrintLight(____bottomLabel, EndingPage.CardText);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTimelineTutorial), nameof(NTimelineTutorial._Ready))]
    private static void Tutorial(NTimelineTutorial __instance, MegaRichTextLabel ____text)
    {
        // The acknowledge button slides to y=920 in the tutorial's local coordinates.
        __instance.OffsetTop = __instance.OffsetBottom = -210f;
        ColorRect paper = Paper.Make();
        __instance.AddChild(paper);
        __instance.MoveChild(paper, 0);
        Center(paper, 984f, 506f, -43f);
        paper.AddChild(Paper.MakeClip(new Vector2(40f, -12f)));
        paper.AddChild(Paper.MakeLine(new Rect2(44f, 386f, 896f, 1.5f)));
        Center(____text, 860f, 300f, 0f);
        ____text.VerticalAlignment = VerticalAlignment.Center;
        ____text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Paper.PrintText(____text, Skin.HistoryText);
        Control button = __instance.GetNode<Control>("%AcknowledgeButton");
        PaperButton.Print(button.GetNode<TextureRect>("Image"), new Rect2(0f, 0f, 260f, 58f));
        PaperButton.PrintLabel(button.GetNode<Label>("Label"), new Rect2(18f, 0f, 224f, 58f));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NUnlockMiscScreen), nameof(NUnlockMiscScreen._Ready))]
    private static void Note(NUnlockMiscScreen __instance, MegaRichTextLabel ____label)
    {
        ColorRect note = Paper.Make();
        Behind(__instance, note);
        Center(note, 952f, 400f, -200f);
        note.AddChild(Paper.MakeClip(new Vector2(38f, -12f)));
        note.AddChild(Paper.MakeLine(new Rect2(42f, 276f, 868f, 1.5f)));
        Control margin = ____label.GetParent<Control>();
        margin.AddThemeConstantOverride("margin_top", 0);
        Center(margin, 824f, 208f, -166f);
        ____label.VerticalAlignment = VerticalAlignment.Center;
        Paper.PrintText(____label);
    }
}

/// <summary>Keep the explanation and the name of the hovered item clear of its tips.</summary>
[HarmonyPatch]
internal static class UnlockTips
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic));
#if !GAME_111
        yield return AccessTools.Method(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentBelow));
#endif
        yield return AccessTools.Method(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForCardHolder));
    }

    private static void Postfix(NHoverTipSet __instance, Control ____owner)
    {
        if (____owner.GetParent() is not Control row || row.GetParent()?.GetParent() is not NUnlockScreen)
        {
            return;
        }
        Rect2 bounds = ____owner.GetGlobalRect().Grow(22f);
        bool left = bounds.GetCenter().X < row.GlobalPosition.X;
        float half = (row.GetChildCount() - 1) * 175f * row.Scale.X + 166f;
        float center = ____owner.GetViewportRect().Size.X / 2f;
        if (center - half >= NHoverTipSet.hoverTipWidth)
        {
            bounds.Position = new Vector2(center - half, bounds.Position.Y);
            bounds.Size = new Vector2(half * 2f, bounds.Size.Y);
        }
        else
        {
            left = !left;
        }
        __instance.SetAlignment(bounds, left ? HoverTipAlignment.Left : HoverTipAlignment.Right);
    }

#if GAME_111
    /// <summary>Vanilla places the tips of potions without a method of the tips.</summary>
    [HarmonyPatch(typeof(NPotionHolder), "OnFocus")]
    private static class PotionTips
    {
        [HarmonyPostfix]
        private static void AfterFocus(NPotionHolder __instance)
        {
            if (TipPlace.Of(__instance) is { } tips)
            {
                Postfix(tips, __instance);
            }
        }
    }
#endif
}
