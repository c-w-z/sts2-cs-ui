using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// Every kind of energy is a small card with its amount, on the left of the hand. A card that is about to be played pays
/// with small cards that go to slots in the window of the creature. The vanilla counters stay in their places, invisible,
/// for their tips and for other mods.
/// </summary>
[HarmonyPatch]
internal static class EnergyCards
{
    // The middle of the first card, from the bottom left corner of the screen: above the draw pile.
    private static readonly Vector2 Corner = new(104f, 268f);

    // Seconds that a card needs to get back when the player did not play after all.
    private const float ReturnTime = 0.35f;

    /// <summary>How many places the energy takes in its row. Other cards can follow in the same row.</summary>
    public static int Count => Kinds.Count(kind => kind.IsAlive && kind.IsShown);

    /// <summary>The middle of a place in the row of the energy, in stage pixels.</summary>
    public static Vector2 PlaceAt(int index, Vector2 view)
    {
        float row = view.Y / 2f - Corner.Y;
        return new Vector2(Corner.X - view.X / 2f + index * CardRows.PitchAt(row, CardRows.Pitch), row);
    }

    private static readonly List<EnergyKind> Kinds = new();
    private static readonly List<(PaidCard Card, float TimeLeft)> Returning = new();
    private static NEnergyCounter? _counter;
    private static (CardModel Card, List<(EnergyKind, int)> Costs)? _spent;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi.Activate))]
    private static void AfterActivate(
        NCombatUi __instance, CombatState state, NEnergyCounter ____energyCounter, NStarCounter ____starCounter)
    {
        Clear();
        Player player = LocalContext.GetMe(state)!;
        PlayerCombatState energy = player.PlayerCombatState!;
        _counter = ____energyCounter;
        // The counter of the stars is a child of this one.
        ____energyCounter.Modulate = Colors.Transparent;
        Texture2D orb = ResourceLoader.Load<Texture2D>(player.Character.CardPool.EnergyIconPath);
        Kinds.Add(new EnergyKind(
            __instance, ____energyCounter.GetParent<Control>(), ____energyCounter.Size, () => orb,
            () => energy.Energy, amount => $"{amount}/{energy.MaxEnergy}", card => VanillaCosts(card).Energy) { IsMain = true });
        Kinds.Add(new EnergyKind(
            __instance, ____starCounter, ____starCounter.Size, () => PictureOf(____starCounter),
            () => energy.Stars, amount => $"{amount}", card => VanillaCosts(card).Stars));
        ModResources.Find(__instance, player, Kinds.Add);
    }

    /// <summary>Forgets everything when the combat UI goes away.</summary>
    public static void Clear()
    {
        Kinds.Clear();
        Returning.Clear();
        _counter = null;
        _spent = null;
    }

    /// <summary>Some mods hide the picture of the stars and add one of their own.</summary>
    private static Texture2D? PictureOf(Control counter) =>
        counter.GetChildren().OfType<TextureRect>().LastOrDefault(picture => picture is { Visible: true, Texture: not null })?.Texture;

    /// <summary>What vanilla is going to spend. Matches CardModel.SpendResources.</summary>
    private static (int Energy, int Stars) VanillaCosts(CardModel card)
    {
        int energy = card.EnergyCost.GetAmountToSpend();
        int stars = Math.Max(0, card.GetStarCostWithModifiers());
        int available = card.Owner.PlayerCombatState?.Energy ?? 0;
        if (energy > available && card.CombatState is { } combat && Hook.ShouldPayExcessEnergyCostWithStars(combat, card.Owner))
        {
            stars += (energy - available) * 2;
            energy = available;
        }
        return (energy, stars);
    }

    private static List<(EnergyKind, int)> CostsOf(CardModel card)
    {
        List<(EnergyKind, int)> costs = new();
        foreach (EnergyKind kind in Kinds)
        {
            if (kind.IsAlive && kind.CostOf(card) is > 0 and var cost)
            {
                costs.Add((kind, cost));
            }
        }
        return costs;
    }

    /// <summary>The energy for a card that is held over a creature.</summary>
    public static Payment Offer(CardModel card) => new(card, CostsOf(card), isSpent: false);

    /// <summary>The energy for a card that was played without holding it over a creature, or null when it was free.</summary>
    public static Payment? TakeSpent(CardModel card)
    {
        if (_spent is not { } spent || spent.Card != card)
        {
            return null;
        }
        _spent = null;
        return new Payment(card, spent.Costs, isSpent: true);
    }

    public static void PutBack(PaidCard card) => Returning.Add((card, ReturnTime));

    // Runs before the energy is gone.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
    private static void BeforeSpend(CardModel __instance)
    {
        if (Kinds.Count > 0 && LocalContext.IsMine(__instance) && !CardSlots.Pay(__instance))
        {
            _spent = (__instance, CostsOf(__instance));
        }
    }

    /// <summary>Runs every frame of a fight.</summary>
    public static void Update(float delta)
    {
        if (!GodotObject.IsInstanceValid(_counter) || !_counter!.IsInsideTree())
        {
            return;
        }
        Vector2 view = _counter.GetViewportRect().Size;
        // Vanilla slides its counter in and out.
        Vector2 origin = view / 2f + _counter.Position;
        int index = 0;
        foreach (EnergyKind kind in Kinds)
        {
            if (kind.IsAlive)
            {
                kind.Update(origin + PlaceAt(index, view), delta);
                index += kind.IsShown ? 1 : 0;
            }
        }
        for (int i = Returning.Count - 1; i >= 0; i--)
        {
            (PaidCard card, float timeLeft) = Returning[i];
            Returning[i] = (card, timeLeft - delta);
            if (timeLeft <= 0f || !card.Return(delta))
            {
                card.Land();
                card.Remove();
                Returning.RemoveAt(i);
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEnergyCounter), "OnHovered")]
    private static void AfterEnergyHovered(NEnergyCounter __instance) => TipPlace.Above(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NStarCounter), "OnHovered")]
    private static void AfterStarsHovered(NStarCounter __instance) => TipPlace.Above(__instance);

    // The symbols of the Fool are above the energy.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NFoolCombatUi), nameof(NFoolCombatUi._Ready))]
    private static void BeforeFool(NFoolCombatUi __instance) => __instance.Position += new Vector2(-14f, -190f);
}

