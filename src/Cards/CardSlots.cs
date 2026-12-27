using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Creatures act like Cultist Simulator verbs: a window opens at the one a card is about to be played on, with text about
/// it and a slot where the card rests while it resolves. Only the looks change; the vanilla code still decides what is
/// targeted and played.
/// </summary>
internal static class CardSlots
{
    // Windows are raised from the table towards the player, so that their text is easy to read.
    private static float Lean => WindowStyle.Lean.Value;

    private static float CardScale => CardDrag.HeldScale * WindowStyle.Size.Value;
    private static float WindowScale => CardScale / 0.58f;
    private const float Gap = 14f;

    // The highest that windows open.
    private const float TopMargin = 96f;

    // How far intent icons reach above their container.
    private const float IntentHeight = 44f;

    // Seconds a slot stays open without a card, which covers the time between letting go of a card and it resolving.
    private const double Linger = 0.25;
    private const float OpenSpeed = 7f;
    private const float HideSpeed = 8f;

    // Match card_slot.gdshader. Measured on the window, before the table's angle flattens it.
    private static bool HasText => WindowStyle.Text.Value > 0f;
    private static float HalfWidth => HasText ? 212f : 102f;
    private static Vector2 WindowSize => new Vector2(2f * HalfWidth, 330f) * WindowScale;
    private static Vector2 SlotCenter => new Vector2(102f - HalfWidth, 17f) * WindowScale;
    private static Rect2 TitleRect =>
        new(new Vector2(50f - HalfWidth, -163f) * WindowScale, new Vector2(2f * HalfWidth - 74f, 34f) * WindowScale);
    private static Rect2 TextRect => new(new Vector2(12f, -104f) * WindowScale, new Vector2(178f, 238f) * WindowScale);
    private static int FontSize => Mathf.RoundToInt(25f * WindowStyle.Size.Value);

    // The slots for energy are in a column that the window grows by on its left side, where energy comes from.
    private static float ColumnWidth => 104f * WindowScale;
    private static float ColumnMiddle => (-44f - HalfWidth) * WindowScale;
    private static float ColumnHeight => 270f * WindowScale;
    private static float EnergyPitch => 126f * WindowScale;
    private static float EnergyScale => WindowStyle.Size.Value;
    private const float ColumnSpeed = 9f;

    // Room for the shadow, the corner tile, the lean of the window and the column.
    private static readonly Vector2 WindowMargin = new(280f, 70f);

    private static readonly StringName CenterParameter = "center";
    private static readonly StringName ColumnParameter = "column";
    private static readonly StringName ColumnSlotsParameter = "column_slots";

    private static readonly List<Slot> Slots = new();
    private static TableDrag? _drag;
    private static float _shown = 1f;

    private sealed class Slot
    {
        public required NCreature Creature { get; init; }
        public required ColorRect Panel { get; init; }
        public required Control Title { get; init; }
        public required Control Text { get; init; }
        public NCard? Card { get; set; }
        public double TimeLeft { get; set; }
        public float Openness { get; set; }
        public Payment? Payment { get; set; }

        /// <summary>How many slots for energy there are, and how much of their column is open.</summary>
        public int EnergySlots { get; set; }
        public float Column { get; set; }
    }

    private static Slot? Find(NCreature creature)
    {
        foreach (Slot slot in Slots)
        {
            if (slot.Creature == creature)
            {
                return slot;
            }
        }
        return null;
    }

    private static float ColumnOf(NCreature creature) => Find(creature) is { EnergySlots: > 0 } ? ColumnWidth : 0f;

    /// <summary>The creature whose slot a card belongs in. Null for cards without a single place, such as area attacks.</summary>
    public static NCreature? CreatureFor(CardModel card)
    {
        Creature? creature = card.TargetType switch
        {
            TargetType.AnyEnemy or TargetType.AnyAlly or TargetType.AnyPlayer => card.CurrentTarget,
            TargetType.Self or TargetType.None => card.Owner.Creature,
            TargetType.Osty => card.Owner.Osty,
            // Mods add targets such as their own summons.
            _ => card.TargetType.IsSingleTarget() ? card.CurrentTarget : null,
        };
        return creature == null ? null : NCombatRoom.Instance?.GetCreatureNode(creature);
    }

