using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Ftue;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// The rest site on the table of the run: the options lie in the middle, the other players stand at the far side, and the
/// description of an option is a sheet that is held up in front of the verbs. The question is printed on the cloth.
/// </summary>
[HarmonyPatch(typeof(NRestSiteRoom))]
internal static class RestTable
{
    // Stage pixels from the middle of the screen. A few options lie in one row, more of them in as many rows as make them
    // largest between the other players and the description.
    private const int LongestRow = 4;
    private const float OneRow = 2f;
    private const float Top = -300f;
    private const float Bottom = 256f;
    private const float RowGap = 14f;
    private const float LargestRowGap = 46f;
    private const float LargeRadius = 132f;
    private const float LargePitch = 306f;
    private const float SmallRadius = 90f;
    private const float SmallPitch = 248f;
    private const float WidestRow = 1040f;
    private const float RadiusToPitch = 0.42f;
    private const float NameGap = 12f;

    // The middle of the question, from the lower edge of the screen.
    private const float HeaderUp = 84f;
    private const float DescriptionTop = 244f;
    private const float DescriptionTopBelowRows = 292f;

    private static readonly Vector2 Padding = new(34f, 20f);
    private const float MinWidth = 300f;

    private static readonly Color Night = new("09161d");

    private static readonly ConditionalWeakTable<NRestSiteRoom, Layout> Layouts = new();

