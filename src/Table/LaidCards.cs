using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>What a screen lays on the right half of the table. The card that is pointed at is picked up.</summary>
internal abstract class LaidCards
{
    /// <summary>Half of an upright card.</summary>
    protected static readonly Vector2 HalfCard = new(150f, 211f);
    private const float SideMargin = 14f;

    public required Control Screen { get; init; }

    /// <summary>Whether the cards lie on the table of the run, and not on one of their own.</summary>
    public required bool IsSliding { get; init; }

    /// <summary>Buttons and labels, which do not lie on the table.</summary>
    public required CanvasItem[] Controls { get; init; }

    /// <summary>The button that shows the fight, which is on the left half.</summary>
    public NPeekButton? Peek { get; init; }

    public NGridCardHolder? Held { get; set; }

    /// <summary>How visible the controls are.</summary>
    public float Shown { get; set; } = -1f;

    public bool IsAlive => GodotObject.IsInstanceValid(Screen) && Screen.IsInsideTree();
    public bool IsPeeking => Peek is { IsPeeking: true };

    /// <summary>How far from the top of the screen a card that is picked up stays.</summary>
    protected abstract float TopMargin { get; }

    public abstract bool Owns(NCardHolder holder);

    public abstract void Place();

    public abstract void Place(NGridCardHolder holder);

    /// <summary>The cards go back to a pool, where nothing may be left of their place on the table.</summary>
    public abstract void Forget();

    protected static void Forget(NGridCardHolder holder)
    {
        if (GodotObject.IsInstanceValid(holder) && holder.CardNode is { } card)
        {
            CardTilt.Forget(card);
            ResetHitbox(holder);
        }
    }

    /// <summary>The hitbox of a card that is picked up stays on the table. This puts it back on the card.</summary>
    public static void ResetHitbox(NGridCardHolder holder)
    {
        holder.Hitbox.Scale = Vector2.One;
        holder.Hitbox.Position = -HalfCard;
    }

    /// <summary>Lays a card down at a place on the stage, or picks it up from there.</summary>
    protected void PlaceAt(NGridCardHolder holder, Vector2 stage, float scale)
    {
        Vector2 half = holder.GetViewportRect().Size / 2f;
        Vector2 origin = holder.GetParent<Control>().GlobalPosition;
        Vector2 lying = TableView.Lying(scale, stage.Y);
        if (holder == Held)
        {
            Vector2 margin = HalfCard + Vector2.One * SideMargin;
            Vector2 at = (stage + half).Clamp(new Vector2(margin.X, HalfCard.Y + TopMargin), half * 2f - margin);
            holder.Position = at - origin;
            holder.Scale = Vector2.One;
            // The pointer still finds the neighbors, which the large card covers.
            holder.Hitbox.Scale = lying;
            holder.Hitbox.Position = stage + half - at - HalfCard;
            return;
        }
        ResetHitbox(holder);
        holder.Position = stage + half - origin;
        holder.Scale = lying;
        CardTilt.Lean(holder.CardNode, TableView.ShearAt(stage), isSmall: true);
    }
}
