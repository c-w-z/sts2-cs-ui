using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

[HarmonyPatch]
internal static class FriendLedger
{
    [HarmonyPostfix, HarmonyPatch(typeof(NJoinFriendScreen), nameof(NJoinFriendScreen._Ready))]
    private static void Screen(NJoinFriendScreen __instance)
    {
        NinePatchRect panel = __instance.GetNode<NinePatchRect>("Panel");
        panel.Texture = null;
        Control frame = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(frame);
        __instance.MoveChild(frame, 0);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        frame.OffsetTop = -448;
        frame.OffsetBottom = 356;
        Control buttons = __instance.GetNode<Control>("%ButtonContainer");
        ScrollContainer scroll = new()
        {
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(scroll);
        scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Control margin = panel.GetNode<Control>("MarginContainer");
        margin.Reparent(scroll, false);
        margin.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        margin.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        void Fit()
        {
            int count = buttons.GetChildCount();
            int cols = Mathf.Clamp((count + 5) / 6, 2, 4);
            buttons.CustomMinimumSize = new Vector2(0, 100 * ((count + 3) / 4));
            frame.OffsetLeft = -192 * cols - 42;
            frame.OffsetRight = 192 * cols + 42;
            panel.OffsetLeft = frame.OffsetLeft + 12;
            panel.OffsetRight = frame.OffsetRight - 12;
        }
        buttons.ChildOrderChanged += Fit;
        frame.TreeExiting += () => buttons.ChildOrderChanged -= Fit;
        Fit();
        ColorRect window = VerbWindow.Open(frame, 98);
        VerbWindow.EngraveChart(window, 650);
        VerbWindow.PrintTitle(__instance.GetNode<Label>("TitleLabel"));
        Paper.PrintTitle(__instance.GetNode<Label>("%NoFriendsText"), Skin.LightText);
        SettingsWindow.PrintLight(__instance.GetNode<RichTextLabel>("%LoadingIndicator"), Aspects.NumberColor);
        Backdrop.LayTable(__instance);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NJoinFriendRefreshButton), nameof(NJoinFriendRefreshButton._Ready))]
    private static void Refresh(NJoinFriendRefreshButton __instance)
    {
        TextureRect face = __instance.GetNode<TextureRect>("TextureRect");
        PaperButton.Print(face, new Rect2(4, 5, 307, 68));
        __instance.Material = face.Material;
        Paper.PrintTitle(__instance.GetNode<Label>("Label"), Skin.Ink);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NJoinFriendButton), nameof(NJoinFriendButton._Ready))]
    private static void Friend(NJoinFriendButton __instance)
    {
        NinePatchRect face = __instance.GetNode<NinePatchRect>("Image");
        face.Texture = null;
        ShaderMaterial pill = PaperWidgets.MakePill();
        PaperWidgets.PlacePill(pill, new Rect2(8, 13, 368, 74));
        face.Material = pill;
        ColorRect paper = new() { Material = pill, MouseFilter = Control.MouseFilterEnum.Ignore };
        face.AddChild(paper);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        MegaRichTextLabel name = __instance.GetNode<MegaRichTextLabel>("%Text");
        name.MaxFontSize = 30;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.IsVerticallyBound = true;
#if GAME_111
        // A container around the text gives it its place.
        Control holder = name.GetParent<Control>();
        holder.OffsetTop = 18;
        holder.OffsetBottom = -18;
        holder.AddThemeConstantOverride("margin_top", 0);
        holder.AddThemeConstantOverride("margin_left", 33);
        holder.AddThemeConstantOverride("margin_right", 33);
        name.VerticalAlignment = VerticalAlignment.Center;
#else
        name.OffsetTop = 18;
        name.OffsetBottom = -18;
#endif
        name.AddThemeColorOverride("default_color", Skin.Ink);
        name.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        name.AddThemeConstantOverride("outline_size", 0);
    }
}