    private sealed class Layout
    {
        public required Control Choices { get; init; }
        // Unlike a control, this keeps a shear.
        public required Node2D Question { get; init; }
        public required Control Description { get; init; }
        public required List<RestSeat> Seats { get; init; }
        public float Pan { get; set; }
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NRestSiteRoom._Ready))]
    private static void BeforeReady(NRestSiteRoom __instance)
    {
        Label header = __instance.GetNode<Label>("%Header");
        Paper.PrintTitle(header, Skin.LightTitle);

        // The options are placed from the middle of the screen.
        __instance.GetNode<Control>("%ChoicesContainer").SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        RichTextLabel description = __instance.GetNode<RichTextLabel>("%Description");
        float height = description.OffsetBottom - description.OffsetTop;
        description.OffsetTop = DescriptionTop;
        description.OffsetBottom = DescriptionTop + height;
        Paper.PrintText(description);
        ColorRect sheet = Paper.Make();
        sheet.ShowBehindParent = true;
        description.AddChild(sheet);
        sheet.AddChild(Paper.MakeClip(new Vector2(8f, -14f)));
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteRoom._Ready))]
    private static void AfterReady(NRestSiteRoom __instance, Control ____choicesContainer)
    {
        NRestSiteRoom room = __instance;
        Control painting = room.GetNode<Control>("BgContainer");
        painting.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // Vanilla has the characters in front of everything else. Here they stand on the table.
        Layers.Return(painting);
        // Vanilla puts the painting of the act below the characters.
        painting.GetChild<CanvasItem>(0).Visible = false;
        ColorRect dark = new() { Name = "CsUiDark", Color = Night, MouseFilter = Control.MouseFilterEnum.Ignore };
        room.AddChild(dark);
        room.MoveChild(dark, 0);
        dark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        RoomTable.Lay(room, 1);

        Label header = room.GetNode<Label>("%Header");
        Node2D question = new() { Name = "CsUiQuestion" };
        header.AddSibling(question);
        header.Reparent(question, keepGlobalTransform: false);
        header.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        header.Position = -header.Size / 2f;

        Layout layout = new()
        {
            Choices = ____choicesContainer,
            Question = question,
            Description = room.GetNode<Control>("%Description"),
            Seats = RestSeats.Take(room),
        };
        Layouts.Add(room, layout);
        ____choicesContainer.Connect(Container.SignalName.SortChildren, Callable.From(() => Lay(layout)));
        SceneTree tree = room.GetTree();
        void Update()
        {
            if (layout.Pan != TableView.Pan)
            {
                Lay(layout);
            }
            foreach (RestSeat seat in layout.Seats)
            {
                seat.Update();
            }
        }
        tree.ProcessFrame += Update;
        room.TreeExiting += () => tree.ProcessFrame -= Update;
        Lay(layout);
    }

    private static void Lay(Layout layout)
    {
        layout.Pan = TableView.Pan;
        // Many options make their container wider than the screen.
        Vector2 middle = layout.Choices.GetParent<Control>().Size / 2f;
        float questionRow = middle.Y - HeaderUp;
        layout.Question.Transform = TableView.LyingAt(new Vector2(TableView.PanAt(questionRow), questionRow)).Translated(middle);
        foreach (RestSeat seat in layout.Seats)
        {
            seat.Place(middle);
        }

        NRestSiteButton[] buttons =
        [
            .. layout.Choices.GetChildren().OfType<NRestSiteButton>().Where(button => !button.IsQueuedForDeletion()),
        ];
        bool isOneRow = buttons.Length <= LongestRow;
        Rows rows = isOneRow
            ? new Rows(Mathf.Max(buttons.Length, 1), LargePitch, LargeRadius, OneRow, 0f)
            : RowsFor(buttons.Length, layout.Seats.Count > 1 ? RestSeats.Bottom : Top);
        for (int i = 0; i < buttons.Length; i++)
        {
            float row = rows.First + i / rows.Columns * rows.Distance;
            int inRow = Mathf.Min(rows.Columns, buttons.Length - i / rows.Columns * rows.Columns);
            float x = (i % rows.Columns - (inRow - 1) / 2f) * rows.Pitch;
            Vector2 stage = new(TableView.Towards(x, rows.First, row) + TableView.PanAt(row), row);
            RestVerbs.VerbOf(buttons[i])?.Place(
                stage, TableView.Towards(rows.Radius, rows.First, row), rows.Pitch - NameGap, layout.Choices.Position - middle);
        }

        Control description = layout.Description;
        float top = isOneRow ? DescriptionTop : DescriptionTopBelowRows;
        description.Position = middle + new Vector2(TableView.PanAt(top) - description.Size.X / 2f, top);
    }

    /// <summary>Verbs in rows, measured in the first one: how far apart they and the rows are, and the first row.</summary>
    private readonly record struct Rows(int Columns, float Pitch, float Radius, float First, float Distance);

    private static Rows RowsFor(int count, float top)
    {
        // As large as they look in the nearest row.
        float flatness = TableView.FlatnessAt(Bottom);
        float height = 2f * flatness * TableView.Towards(1f, top, Bottom);
        float name = RestVerb.NameRoom * flatness;
        Rows best = default;
        for (int rows = 2; rows <= count; rows++)
        {
            int columns = (count + rows - 1) / rows;
            float pitch = Mathf.Min(SmallPitch, WidestRow / columns);
            float room = (Bottom - top) / rows;
            float radius = Mathf.Min(Mathf.Min(SmallRadius, pitch * RadiusToPitch), (room - name - RowGap) / height);
            if (radius <= best.Radius)
            {
                continue;
            }
            float distance = Mathf.Min(room, radius * height + name + LargestRowGap);
            float free = Bottom - top - rows * distance;
            float first = top + (free + distance - name) / 2f;
            best = new Rows(columns, pitch, radius, first, distance);
        }
        return best;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteRoom.SetText))]
    private static void AfterSetText(NRestSiteRoom __instance)
    {
        RichTextLabel description = __instance.GetNode<RichTextLabel>("%Description");
        ColorRect sheet = description.GetNode<ColorRect>(Paper.NodeName);
        float width = Mathf.Max(MinWidth, description.GetContentWidth() + Padding.X * 2f);
        sheet.Size = new Vector2(width, description.GetContentHeight() + Padding.Y * 2f);
        sheet.Position = new Vector2((description.Size.X - width) / 2f, -Padding.Y);
    }

    /// <summary>Vanilla darkens the characters when the fire goes out. There is no fire on the table.</summary>
    [HarmonyPostfix]
    [HarmonyPatch("ExtinguishFireIfAble")]
    private static void AfterFire(List<Control> ____characterContainers)
    {
        foreach (Control container in ____characterContainers)
        {
            container.Modulate = Colors.White;
        }
    }
}

/// <summary>The first hint about rest sites goes below the names of the options, which are drawn in front of it.</summary>
[HarmonyPatch(typeof(NRestSiteFtue), nameof(NRestSiteFtue._Ready))]
internal static class RestHintPatch
{
    private const float Down = 66f;

    private static void Postfix(NRestSiteFtue __instance) =>
        __instance.GetNode<Control>("FtuePopup").Position += new Vector2(0f, Down);
}
