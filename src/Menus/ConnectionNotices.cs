using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace CsUi;

[HarmonyPatch]
internal static class ConnectionNotices
{
    [HarmonyPostfix, HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom._Ready))]
    private static void Combat(Control ____waitingForOtherPlayersOverlay) => OnWait(____waitingForOtherPlayersOverlay);

    [HarmonyPostfix, HarmonyPatch(typeof(NRewardsScreen), nameof(NRewardsScreen._Ready))]
    private static void Rewards(Control ____waitingForOtherPlayersOverlay) => OnWait(____waitingForOtherPlayersOverlay);

    private static void OnWait(Control overlay)
    {
        void Show()
        {
            if (!overlay.IsVisibleInTree()) return;
            overlay.VisibilityChanged -= Show;
            Wait(overlay);
        }
        overlay.VisibilityChanged += Show;
    }

    private static void Wait(Control overlay)
    {
        overlay.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("09161da8") });
        ColorRect paper = Note(overlay, 780f, 120f);
        TextureRect icon = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddChild(icon);
        icon.Position = new Vector2(-21f, 17f);
        icon.Size = Vector2.One * 86f;
        LicensedArt.Time.Cover(icon, 86f);
        paper.AddChild(Paper.MakeClip(new Vector2(39f, -9f)));
        // The turn banner can still be animating above the combat room.
        float shift = overlay.GetParent() is NCombatRoom ? 156f : 0f;
        paper.Position += Vector2.Down * shift;
        Heading(overlay.GetNode<MegaLabel>("Label"), -306f, 368f, shift - 50f, shift + 50f, Skin.Ink);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NMultiplayerTimeoutOverlay), nameof(NMultiplayerTimeoutOverlay._Ready))]
    private static void Timeout(NMultiplayerTimeoutOverlay __instance, TextureRect ____icon)
    {
        __instance.GetNode<ColorRect>("ColorRect").Color = new Color("09161dc9");
        ColorRect paper = Note(__instance, 940f, 230f);
        __instance.MoveChild(paper, 1);
        paper.AddChild(Paper.MakeLine(new Rect2(108f, 104f, 790f, 1f)));
        Heading(__instance.GetNode<MegaLabel>("%Title"), -362f, 428f, -100f, -14f, Paper.Warning);
        MegaRichTextLabel text = __instance.GetNode<MegaRichTextLabel>("%Description");
        text.Modulate = Colors.White;
        text.MinFontSize = 20;
        text.MaxFontSize = 32;
        text.OffsetLeft = -362f;
        text.OffsetRight = 428f;
        text.OffsetTop = -4f;
        text.OffsetBottom = 99f;
        text.AddThemeColorOverride("default_color", new Color("1c565b"));
        text.AddThemeConstantOverride("outline_size", 0);
        ____icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        ____icon.OffsetLeft = -498f;
        ____icon.OffsetRight = -386f;
        ____icon.OffsetTop = -94f;
        ____icon.OffsetBottom = 18f;
        ColorRect tile = Aspects.MakeTile(112f);
        tile.ShowBehindParent = true;
        ____icon.AddChild(tile);
        Color warning = new("f06069");
        ShaderMaterial print = SmallCard.IconPrint(warning);
        print.SetShaderParameter("middle", Vector2.One * 56f);
        print.SetShaderParameter("inset", 0.75f);
        ____icon.Material = print;
        Aspects.Print(tile, ____icon, warning, Aspects.Pattern.Rays);
        ____icon.AddChild(Paper.MakeClip(new Vector2(80f, -30f)));
    }

    private static ColorRect Note(Control overlay, float width, float height)
    {
        ColorRect paper = Paper.Make();
        overlay.AddChild(paper);
        overlay.MoveChild(paper, 0);
        paper.SetAnchorsPreset(Control.LayoutPreset.Center);
        paper.OffsetLeft = -width / 2f;
        paper.OffsetRight = width / 2f;
        paper.OffsetTop = -height / 2f;
        paper.OffsetBottom = height / 2f;
        return paper;
    }

    private static void Heading(MegaLabel title, float left, float right, float top, float bottom, Color color)
    {
        title.Modulate = Colors.White;
        title.MinFontSize = 20;
        title.MaxFontSize = 42;
        title.SetAnchorsPreset(Control.LayoutPreset.Center);
        title.OffsetLeft = left;
        title.OffsetRight = right;
        title.OffsetTop = top;
        title.OffsetBottom = bottom;
        Paper.PrintTitle(title, color);
        title.SetTextAutoSize(title.Text);
    }
}