    /// <summary>The slot of a card that is being played, or null when it keeps its vanilla place.</summary>
    public static NCreature? CreatureForPlayed(NCard? card) =>
        card?.Model is { Pile.Type: PileType.Play } model && CombatManager.Instance.IsInProgress && LocalContext.IsMine(model)
            ? CreatureFor(model)
            : null;

    /// <summary>
    /// Windows open over the upper part of a creature, or above its intents: <see cref="WindowStyle"/>. The text of a window
    /// says the same as the intents that it covers.
    /// </summary>
    public static Vector2 CenterOf(NCreature creature)
    {
        Rect2 body = creature.Hitbox.GetGlobalRect();
        float cover = WindowStyle.Cover.Value;
        float bottom = cover < 0f ? BodyOf(creature).Position.Y : body.Position.Y + body.Size.Y * cover;
        float width = creature.GetViewportRect().Size.X;
        Vector2 half = HalfSizeAt(creature, bottom);
        float x = Mathf.Clamp(body.GetCenter().X, half.X + ColumnOf(creature) + Gap * 2f, width - half.X - Gap * 2f);
        return new Vector2(x, Mathf.Max(bottom - half.Y, TopMargin + Gap + half.Y));
    }

    /// <summary>A creature with its intents, on the screen.</summary>
    public static Rect2 BodyOf(NCreature creature)
    {
        Rect2 body = creature.Hitbox.GetGlobalRect();
        return creature.Entity.Side == CombatSide.Enemy || creature.IntentContainer.GetChildCount() > 0
            ? body.Expand(new Vector2(body.Position.X, creature.IntentContainer.GlobalPosition.Y - IntentHeight))
            : body;
    }

    private static Vector2 HalfSizeAt(NCreature creature, float y) =>
        WindowSize / 2f * new Vector2(1f, FlatnessAt(TableView.ToStage(creature, new Vector2(0f, y)).Y));

    private static float FlatnessAt(float row) => Mathf.Lerp(1f, TableView.FlatnessAt(row), Lean);

    private static float ShearAt(Vector2 stage) => TableView.ShearAt(stage) * Lean;

    /// <summary>Where the card lies in the window.</summary>
    public static Vector2 CardPositionOf(NCreature creature) => PlaceIn(creature, SlotCenter);

    /// <summary>A place in the window, measured from its middle before the table's angle flattens it.</summary>
    private static Vector2 PlaceIn(NCreature creature, Vector2 at)
    {
        Vector2 center = CenterOf(creature);
        Vector2 stage = TableView.ToStage(creature, center);
        float down = at.Y * FlatnessAt(stage.Y);
        return center + new Vector2(at.X + ShearAt(stage + new Vector2(at.X, 0f)) * down, down);
    }

    /// <summary>Where one of several cards with energy lies in the window. Matches card_slot.gdshader.</summary>
    public static (Vector2 Place, Vector2 Scale, float Shear) EnergySlotOf(NCreature creature, int slot, int slots)
    {
        float pitch = Mathf.Min(EnergyPitch, ColumnHeight / slots);
        Vector2 place = PlaceIn(creature, new Vector2(ColumnMiddle, SlotCenter.Y + (slot - (slots - 1) / 2f) * pitch));
        return (place, LyingInWindow(creature, EnergyScale * pitch / EnergyPitch), ShearAt(TableView.ToStage(creature, place)));
    }

    public static Vector2 CardScaleOf(NCreature creature) => LyingInWindow(creature, CardScale);

    /// <summary>The scale of something flat in the window of a creature.</summary>
    public static Vector2 LyingInWindow(NCreature creature, float scale) =>
        new(scale, scale * FlatnessAt(TableView.ToStage(creature, CenterOf(creature)).Y));

    /// <summary>The scale of something that fills the slot, if it would do so on the window as it is drawn in its shader.</summary>
    public static Vector2 FillSlot(NCreature creature, float scale) => LyingInWindow(creature, scale * WindowScale);

    public static float ShearOf(NCreature creature) => ShearAt(TableView.ToStage(creature, CardPositionOf(creature)));