/// <summary>A small card with a kind of energy on it.</summary>
internal sealed class EnergyFace
{
    // Matches OUTLINE in energy_icon.gdshader, which takes a part of it.
    private const float IconSize = 76f;
    private const int AmountSize = 34;

    private static readonly Shader Look = Skin.LoadShader("energy_icon");

    private readonly TextureRect _icon;
    private readonly ShaderMaterial _look = new() { Shader = Look };
    private (string, Texture2D?, Color, Ground) _shown;

    public Control Holder { get; }
    public SmallCard Card { get; }

    /// <summary>The UI of the fight has to be in the tree.</summary>
    public EnergyFace(NCombatUi ui)
    {
        Holder = new Control { Name = "CsUiEnergy", MouseFilter = Control.MouseFilterEnum.Ignore };
        ui.AddChild(Holder);
        ui.MoveChild(Holder, ui.EnergyCounterContainer.GetIndex());
        Font font = ui.DrawPile.GetNode<Label>("CountContainer/Count").GetThemeFont("font");
        Card = new SmallCard(Holder, font, AmountSize) { IsShown = true };
        _icon = new TextureRect
        {
            Material = _look,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * IconSize,
            Position = SmallCard.PrintMiddle - Vector2.One * IconSize / 2f,
        };
        Holder.AddChild(_icon);
    }

    public void Print(string amount, Texture2D? icon, Color color, Ground ground)
    {
        if (_shown == (amount, icon, color, ground))
        {
            return;
        }
        _shown = (amount, icon, color, ground);
        Card.Print(amount, color, ground);
        _icon.Texture = icon;
        _look.SetShaderParameter("is_empty", ground is Ground.ReasonSpent or Ground.PassionSpent ? 1f : 0f);
        _look.SetShaderParameter("region", RegionOf(icon));
    }

    /// <summary>Position and size of a picture in its texture, in shares of it.</summary>
    private static Vector4 RegionOf(Texture2D? icon)
    {
        if (icon is not AtlasTexture { Atlas: { } atlas } part)
        {
            return new Vector4(0f, 0f, 1f, 1f);
        }
        Vector2 at = part.Region.Position / atlas.GetSize();
        Vector2 size = part.Region.Size / atlas.GetSize();
        return new Vector4(at.X, at.Y, size.X, size.Y);
    }
}

/// <summary>The card with all energy of one kind.</summary>
internal sealed class EnergyKind
{
    private readonly NCombatUi _ui;
    private readonly Control _counter;
    private readonly Vector2 _counterSize;
    private readonly Func<Texture2D?> _icon;
    private readonly Func<int> _amount;
    private readonly Func<int, string> _print;
    private readonly EnergyFace _face;
    private Color? _color;

    public Func<CardModel, int> CostOf { get; }

    /// <summary>Whether this is the energy that every character has.</summary>
    public bool IsMain { get; init; }

    public Ground Ground => IsMain ? Ground.Reason : Ground.Passion;

    /// <summary>What lies in the slots of windows, but is not spent yet.</summary>
    public int Offered { get; set; }

    public Vector2 Place { get; private set; }

    public bool IsAlive => GodotObject.IsInstanceValid(_counter) && _counter.IsInsideTree() && GodotObject.IsInstanceValid(_face.Holder);

    public bool IsShown => _counter.Visible;

    public Texture2D? Icon => _icon();

