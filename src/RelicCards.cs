using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Lays the relics as small cards along the far side of the table during a fight. They are the vanilla relic buttons
/// with a card behind the icon, so counters, flashes, hover tips and clicks keep working. They go back to the vanilla
/// list whenever another screen covers the fight.
/// Relics as small cards. They are the vanilla relic buttons with a card behind the icon, so counters, flashes, hover
/// tips and clicks keep working.
/// </summary>
[HarmonyPatch]
internal static class RelicCards
{
    // Match relic_card.gdshader.
    private static readonly Vector2 CardSize = new(92f, 134f);
    private const float CardMargin = 10f;

    private static readonly Vector2 IconPosition = new(12f, 9f);
    private static readonly Rect2 NameRect = new(4f, 87f, 84f, 43f);
    private const int NameSize = 22;

    // The row of cards, from the top of the screen and from its center.
    private const float Row = 161f;
    private const float RowHalfWidth = 824f;
    private const float Spacing = 101f;

    private const float LiftedScale = 1.15f;
    private const float LiftSpeed = 9f;
    private const float TipGap = 8f;

    private static readonly Color NameColor = new("1c1a16");

    private static readonly ConditionalWeakTable<NRelicInventoryHolder, Face> Faces = new();
    private static bool _isOnTable;
    private static readonly Color VanillaOutline = new(0f, 0f, 0f, 0.501961f);