    /// <summary>The slot, the creature and everything between them.</summary>
    public static Rect2 AreaOf(NCreature creature)
    {
        Vector2 center = CenterOf(creature);
        Vector2 half = HalfSizeAt(creature, center.Y);
        Vector2 column = new(ColumnOf(creature), 0f);
        return new Rect2(center - half - column, half * 2f + column).Merge(creature.Hitbox.GetGlobalRect());
    }

    public static void StartDrag(TableDrag drag)
    {
        EndDrag();
        _drag = drag;
    }

    public static void EndDrag()
    {
        _drag?.End();
        _drag = null;
    }

    public static TableDrag? Drag => _drag;

    /// <summary>
    /// Opens a slot, or keeps it open. Closes by itself soon after the last call. A card is either already played, or held
    /// over the creature and shows what it would cost.
    /// </summary>
    public static void Open(NCreature creature, NCard? played = null, CardModel? held = null)
    {
        Slot? slot = Find(creature);
        if (slot == null)
        {
            slot = Create(creature);
            Slots.Add(slot);
        }
        slot.Card = played ?? slot.Card;
        slot.TimeLeft = Linger;
        if (held != null && slot.Payment?.Card != held)
        {
            SetPayment(slot, TakePayment(held) ?? EnergyCards.Offer(held));
        }
        else if (played?.Model is { } model && slot.Payment?.Card != model && EnergyCards.TakeSpent(model) is { } spent)
        {
            SetPayment(slot, spent);
        }
    }

    private static void SetPayment(Slot slot, Payment payment)
    {
        slot.Payment?.End();
        slot.Payment = payment;
        slot.EnergySlots = payment.Count > 0 ? payment.Count : slot.EnergySlots;
    }

    /// <summary>The energy goes along when a card is moved from one creature to another.</summary>
    private static Payment? TakePayment(CardModel card)
    {
        if (Slots.Find(slot => slot.Payment?.Card == card) is not { } old)
        {
            return null;
        }
        Payment? payment = old.Payment;
        old.Payment = null;
        return payment;
    }

    /// <summary>The energy for a card is spent now. Returns false if none of it lies in a window.</summary>
    public static bool Pay(CardModel card)
    {
        if (Slots.Find(slot => slot.Payment?.Card == card)?.Payment is not { } payment)
        {
            return false;
        }
        payment.Spend();
        return true;
    }

