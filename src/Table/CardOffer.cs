using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;

namespace CsUi;

/// <summary>A few cards in one row, of which the player takes one. Bundles and relics have no row, and stay upright.</summary>
internal sealed class CardOffer : LaidCards
{
    private const float RowPlace = 20f;
    private const float CardScale = 0.95f;
    private const float Pitch = 370f;
    private const float RowWidth = 1500f;

    private NGridCardHolder[] _holders = [];

    public Control? Row { get; init; }

    // Below the banner.
    protected override float TopMargin => 190f;

    /// <summary>Notes the order of the cards. Vanilla moves the focused one to the front.</summary>
    public void Remember() => _holders =
        [.. Row!.GetChildren().OfType<NGridCardHolder>().Where(holder => !holder.IsQueuedForDeletion())];

    public override bool Owns(NCardHolder holder) => Row != null && holder.GetParent() == Row;

    public override void Place()
    {
        foreach (NGridCardHolder holder in _holders)
        {
            Place(holder);
        }
    }

    public override void Place(NGridCardHolder holder)
    {
        // A card that was taken has left its holder.
        if (!GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree() || !Owns(holder) || holder.CardNode == null)
        {
            return;
        }
        float pitch = Mathf.Min(Pitch, RowWidth / _holders.Length);
        float x = (System.Array.IndexOf(_holders, holder) - (_holders.Length - 1) / 2f) * pitch;
        if (IsSliding)
        {
            x += TablePan.Station / TableView.UnitAt(RowPlace) + TableView.PanAt(RowPlace);
        }
        PlaceAt(holder, new Vector2(x, RowPlace), CardScale * Mathf.Min(1f, pitch / Pitch));
    }

    public override void Forget()
    {
        foreach (NGridCardHolder holder in _holders)
        {
            Forget(holder);
        }
        _holders = [];
        Held = null;
    }
}
