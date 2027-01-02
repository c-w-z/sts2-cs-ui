using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace CsUi;

/// <summary>
/// What other mods put around the relics of the vanilla bar, for example a window in which they scroll. On the table the
/// relics lie outside of it, so there it neither cuts them off, nor is drawn, nor takes the pointer.
/// </summary>
internal static class RelicFrame
{
    private readonly record struct Look(
        Control Frame, bool Clips, Control.MouseFilterEnum Filter, Color SelfModulate, ScrollContainer.ScrollMode Scrolling);

    private static readonly List<Look> Frames = new();
    private static readonly List<(CanvasItem Part, Color Modulate)> Parts = new();

    /// <summary>The child of the interface that the relics are in. Without other mods it is the relics themselves.</summary>
    public static Control Of(NGlobalUi ui)
    {
        Control frame = ui.RelicInventory;
        while (frame.GetParent() is Control parent && parent != ui)
        {
            frame = parent;
        }
        return frame;
    }

    /// <summary>Forgets the interface of the last run.</summary>
    public static void Reset()
    {
        Frames.Clear();
        Parts.Clear();
    }

    public static void SetOnTable(NRelicInventory relics, bool isOnTable)
    {
        foreach (Look look in Frames)
        {
            (look.Frame.ClipContents, look.Frame.MouseFilter, look.Frame.SelfModulate) = (look.Clips, look.Filter, look.SelfModulate);
            if (look.Frame is ScrollContainer scroll)
            {
                scroll.VerticalScrollMode = look.Scrolling;
            }
        }
        foreach ((CanvasItem part, Color modulate) in Parts)
        {
            if (GodotObject.IsInstanceValid(part))
            {
                part.Modulate = modulate;
            }
        }
        Reset();
        if (!isOnTable)
        {
            return;
        }
        Control inner = relics;
        while (inner.GetParent() is Control frame and not NGlobalUi)
        {
            ScrollContainer? scroll = frame as ScrollContainer;
            Frames.Add(new Look(
                frame, frame.ClipContents, frame.MouseFilter, frame.SelfModulate, scroll?.VerticalScrollMode ?? default));
            frame.ClipContents = false;
            frame.MouseFilter = Control.MouseFilterEnum.Ignore;
            frame.SelfModulate = Colors.Transparent;
            if (scroll != null)
            {
                // The relics would move with it until the next frame.
                scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Disabled;
            }
            foreach (Node child in frame.GetChildren())
            {
                if (child != inner && child is CanvasItem part)
                {
                    Parts.Add((part, part.Modulate));
                    part.Modulate = Colors.Transparent;
                }
            }
            inner = frame;
        }
    }
}
