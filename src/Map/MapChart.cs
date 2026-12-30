using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The map as a printed chart. It is as long as the vanilla map, and <see cref="MapTable"/> lays it on the table.
/// Places are drawn by <see cref="MapEmblems"/>.
/// </summary>
[HarmonyPatch]
internal static class MapChart
{
    // The chart ends above the drawing tools when the map is scrolled all the way down.
    private static readonly Vector2 ChartSize = new(1220f, 3140f);
    // From the bottom of the screen to the top of the back button.
    private const float BackUp = 142f;
    private static readonly AccessTools.FieldRef<NBackButton, Vector2> BackOffset =
        AccessTools.FieldRefAccess<NBackButton, Vector2>("_posOffset");
    private static readonly Action<NBackButton> PlaceBack = AccessTools.MethodDelegate<Action<NBackButton>>(
        AccessTools.Method(typeof(NBackButton), "OnWindowChange"));

    private static readonly Rect2 TitlePlace = new(260f, 40f, 700f, 78f);
    private static readonly Color TitleInk = new("1d4a68");

    private static readonly Shader ToolShader = Skin.LoadShader("map_tool");
    private static readonly ShaderMaterial Chart = MakeChart();
    private static readonly ShaderMaterial Table = new() { Shader = Skin.Table };
    private static readonly ShaderMaterial Print = new() { Shader = Skin.LoadShader("sheet_text") };

    // Vanilla fades the backstop in up to this.
    private const float BackstopAlpha = 0.85f;

