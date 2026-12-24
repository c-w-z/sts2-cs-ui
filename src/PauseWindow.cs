using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The pause menu as the window of a verb that is halted, with its entries as pills of paper.</summary>
[HarmonyPatch]
internal static class PauseWindow
{
    private const float Side = 38f;
    private const float Bottom = 34f;
    private const float TileSize = 68f;
    private const float RowHeight = 74f;

    private static readonly Vector2 PillSize = new(338f, 60f);
    private static readonly Color TileColor = new("e2cb1c");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPauseMenu), nameof(NPauseMenu._Ready))]
    private static void OpenWindow(NPauseMenu __instance)
    {
        Control column = __instance.GetNode<Control>("PanelContainer");
        Control head = column.GetNode<Control>("%PausedText");
        head.CustomMinimumSize = head.CustomMinimumSize with { Y = VerbWindow.TitleHeight + 20f };
        Label title = head.GetNode<Label>("Label");
        VerbWindow.PrintTitle(title);
        title.AddThemeFontSizeOverride("font_size", 34);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        title.OffsetLeft = 30f;
        title.OffsetRight = 0f;
        title.OffsetTop = 0f;
        title.OffsetBottom = VerbWindow.TitleHeight;

        Control frame = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(frame);
        __instance.MoveChild(frame, column.GetIndex());
        ColorRect window = VerbWindow.Open(frame);
        window.AddChild(MakeTile());
        ((ShaderMaterial)window.Material).SetShaderParameter("line_start", TileSize - 10f);

        // A run with friends has other entries than a run alone, and vanilla decides that later.
        Control entries = column.GetNode<Control>("%ButtonContainer");
        void Fit()
        {
            float height = entries.Position.Y + entries.Size.Y + Bottom;
            frame.Position = column.Position - new Vector2(Side, 0f);
            frame.Size = new Vector2(column.Size.X + 2f * Side, height);
        }
        entries.ItemRectChanged += Fit;
        column.ItemRectChanged += Fit;
    }

    private static ColorRect MakeTile()
    {
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.Position = new Vector2(-16f, -14f);
        ((ShaderMaterial)tile.Material).SetShaderParameter("flat_color", TileColor);
        ((ShaderMaterial)tile.Material).SetShaderParameter("pattern", (int)Aspects.Pattern.Rays);
        Vector2 bar = new(9f, 28f);
        foreach (float x in (float[])[-9f, 9f])
        {
            tile.AddChild(new ColorRect
            {
                Color = Skin.Ink,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = (tile.Size - bar) / 2f + new Vector2(x, 0f),
                Size = bar,
            });
        }
        return tile;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPauseMenuButton), nameof(NPauseMenuButton._Ready))]
    private static void PrintEntry(NPauseMenuButton __instance)
    {
        __instance.CustomMinimumSize = __instance.CustomMinimumSize with { Y = RowHeight };
        TextureRect image = __instance.GetNode<TextureRect>("ButtonImage");
        image.SelfModulate = Colors.Transparent;
        image.PivotOffset = image.PivotOffset with { Y = RowHeight / 2f };
        HangingPill.Hang(image, PillSize);

        MegaLabel label = __instance.GetNode<MegaLabel>("Label");
        Paper.PrintTitle(label, Colors.White);
        // Vanilla fades the color of the text between two light colors, which this turns into ink.
        label.SelfModulate = __instance.Name == "GiveUp" ? Paper.Warning : Skin.Ink;
        label.OffsetLeft = 60f;
        label.OffsetRight = -60f;
        label.MaxFontSize = 30;
        label.MinFontSize = 18;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPauseMenuButton), "OnFocus")]
    private static void AfterFocus(NPauseMenuButton __instance) => Show(__instance, HangingPill.State.Lit);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPauseMenuButton), "OnUnfocus")]
    private static void AfterUnfocus(NPauseMenuButton __instance) => Show(__instance, HangingPill.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPauseMenuButton), "OnPress")]
    private static void AfterPress(NPauseMenuButton __instance) => Show(__instance, HangingPill.State.Pressed);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPauseMenuButton), "OnEnable")]
    private static void AfterEnable(NPauseMenuButton __instance) => Show(__instance, HangingPill.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPauseMenuButton), "OnDisable")]
    private static void AfterDisable(NPauseMenuButton __instance) => Show(__instance, HangingPill.State.Spent);

    private static void Show(NPauseMenuButton button, HangingPill.State state)
    {
        button.Modulate = Colors.White;
        HangingPill.Show(
            button.GetNode<Control>("ButtonImage"), button.IsEnabled ? state : HangingPill.State.Spent);
    }
}
