using Godot;

namespace CsUi;

/// <summary>
/// Something that the player gets or pays, as a small card with its amount. It comes out of one thing on the table,
/// lying like everything there, is picked up, flies in an arc to another thing, and falls onto it or into it.
/// </summary>
internal sealed class FlyingCard
{
    // Seconds.
    private const float RiseTime = 0.3f;
    private const float FlyTime = 0.46f;
    private const float SinkTime = 0.22f;

    private const float RiseHeight = 62f;
    private const float SmallestScale = 0.3f;
    // The height of the arc, as a part of the distance.
    private const float ArcShare = 0.2f;
    private const float HighestArc = 130f;
    private const float FlyingScale = 1.12f;

    private const int AmountSize = 36;

    private readonly Control _holder;
    private readonly SmallCard _card;
    private float _time;

    public int Amount { get; }

    /// <summary>Where the card comes from.</summary>
    public Vector2 From { private get; set; }

    /// <summary>The card is added next to a control. It waits for some seconds before it appears.</summary>
    public FlyingCard(Control sibling, Font font, TextureRect picture, Color color, Ground ground, int amount, Vector2 from,
        float delay = 0f)
    {
        (Amount, From, _time) = (amount, from, -delay);
        (_holder, _card) = Make(sibling, "CsUiFlyingCard", font, picture);
        _holder.MouseFilter = Control.MouseFilterEnum.Ignore;
        _holder.Visible = false;
        _card.Print(amount > 0 ? $"+{amount}" : $"{amount}", color, ground);
    }

    /// <summary>A small card with a picture and room for a large number.</summary>
    public static (Control Holder, SmallCard Card) Make(Control sibling, string name, Font font, TextureRect picture)
    {
        Control holder = new() { Name = name };
        sibling.AddSibling(holder, forceReadableName: true);
        SmallCard card = new(holder, font, AmountSize) { IsShown = true };
        holder.AddChild(picture);
        return (holder, card);
    }

    /// <summary>
    /// Moves the card. With a <paramref name="sink"/> it goes on from its goal by that much, while it gets small and
    /// disappears. Without one it falls flat onto its goal. Returns false when it has arrived.
    /// </summary>
    public bool Fly(Vector2 to, Vector2? sink, float delta)
    {
        _time += delta;
        if (_time < 0f)
        {
            return true;
        }
        _holder.Visible = true;
        Layers.Put(_holder, Layers.Tips);
        Vector2 top = From - new Vector2(0f, RiseHeight);
        if (_time < RiseTime)
        {
            float way = Overshoot(_time / RiseTime);
            Vector2 stage = TableView.ToStage(_holder, From);
            _card.Put(
                From.Lerp(top, way),
                TableView.Lying(Mathf.Lerp(SmallestScale, 1f, way), stage.Y),
                TableView.ShearAt(stage));
            return true;
        }
        float time = _time - RiseTime;
        if (time < FlyTime)
        {
            float way = Smooth(time / FlyTime);
            float arc = Mathf.Min(top.DistanceTo(to) * ArcShare, HighestArc) * 4f * way * (1f - way);
            _card.Put(top.Lerp(to, way) - new Vector2(0f, arc), Vector2.One * FlyingScale, 0f);
            return true;
        }
        if (sink is not { } further)
        {
            return false;
        }
        float end = Mathf.Min((time - FlyTime) / SinkTime, 1f);
        _card.Put(to + further * end * end, Vector2.One * Mathf.Lerp(FlyingScale, SmallestScale, end), 0f);
        _holder.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(2f - 2f * end, 0f, 1f));
        return end < 1f;
    }

    private static float Smooth(float way) => way * way * (3f - 2f * way);

    /// <summary>Goes a little too far before it comes to rest at 1.</summary>
    private static float Overshoot(float way)
    {
        const float more = 1.7f;
        float left = way - 1f;
        return 1f + left * left * ((more + 1f) * left + more);
    }

    public void Remove() => _holder.QueueFree();
}