    /// <summary>The color of the picture, as on every other small card. Several characters can share one energy.</summary>
    public Color Color => _color ??= MainColor.Of(Icon);

    /// <summary>The counter is what vanilla shows, and is moved to the card.</summary>
    public EnergyKind(NCombatUi ui, Control counter, Vector2 counterSize, Func<Texture2D?> icon, Func<int> amount,
        Func<int, string> print, Func<CardModel, int> costOf)
    {
        (_ui, _counter, _counterSize, _icon, _amount, _print) = (ui, counter, counterSize, icon, amount, print);
        CostOf = costOf;
        _face = new EnergyFace(ui);
    }

    public EnergyFace MakeFace() => new(_ui);

    public void Pop() => _face.Card.Pop();

    public void Update(Vector2 place, float delta)
    {
        Place = place;
        _face.Holder.Visible = IsShown;
        if (!IsShown)
        {
            return;
        }
        int amount = Math.Max(_amount() - Offered, 0);
        Ground spent = IsMain ? Ground.ReasonSpent : Ground.PassionSpent;
        _face.Print(_print(amount), Icon, Color, amount > 0 ? Ground : spent);
        _face.Card.Lie(place, 1f, delta);
        Vector2 slide = new(TableView.PanAt(TableView.ToStage(_counter, place).Y), 0f);
        _counter.GlobalPosition = place + slide - _counterSize * _counter.GetGlobalTransform().Scale / 2f;
    }
}

/// <summary>A small card with a part of the energy, on its way to a slot or back.</summary>
internal sealed class PaidCard
{
    private readonly EnergyKind _kind;
    private readonly EnergyFace _face;
    private readonly int _amount;
    private bool _isOffered;

    public PaidCard(EnergyKind kind, int amount, bool isSpent)
    {
        (_kind, _amount, _isOffered) = (kind, amount, !isSpent);
        kind.Offered += isSpent ? 0 : amount;
        _face = kind.MakeFace();
        _face.Print($"{amount}", kind.Icon, kind.Color, kind.Ground);
        _face.Card.Lie(kind.Place, 1f, 0f);
        kind.Pop();
    }

    private bool IsAlive => GodotObject.IsInstanceValid(_face.Holder) && _face.Holder.IsInsideTree();

    /// <summary>The energy is gone, and the counter of the game has already less of it.</summary>
    public void Spend()
    {
        _kind.Offered -= _isOffered ? _amount : 0;
        _isOffered = false;
    }

    public void Rest(NCreature creature, int slot, int slots, float shown, float delta)
    {
        if (IsAlive)
        {
            _face.Holder.Modulate = new Color(1f, 1f, 1f, shown);
            (Vector2 place, Vector2 scale, float shear) = CardSlots.EnergySlotOf(creature, slot, slots);
            _face.Card.Carry(place, scale, shear, delta);
            // The window is on the same layer, but earlier in the tree.
            Layers.Put(_face.Holder, Layers.Windows);
        }
    }

    /// <summary>Returns false when there is nothing left to return to.</summary>
    public bool Return(float delta)
    {
        if (!IsAlive || !_kind.IsAlive)
        {
            return false;
        }
        _face.Card.Lie(_kind.Place, 1f, delta);
        Layers.Put(_face.Holder, Layers.Windows);
        return true;
    }

    /// <summary>The energy that it came from takes it back.</summary>
    public void Land()
    {
        if (_kind.IsAlive)
        {
            _kind.Pop();
        }
    }

    public void Remove()
    {
        Spend();
        if (IsAlive)
        {
            _face.Holder.QueueFree();
        }
    }

    public void Vanish()
    {
        if (IsAlive)
        {
            Tween tween = _face.Holder.CreateTween();
            tween.TweenProperty(_face.Holder, "modulate:a", 0f, 0.15);
            tween.TweenCallback(Callable.From(_face.Holder.QueueFree));
        }
    }
}

/// <summary>What a card costs, in the slots of a window. It goes back unless the card is played.</summary>
internal sealed class Payment
{
    private readonly List<PaidCard> _cards;
    private bool _isSpent;

    public CardModel Card { get; }
    public int Count => _cards.Count;

    public Payment(CardModel card, List<(EnergyKind Kind, int Amount)> costs, bool isSpent)
    {
        (Card, _isSpent) = (card, isSpent);
        _cards = costs.ConvertAll(cost => new PaidCard(cost.Kind, cost.Amount, isSpent));
    }

    public void Spend()
    {
        _isSpent = true;
        foreach (PaidCard card in _cards)
        {
            card.Spend();
        }
    }

    public void Update(NCreature creature, float shown, float delta)
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].Rest(creature, i, _cards.Count, shown, delta);
        }
    }

    public void End()
    {
        foreach (PaidCard card in _cards)
        {
            if (_isSpent)
            {
                card.Vanish();
            }
            else
            {
                EnergyCards.PutBack(card);
            }
        }
        _cards.Clear();
    }
}