    private static ShaderMaterial MakeChart()
    {
        ShaderMaterial chart = new() { Shader = Skin.LoadShader("map_chart") };
        chart.SetShaderParameter("mansus", LicensedArt.Load("mansus"));
        return chart;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void BeforeReady(NMapScreen __instance)
    {
        ColorRect backstop = __instance.GetNode<ColorRect>("%Backstop");
        backstop.Color = Colors.White;
        backstop.Material = Table;
        Table.SetShaderParameter("gain", 1f / BackstopAlpha);
        Backdrop.Widen(Table);
        void Fit()
        {
            Vector2 view = __instance.GetViewportRect().Size;
            Table.SetShaderParameter("size", view);
            foreach (ShaderMaterial part in new[] { Chart, Print, MapPaths.Line, MapGuests.Inked, MapGuests.Colored })
            {
                part.SetShaderParameter("view", view);
            }
        }
        backstop.Resized += Fit;
        Fit();
        LayChart(__instance.GetNode<Control>("%MapBg"), __instance.GetNode<Label>("MapLegend/Header").GetThemeFont("font"));
        MapLegend.Print(__instance.GetNode<TextureRect>("%MapLegend"));
        PrintTools(__instance.GetNode<NinePatchRect>("%DrawingTools"));
        PlaceBackButton(__instance.GetNode<NBackButton>("Back"));
        PrintShareButton(__instance.GetNode<Control>("%ShareButton"));
        Label toast = __instance.GetNode<Label>("%ShareToast");
        toast.Modulate = Colors.White;
        toast.AddThemeColorOverride("font_color", Skin.LightTitle);
        toast.AddThemeColorOverride("font_outline_color", Skin.Ink);
    }

    /// <summary>The chart is part of the vanilla background, so it scrolls, fades and gets into shared pictures with it.</summary>
    private static void LayChart(Control background, Font font)
    {
        foreach (TextureRect part in background.GetChildren().OfType<TextureRect>())
        {
            part.SelfModulate = Colors.Transparent;
        }
        ColorRect chart = new() { Name = "CsUiChart", Material = Chart, MouseFilter = Control.MouseFilterEnum.Ignore };
        background.GetNode("MapTop").AddChild(chart);
        chart.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        chart.OffsetLeft = -ChartSize.X / 2f;
        chart.OffsetRight = ChartSize.X / 2f;
        chart.OffsetBottom = ChartSize.Y;

        Label title = new()
        {
            Name = "Title",
            Position = TitlePlace.Position,
            Size = TitlePlace.Size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        title.AddThemeFontOverride("font", font);
        Paper.PrintTitle(title, TitleInk);
        title.AddThemeFontSizeOverride("font_size", 46);
        title.Material = Print;
        chart.AddChild(title);
        ShowEverywhere(title);
    }

    /// <summary>Godot does not draw what would be off the screen, but shaders move these parts onto it.</summary>
    public static void ShowEverywhere(CanvasItem part) =>
        // Controls set their own rect whenever they are drawn.
        part.Draw += () =>
            RenderingServer.CanvasItemSetCustomRect(part.GetCanvasItem(), true, new Rect2(-10000f, -10000f, 20000f, 20000f));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapBg), "OnVisibilityChanged")]
    private static void AfterBackgroundChanged(NMapBg __instance, IRunState ____runState)
    {
        Color ink = ____runState.Act.MapBgColor;
        Chart.SetShaderParameter("tint", Color.FromHsv(ink.H, 0.72f, 1f));
        __instance.GetNode<Label>("MapTop/CsUiChart/Title").Text = ____runState.Act.Title.GetFormattedText();
    }

    /// <summary>In line with the drawing tools, below the base of the player. <see cref="TablePan"/> moves the tools.</summary>
    private static void PlaceBackButton(NBackButton button)
    {
        ref Vector2 offset = ref BackOffset(button);
        offset.Y = BackUp;
        PlaceBack(button);
    }

    private static void PrintTools(NinePatchRect tools)
    {
        tools.SelfModulate = Colors.Transparent;
        foreach (string name in new[] { "%DrawButton", "%EraseButton", "%ClearButton" })
        {
            tools.GetNode<CanvasItem>(name + "/Icon").Material = new ShaderMaterial { Shader = ToolShader };
        }
    }

    private static void PrintShareButton(Control button)
    {
        // Vanilla colors this image itself, so the pill gets its own node.
        button.GetNode<CanvasItem>("ButtonImage").SelfModulate = Colors.Transparent;
        button.GetNode<CanvasItem>("ButtonImage/Shadow").Visible = false;
        TextureRect pill = new() { Name = "CsUiPill", MouseFilter = Control.MouseFilterEnum.Ignore };
        PaperButton.Print(pill, new Rect2(0f, 5f, 172f, 54f));
        button.AddChild(pill);
        button.MoveChild(pill, 1);
        Label label = button.GetNode<Label>("LabelContainer/HBoxContainer/Label");
        Paper.PrintTitle(label, Skin.Ink);
        button.GetNode<CanvasItem>("LabelContainer/HBoxContainer/Icon").SelfModulate = Skin.Ink;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapShareButton), "OnFocus")]
    private static void AfterShareFocus(NMapShareButton __instance) => ShowShare(__instance, PaperButton.State.Lit);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapShareButton), "OnUnfocus")]
    private static void AfterShareUnfocus(NMapShareButton __instance) => ShowShare(__instance, PaperButton.State.Resting);

    private static void ShowShare(Node button, PaperButton.State state) =>
        PaperButton.Show(button.GetNode<CanvasItem>("CsUiPill"), state);
}

/// <summary>
/// The straight lines between places. Vanilla builds them from footprints, and other mods from pictures of their own. All
/// of them become pieces of a line.
/// </summary>
[HarmonyPatch]
internal static class MapPaths
{
    // Vanilla puts a piece here every this many pixels.
    private const float Pitch = 22f;
    private const float Width = 12f;
    // Of the pitch.
    private const float Dash = 0.5f;

    private static readonly Color Idle = new("a5c4d6");
    private static readonly Color Open = new("8ff0f0");
    // The shader makes a light line of it.
    private static readonly Color Traveled = new("1d1e2f");

    public static readonly ShaderMaterial Line = new() { Shader = Skin.LoadShader("map_path") };

