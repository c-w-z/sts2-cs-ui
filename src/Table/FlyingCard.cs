using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace CsUi;

/// <summary>
/// Something that the player gets or pays, as a small card with its amount. What the player gets is held up at the
/// pointer for a moment before it goes where it belongs.
/// </summary>
internal sealed class FlyingCard
{
    // Seconds that something new is held up, and that a card needs to get where it belongs.
    private const float HoldTime = 0.3f;
    private const float WayTime = 0.35f;

    private const int AmountSize = 36;
    private const float AbsorbedScale = 0.35f;
    private const int Layer = 3;

    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly Vector2 _pointer;
    private float _time;

    public int Amount { get; }

    /// <summary>The card is added next to a control, and starts at the pointer.</summary>
    public FlyingCard(Control sibling, Font font, TextureRect picture, Color color, int amount)
    {
        Amount = amount;
        (_holder, _card) = Make(sibling, "CsUiFlyingCard", font, picture);
        _holder.MouseFilter = Control.MouseFilterEnum.Ignore;
        _card.Print(amount > 0 ? $"+{amount}" : $"{amount}", color, SmallCard.Pattern.Sunburst);
        _pointer = PointerOn(_holder);
    }

    /// <summary>A small card with a picture and room for a large number.</summary>
    public static (Control Holder, SmallCard Card) Make(Control sibling, string name, Font font, TextureRect picture)
    {
        Control holder = new() { Name = name };
        sibling.AddSibling(holder);
        SmallCard card = new(holder, font, AmountSize) { IsShown = true };
        holder.AddChild(picture);
        return (holder, card);
    }

    /// <summary>What the player just clicked, or chose with a controller.</summary>
    private static Vector2 PointerOn(Control control) =>
        NControllerManager.Instance is { IsUsingDirectionalNavigation: true }
            ? control.GetViewport().GuiGetFocusOwner()?.GetGlobalRect().GetCenter() ?? control.GetViewportRect().GetCenter()
            : control.GetViewport().GetMousePosition();

    /// <summary>Keeps the card out of sight until it is moved.</summary>
    public void Wait() => _holder.Visible = false;

    public void StartAt(Vector2 place) => _card.Lie(place, 1f, 0f);

    /// <summary>
    /// Moves something new to a place where it lies, or where it is absorbed. Returns false when it has arrived.
    /// </summary>
    public bool Bring(Vector2 place, bool isAbsorbed, float delta)
    {
        _time += delta;
        _holder.Visible = true;
        if (_time <= HoldTime)
        {
            _card.Carry(_pointer, Vector2.One, 0f, delta);
        }
        else if (isAbsorbed)
        {
            float way = (_time - HoldTime) / WayTime;
            _card.Carry(place, Vector2.One * Mathf.Lerp(1f, AbsorbedScale, Mathf.Clamp(way, 0f, 1f)), 0f, delta);
            Fade(way);
        }
        else
        {
            _card.Lie(place, 1f, delta);
        }
        _holder.ZIndex = Layer;
        return _time < HoldTime + WayTime;
    }

    /// <summary>Moves something that is paid to the pointer. Returns false when it is gone.</summary>
    public bool TakeAway(float delta)
    {
        _time += delta;
        _card.Carry(_pointer, Vector2.One, 0f, delta);
        _holder.ZIndex = Layer;
        Fade(_time / WayTime);
        return _time < WayTime;
    }

    private void Fade(float way) => _holder.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(2f - 2f * way, 0f, 1f));

    public void Remove() => _holder.QueueFree();
}