    private sealed class Face
    {
        public required ColorRect Card { get; init; }
        public bool IsHeld { get; set; }
        public float Lift { get; set; }
    }
    private static readonly ConditionalWeakTable<NRelicInventoryHolder, Relic> Relics = new();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicInventory), nameof(NRelicInventory._Ready))]
    private static void AfterReady(NRelicInventory __instance)
    {
        _isOnTable = false;
        SceneTree tree = __instance.GetTree();
        void Update() => RelicCards.Update(__instance, (float)tree.Root.GetProcessDeltaTime());
        tree.ProcessFrame += Update;
        __instance.TreeExiting += () => tree.ProcessFrame -= Update;
        // The container lays out its children first and then tells about it.
        __instance.SortChildren += () => Arrange(__instance);
    }
    private sealed record Relic(SmallCard Card, Material VanillaIcon, ShaderMaterial PrintedIcon);

    private static void Update(NRelicInventory inventory, float delta)
    public static void SetOnTable(NRelicInventory inventory, bool isOnTable)
    {
        bool isOnTable = NCombatRoom.Instance is { } room && TablePatch.HasFarSide(room)
            && ActiveScreenContext.Instance.IsCurrent(room);
        if (isOnTable != _isOnTable)
        {
            _isOnTable = isOnTable;
            inventory.QueueSort();
            // The list of other players hangs below the relics.
            inventory.EmitSignal(NRelicInventory.SignalName.RelicsChanged);
        }
        if (!isOnTable)
        {
            return;
        }
        Vector2 lying = LyingScale(inventory);
        foreach (NRelicInventoryHolder holder in inventory.RelicNodes)
        {
            if (!Faces.TryGetValue(holder, out Face? face) || !face.Card.Visible)
            foreach (NRelicInventoryHolder holder in inventory.RelicNodes)
            {
                continue;
                if (Relics.TryGetValue(holder, out Relic? relic) && relic.Card.IsShown)
                {
                    PutBack(holder, relic);
                }
            }
            face.Lift = Mathf.MoveToward(face.Lift, face.IsHeld ? 1f : 0f, delta * LiftSpeed);
            holder.Scale = lying.Lerp(Vector2.One * LiftedScale, face.Lift);
            holder.ZIndex = face.Lift > 0f ? 1 : 0;
            Vector2 middle = holder.GetGlobalTransform() * (holder.Size / 2f);
            TableView.Shear(holder, TableView.ShearAt(TableView.ToStage(holder, middle)) * (1f - face.Lift), holder.Size.Y / 2f);
        }
        inventory.QueueSort();
        // The list of other players hangs below the relics.
        inventory.EmitSignal(NRelicInventory.SignalName.RelicsChanged);
    }

    private static Vector2 LyingScale(CanvasItem node) =>
        TableView.Lying(1f, TableView.ToStage(node, new Vector2(0f, Row)).Y);

    /// <summary>Lays out the cards in one row, which overlap when there are many.</summary>
    private static void Arrange(NRelicInventory inventory)
    public static void Update(NRelicInventory inventory, float delta)
    {
        int count = inventory.RelicNodes.Count;
        float spacing = Mathf.Min(Spacing, (RowHalfWidth * 2f - CardSize.X) / Mathf.Max(count - 1, 1));
        float left = inventory.GetViewportRect().Size.X / 2f - RowHalfWidth;
        for (int i = 0; i < count; i++)
        if (!FarSide.IsOnTable)
        {
            return;
        }
        for (int i = 0; i < inventory.RelicNodes.Count; i++)
        {
            NRelicInventoryHolder holder = inventory.RelicNodes[i];
            if (!holder.IsNodeReady())
            {
                continue;
            }
            SetFace(holder, _isOnTable);
            if (_isOnTable)
            if (!Relics.TryGetValue(holder, out Relic? relic))
            {
                holder.Size = CardSize;
                holder.PivotOffset = CardSize / 2f;
                // The inventory slides away for other screens, so the cards are placed for where it rests.
                holder.Position = new Vector2(left + i * spacing, Row - CardSize.Y / 2f) - inventory.GetDefaultPosition();
                relic = Make(holder);
                Relics.Add(holder, relic);
            }
            if (!relic.Card.IsShown)
            {
                LayOut(holder, relic);
            }
            relic.Card.Lie(FarSide.PlaceOfRelic(i), FarSide.Scale, delta);
        }
    }

    private static void SetFace(NRelicInventoryHolder holder, bool isCard)
    public static SmallCard? CardOf(NRelicInventoryHolder holder) =>
        Relics.TryGetValue(holder, out Relic? relic) ? relic.Card : null;

    private static Relic Make(NRelicInventoryHolder holder)
    {
        if (!Faces.TryGetValue(holder, out Face? face))
        {
            if (!isCard)
            {
                return;
            }
            face = MakeFace(holder);
            Faces.Add(holder, face);
        }
        if (face.Card.Visible == isCard)
        {
            return;
        }
        face.Card.Visible = isCard;
        face.Lift = 0f;
        holder.Relic.Position = isCard ? IconPosition : Vector2.Zero;
        if (!isCard)
        {
            holder.Scale = Vector2.One;
            holder.PivotOffset = holder.CustomMinimumSize / 2f;
            holder.ZIndex = 0;
        }
        RelicModel model = holder.Relic.Model;
        Color color = PrintColor(model.Rarity);
        SmallCard card = new(holder, holder.GetNode<Label>("%AmountLabel").GetThemeFont("font"));
        card.Print(model.Title.GetFormattedText(), color, SmallCard.Pattern.Rings);
        holder.Focused += _ => card.IsHeld = true;
        holder.Unfocused += _ => card.IsHeld = false;
        return new Relic(card, holder.Relic.Icon.Material, SmallCard.IconPrint(color));
    }

    private static Face MakeFace(NRelicInventoryHolder holder)
    private static void LayOut(NRelicInventoryHolder holder, Relic relic)
    {
        RelicModel relic = holder.Relic.Model;
        ShaderMaterial material = new() { Shader = Skin.RelicCard };
        material.SetShaderParameter("flat_color", PrintColor(relic.Rarity));
        ColorRect card = new()
        {
            Name = "CsUiCard",
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -Vector2.One * CardMargin,
            Size = CardSize + Vector2.One * CardMargin * 2f,
            Visible = false,
        };
        holder.AddChild(card);
        holder.MoveChild(card, 0);
        relic.Card.IsShown = true;
        holder.Relic.Position = SmallCard.PrintMiddle - holder.Relic.Size / 2f;
        SetIcon(holder.Relic, relic.PrintedIcon, Skin.Ink);
    }

        MegaLabel name = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = NameRect.Position + Vector2.One * CardMargin,
            Size = NameRect.Size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxFontSize = NameSize,
        };
        name.AddThemeFontOverride("font", holder.GetNode<Label>("%AmountLabel").GetThemeFont("font"));
        name.AddThemeColorOverride("font_color", NameColor);
        name.AddThemeConstantOverride("line_spacing", -4);
        card.AddChild(name);
        name.ApplyLocaleFontSubstitution(FontType.Bold, "font");
        name.SetTextAutoSize(relic.Title.GetFormattedText());
    private static void PutBack(NRelicInventoryHolder holder, Relic relic)
    {
        relic.Card.IsShown = false;
        holder.Relic.Position = Vector2.Zero;
        holder.Scale = Vector2.One;
        holder.PivotOffset = holder.CustomMinimumSize / 2f;
        holder.ZIndex = 0;
        SetIcon(holder.Relic, relic.VanillaIcon, VanillaOutline);
    }

        Face face = new() { Card = card };
        holder.Focused += _ => face.IsHeld = true;
        holder.Unfocused += _ => face.IsHeld = false;
        return face;
    private static void SetIcon(NRelic relic, Material material, Color outline)
    {
        relic.Icon.Material = material;
        // Vanilla keeps the state of a relic in the material.
        relic.Model.UpdateTexture(relic.Icon);
        relic.Outline.SelfModulate = outline;
    }

    private static Color PrintColor(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Common => new Color("7fa3ad"),
        RelicRarity.Uncommon => new Color("18b4cf"),
        RelicRarity.Rare => new Color("e2b81c"),
        RelicRarity.Shop => new Color("e0873a"),
        RelicRarity.Event => new Color("35b57c"),
        RelicRarity.Ancient => new Color("a452f2"),
        _ => new Color("a8a48f"),
        RelicRarity.Common => new Color("6f93a6"),
        RelicRarity.Uncommon => new Color("1fa9c9"),
        RelicRarity.Rare => new Color("d9ab14"),
        RelicRarity.Shop => new Color("dd7a2e"),
        RelicRarity.Event => new Color("2fae74"),
        RelicRarity.Ancient => new Color("9a48e8"),
        _ => new Color("938d74"),
    };

    /// <summary>The list of other players starts here, and so do some parts of the map.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicInventory), nameof(NRelicInventory.GetBottomOfInventory))]
    private static void AfterGetBottom(NRelicInventory __instance, ref Vector2 __result)
    {
        if (_isOnTable && __instance.RelicNodes.Count > 0)
        {
            __result.Y = Row + CardSize.Y * LyingScale(__instance).Y / 2f;
        }
    }
}

    /// <summary>Moves the tips below the card that is held up.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
    private static void AfterAlignTips(NRelic relic, Control ____textHoverTipContainer, Control ____cardHoverTipContainer)
/// <summary>Moves the tips of a relic below the card that is held up.</summary>
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
internal static class RelicTipPatch
{
    private static void Postfix(NRelic relic, Control ____textHoverTipContainer, Control ____cardHoverTipContainer)
    {
        if (!_isOnTable || relic.GetParent() is not NRelicInventoryHolder)
        if (FarSide.IsOnTable && relic.GetParent() is NRelicInventoryHolder holder && RelicCards.CardOf(holder) is { } card)
        {
            Vector2 down = new(0f, card.BelowHeld.Y - ____textHoverTipContainer.GlobalPosition.Y);
            ____textHoverTipContainer.GlobalPosition += down;
            ____cardHoverTipContainer.GlobalPosition += down;
        }
        float down = Row + CardSize.Y * LiftedScale / 2f + TipGap - ____textHoverTipContainer.GlobalPosition.Y;
        ____textHoverTipContainer.GlobalPosition += new Vector2(0f, down);
        ____cardHoverTipContainer.GlobalPosition += new Vector2(0f, down);
    }
}