    /// <summary>Prints every way of a new map, whoever has drawn it.</summary>
    public static void Print(
        RunState run,
        Dictionary<MapCoord, NMapPoint> places,
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> paths)
    {
        Color traveled = run.Act.MapTraveledColor;
        foreach (((MapCoord from, MapCoord to), IReadOnlyList<TextureRect> pieces) in paths)
        {
            if (places.TryGetValue(from, out NMapPoint? start) && places.TryGetValue(to, out NMapPoint? end)
                && MapTable.FlatMiddleOf(start) is { } startsAt && MapTable.FlatMiddleOf(end) is { } endsAt)
            {
                Lay(pieces, startsAt, endsAt, 1f);
                foreach (TextureRect piece in pieces)
                {
                    piece.Modulate = piece.Modulate == traveled ? Traveled : Idle;
                }
            }
        }
        Light(run, places, paths);
    }

    /// <summary>A way that is not open yet, as dashes. The positions are from the middle of the map.</summary>
    public static IReadOnlyList<TextureRect> AddClosed(Control paths, Vector2 start, Vector2 end)
    {
        TextureRect[] pieces = new TextureRect[(int)(start.DistanceTo(end) / Pitch)];
        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i] = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Modulate = Idle,
            };
            pieces[i].SetAnchorsPreset(Control.LayoutPreset.Center);
            paths.AddChild(pieces[i]);
        }
        Lay(pieces, start, end, Dash);
        return pieces;
    }

    public static void ShowClosed(IReadOnlyList<TextureRect> pieces, bool isLit)
    {
        foreach (TextureRect piece in pieces)
        {
            piece.Modulate = isLit ? Open : Idle;
        }
    }

    private static void Lay(IReadOnlyList<TextureRect> pieces, Vector2 start, Vector2 end, float part)
    {
        Vector2 step = (end - start) / (pieces.Count + 1);
        Vector2 size = new(step.Length() * part, Width);
        for (int i = 0; i < pieces.Count; i++)
        {
            TextureRect piece = pieces[i];
            piece.Texture = Skin.BlankSquare;
            piece.StretchMode = TextureRect.StretchModeEnum.Scale;
            piece.Material = Line;
            piece.Size = size;
            piece.PivotOffset = size / 2f;
            piece.Rotation = step.Angle();
            piece.Position = piece.GetParent<Control>().Size / 2f + start + step * (i + 1) - size / 2f;
            MapChart.ShowEverywhere(piece);
        }
    }

    /// <summary>Lights the ways that lead on from the place where the player is.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
    private static void AfterRecalculate(
        RunState ____runState,
        Dictionary<MapCoord, NMapPoint> ____mapPointDictionary,
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> ____paths) =>
        Light(____runState, ____mapPointDictionary, ____paths);

    private static void Light(
        RunState run,
        Dictionary<MapCoord, NMapPoint> places,
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> paths)
    {
        IReadOnlyList<MapCoord> visited = run.VisitedMapCoords;
        MapCoord? here = visited.Count > 0 ? visited[^1] : null;
        foreach (((MapCoord from, MapCoord to), IReadOnlyList<TextureRect> pieces) in paths)
        {
            bool isOpen = from == here && places[to].State == MapPointState.Travelable;
            foreach (TextureRect piece in pieces)
            {
                // Vanilla colors the traveled ones.
                if (piece.Modulate == Idle || piece.Modulate == Open)
                {
                    piece.Modulate = isOpen ? Open : Idle;
                }
            }
        }
    }

#if !GAME_111
    // The shortest game mode has a small map of its own, which is not a sheet on the table.
    private const float SmallWidth = 3f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.CreatePath))]
    private static void AfterCreatePath(Vector2 start, Vector2 end, Control owner, IReadOnlyList<TextureRect> __result)
    {
        if (NMapScreen.Instance?.IsAncestorOf(owner) == true)
        {
            return;
        }
        Vector2 direction = (end - start).Normalized();
        for (int i = 0; i < __result.Count; i++)
        {
            TextureRect piece = __result[i];
            piece.Texture = Skin.BlankSquare;
            piece.StretchMode = TextureRect.StretchModeEnum.Scale;
            piece.Modulate = Idle;
            piece.Size = new Vector2(Pitch, SmallWidth);
            piece.PivotOffset = piece.Size / 2f;
            piece.Rotation = direction.Angle();
            piece.Position = start + direction * (i + 1) * Pitch - piece.Size / 2f;
        }
    }
#endif
}