    private static Slot Create(NCreature creature)
    {
        Vector2 size = WindowSize + WindowMargin * 2f;
        ShaderMaterial material = new() { Shader = Skin.CardSlot };
        material.SetShaderParameter("size", size);
        material.SetShaderParameter("half_width", HalfWidth);
        material.SetShaderParameter("scale", WindowScale);
        material.SetShaderParameter("lean", Lean);
        material.SetShaderParameter("flat_color", CreatureBases.ColorOf(creature));
        ColorRect panel = new()
        {
            Name = "CsUiSlot",
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = size,
            PivotOffset = size / 2f,
            Modulate = Colors.Transparent,
        };

        Label nameplate = creature.GetNode<Label>("%HealthBar/%NameplateLabel");
        Font font = nameplate.GetThemeFont("font");
        Label title = new()
        {
            Text = creature.Entity.Name,
            Size = TitleRect.Size,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        title.AddThemeFontOverride("font", font);
        title.AddThemeFontSizeOverride("font_size", FontSize);
        title.AddThemeColorOverride("font_color", Skin.LightTitle);
        panel.AddChild(title);

        MegaRichTextLabel text = new()
        {
            Size = TextRect.Size,
            BbcodeEnabled = true,
            ScrollActive = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxFontSize = FontSize,
            Visible = HasText,
        };
        text.AddThemeFontOverride("normal_font", font);
        text.AddThemeFontOverride("bold_font", font);
        text.AddThemeFontOverride("italics_font", font);
        text.AddThemeColorOverride("default_color", Skin.LightText);
        panel.AddChild(text);
        text.SetTextAutoSize(WindowText.For(creature.Entity));

        NCombatRoom.Instance!.CombatVfxContainer.AddChild(panel);
        Layers.Put(panel, Layers.Windows);
        return new Slot { Creature = creature, Panel = panel, Title = title, Text = text };
    }

    /// <summary>Forgets everything when the combat UI goes away.</summary>
    public static void Clear()
    {
        _drag = null;
        Slots.Clear();
    }

    public static void Update(float delta)
    {
        if (_drag != null && !_drag.Update(delta))
        {
            EndDrag();
        }

        Control? played = NCombatRoom.Instance?.Ui.PlayContainer;
        _shown = Mathf.MoveToward(_shown, IsHidden() ? 0f : 1f, delta * HideSpeed);
        if (played != null)
        {
            played.Modulate = new Color(1f, 1f, 1f, _shown);
        }
        for (int i = Slots.Count - 1; i >= 0; i--)
        {
            Slot slot = Slots[i];
            if (!GodotObject.IsInstanceValid(slot.Panel))
            {
                slot.Payment?.End();
                Slots.RemoveAt(i);
                continue;
            }
            if (!GodotObject.IsInstanceValid(slot.Card) || played == null || slot.Card!.GetParent() != played)
            {
                slot.Card = null;
            }
            // The card that wins the fight is never taken away. Vanilla only fades it out.
            slot.TimeLeft = slot.Card != null && CombatManager.Instance.IsInProgress ? Linger : slot.TimeLeft - delta;
            slot.Openness = Mathf.MoveToward(slot.Openness, slot.TimeLeft > 0 ? 1f : 0f, delta * OpenSpeed);
            slot.Column = Mathf.MoveToward(slot.Column, slot.EnergySlots > 0 ? 1f : 0f, delta * ColumnSpeed);
            if (slot.TimeLeft <= 0)
            {
                slot.Payment?.End();
                slot.Payment = null;
            }
            if (slot.Openness <= 0f && slot.TimeLeft <= 0)
            {
                slot.Panel.QueueFree();
                Slots.RemoveAt(i);
                continue;
            }
            Draw(slot);
            if (GodotObject.IsInstanceValid(slot.Creature) && slot.Creature.IsInsideTree())
            {
                slot.Payment?.Update(slot.Creature, _shown, delta);
            }
        }
    }

    /// <summary>
    /// Windows and what lies in them make room while the player chooses cards, or looks at something else than the fight.
    /// </summary>
    private static bool IsHidden() => NCombatRoom.Instance is not { } room
        || room.Ui.Hand.IsInCardSelection
        || !(ActiveScreenContext.Instance.IsCurrent(room) || FarSide.IsPeeking);

    private static void Draw(Slot slot)
    {
        float eased = 1f - Mathf.Pow(1f - slot.Openness, 3f);
        slot.Panel.Modulate = new Color(1f, 1f, 1f, eased * _shown);
        slot.Panel.Scale = Vector2.One * Mathf.Lerp(0.8f, 1f, eased);
        // A creature that dies leaves its slot where it was.
        if (!GodotObject.IsInstanceValid(slot.Creature) || !slot.Creature.IsInsideTree())
        {
            return;
        }
        Vector2 center = CenterOf(slot.Creature);
        Vector2 stage = TableView.ToStage(slot.Creature, center);
        slot.Panel.GlobalPosition = center - slot.Panel.Size / 2f * slot.Panel.Scale;
        ShaderMaterial material = (ShaderMaterial)slot.Panel.Material;
        material.SetShaderParameter(CenterParameter, stage);
        float column = 1f - Mathf.Pow(1f - slot.Column, 3f);
        material.SetShaderParameter(ColumnParameter, column);
        material.SetShaderParameter(ColumnSlotsParameter, slot.EnergySlots);
        // The title moves along with the corner of the window.
        float grown = ColumnWidth * column;
        LayOnWindow(slot, slot.Title, TitleRect with { Position = TitleRect.Position - new Vector2(grown, 0f) }, stage);
        LayOnWindow(slot, slot.Text, TextRect, stage);
        CardTilt.Lean(slot.Card, ShearOf(slot.Creature));
    }

    private static void LayOnWindow(Slot slot, Control part, Rect2 rect, Vector2 window)
    {
        part.Scale = new Vector2(1f, FlatnessAt(window.Y));
        part.Position = slot.Panel.Size / 2f + rect.Position * part.Scale;
        // Every part leans like the line through its own middle.
        float x = window.X + rect.GetCenter().X;
        TableView.Shear(part, ShearAt(new Vector2(x, window.Y)), -rect.Position.Y);
    }
}
