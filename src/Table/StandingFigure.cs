using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>A character that stands on a <see cref="LyingVerb"/> outside of a fight, as large as in one.</summary>
internal sealed class StandingFigure
{
    private readonly NCreatureVisuals _visuals;
    // Vanilla plays the animations of creatures with this.
    private readonly CreatureAnimator? _animator;

    private StandingFigure(NCreatureVisuals visuals, Player player)
    {
        _visuals = visuals;
        visuals.Bounds.Visible = false;
        visuals.Scale = Vector2.One * CameraPatches.Zoom;
        if (visuals.HasSpineAnimation)
        {
            _animator = player.Character.GenerateAnimator(visuals.SpineBody!, player.Creature);
        }
    }

    /// <summary>
    /// Puts the character of a player in front of the verb, and gives the tile its color. Without a picture of the
    /// character, there is no figure.
    /// </summary>
    public static StandingFigure? On(LyingVerb verb, Control parent, Player player)
    {
        if (player.Creature.CreateVisuals() is not { } visuals)
        {
            return null;
        }
        parent.AddChild(visuals);
        verb.Color = Skin.Flat(player.Character.CardPool.DeckEntryCardColor);
        verb.IsOccupied = true;
        return new StandingFigure(visuals, player);
    }

    /// <summary>The radius of the disc below it.</summary>
    public float Radius => CreatureBases.RadiusFor(_visuals.Bounds.Size.X) * CameraPatches.Zoom;

    /// <summary>How far its head is above the block.</summary>
    public float Height => -_visuals.Bounds.Position.Y * CameraPatches.Zoom;

    /// <summary>The part of the parent that it covers.</summary>
    public Rect2 Area => _visuals.Transform * _visuals.Bounds.GetRect();

    public void Play(string trigger) => _animator?.SetTrigger(trigger);

    /// <summary>Stands it on the middle of the top of the block, which is at a place in the parent.</summary>
    public void Place(Vector2 top, float scale)
    {
        _visuals.Scale = Vector2.One * CameraPatches.Zoom * scale;
        _visuals.Position = top
            + new Vector2(-_visuals.Bounds.GetRect().GetCenter().X * _visuals.Scale.X, CreatureBases.FeetForward * scale);
    }
}