/// <summary>The legend is a sheet of paper that lies on the table next to the chart.</summary>
[HarmonyPatch]
internal static class MapLegend
{
    private static readonly Rect2 Sheet = new(24f, 16f, 296f, 398f);

    /// <summary>The stage row of the middle of the sheet.</summary>
    public const float Row = 40f;
    private const float LargestSize = 1.12f;
    // From the middle of the table to the right edge of the chart, in units of the table.
    private const float ChartEdge = 496f;
    private const float Gap = 56f;
    private const float ScreenMargin = 10f;

    public static void Print(TextureRect legend)
    {
        legend.Texture = null;
        ColorRect paper = Paper.Make();
        paper.Position = Sheet.Position;
        paper.Size = Sheet.Size;
        legend.AddChild(paper);
        legend.MoveChild(paper, 0);
        legend.AddChild(Paper.MakeLine(new Rect2(48f, 92f, 248f, 2f)));

        MegaLabel header = legend.GetNode<MegaLabel>("Header");
        Paper.PrintTitle(header, Skin.Ink);
        header.OffsetTop = 22f;
        header.OffsetBottom = 90f;
        header.MaxFontSize = 40;

        foreach (NMapLegendItem item in legend.GetNode("LegendItems").GetChildren().OfType<NMapLegendItem>())
        {
            TextureRect icon = item.GetNode<TextureRect>("Icon");
            MapPointType? kind = KindOf(item.Name);
            if (kind != null)
            {
                MapEmblems.PrintSample(icon, kind.Value);
            }
            MegaLabel label = item.GetNode<MegaLabel>("MegaLabel");
            Paper.PrintTitle(label, Skin.Ink);
            label.OffsetLeft = -46f;
            label.MaxFontSize = 31;
        }

        // Vanilla slides the legend in, which undoes its shear in every frame.
        void Lie()
        {
            if (legend.IsVisibleInTree())
            {
                Vector2 view = legend.GetViewportRect().Size;
                legend.Scale = TableView.Lying(SizeOn(view.X), Row);
                legend.Position = legend.Position with { Y = view.Y / 2f + Row - Sheet.GetCenter().Y * legend.Scale.Y };
                Vector2 middle = new(legend.Position.X + Sheet.GetCenter().X * legend.Scale.X - view.X / 2f, Row);
                TableView.Lay(legend, Sheet, TableView.ShearAt(middle));
            }
        }
        RenderingServer.FramePreDraw += Lie;
        legend.TreeExiting += () => RenderingServer.FramePreDraw -= Lie;
    }

    private static float SizeOn(float width) => Mathf.Clamp(width * LargestSize / 1920f, 1f, LargestSize);

    /// <summary>Next to the chart, on screens of every width.</summary>
    public static float PlaceOn(float width)
    {
        float size = SizeOn(width);
        float right = width / 2f - ScreenMargin;
        float lean = TableView.ShearAt(new Vector2(right, Row)) * Sheet.Size.Y / 2f * TableView.Lying(size, Row).Y;
        float left = width / 2f + Mathf.Min(ChartEdge / TableView.UnitAt(Row) + Gap, right - lean - Sheet.Size.X * size);
        return left - Sheet.Position.X * size;
    }

    // Vanilla slides the legend there when the map opens.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapScreen), "MapLegendX", MethodType.Getter)]
    private static bool InsteadOfPlace(NMapScreen __instance, ref float __result)
    {
        __result = PlaceOn(__instance.Size.X);
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapLegendItem), "OnFocus")]
    private static void AfterFocus(NMapLegendItem __instance)
    {
        Control legend = __instance.GetParent().GetParent<Control>();
        TipPlace.Above(__instance, legend.GlobalPosition.Y + Sheet.Position.Y * legend.Scale.Y);
    }

    private static MapPointType? KindOf(string item) => item switch
    {
        "UnknownLegendItem" => MapPointType.Unknown,
        "MerchantLegendItem" => MapPointType.Shop,
        "TreasureLegendItem" => MapPointType.Treasure,
        "RestSiteLegendItem" => MapPointType.RestSite,
        "EnemyLegendItem" => MapPointType.Monster,
        "EliteLegendItem" => MapPointType.Elite,
        _ => null,
    };
}
