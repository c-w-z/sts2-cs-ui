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
    // Stage pixels from the middle of the screen. A few options lie in one row, more of them in two.
    private const int LongestRow = 4;
    private const float OneRow = 2f;
    private const float FarRow = -100f;
    private const float NearRow = 104f;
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
        Vector2 middle = layout.Choices.Size / 2f;
        float questionRow = middle.Y - HeaderUp;
        layout.Question.Transform = TableView.LyingAt(new Vector2(TableView.PanAt(questionRow), questionRow)).Translated(middle);
        Control description = layout.Description;
        description.Position = description.Position with
        {
            X = middle.X - description.Size.X / 2f + TableView.PanAt(DescriptionTop),
        };
        foreach (RestSeat seat in layout.Seats)
        {
            seat.Place(middle);
        }

        NRestSiteButton[] buttons =
        [
            .. layout.Choices.GetChildren().OfType<NRestSiteButton>().Where(button => !button.IsQueuedForDeletion()),
        ];
        bool isOneRow = buttons.Length <= LongestRow;
        int columns = isOneRow ? buttons.Length : (buttons.Length + 1) / 2;
        float pitch = isOneRow ? LargePitch : Mathf.Min(SmallPitch, WidestRow / columns);
        float radius = isOneRow ? LargeRadius : Mathf.Min(SmallRadius, pitch * RadiusToPitch);
        for (int i = 0; i < buttons.Length; i++)
        {
            bool isFar = i < columns;
            float row = isOneRow ? OneRow : isFar ? FarRow : NearRow;
            int inRow = isFar ? columns : buttons.Length - columns;
            float x = (i % columns - (inRow - 1) / 2f) * pitch;
            float first = isOneRow ? OneRow : FarRow;
            Vector2 stage = new(TableView.Towards(x, first, row) + TableView.PanAt(row), row);
            RestVerbs.VerbOf(buttons[i])?.Place(stage, TableView.Towards(radius, first, row), pitch - NameGap, -middle);
        }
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
