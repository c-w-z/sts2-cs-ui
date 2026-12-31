using Godot;

namespace CsUi;

/// <summary>Relics, potions and characters as upright small cards.</summary>
internal static class WareCard
{
    public const string FontPath = "res://themes/kreon_bold_shared.tres";

    private const string NodeName = "CsUiWare";

    /// <summary>
    /// Makes a card, in place of one that the parent already has. The tint is for pictures that vanilla blackens.
    /// </summary>
    public static Control Make(Control parent, Ware ware, string title, Color? tint = null)
    {
        if (In(parent) is { } old)
        {
            parent.RemoveChild(old);
            old.QueueFree();
        }
        Font font = ResourceLoader.Load<Font>(FontPath);
        Control card = SmallCard.MakeUpright(parent, ware.Picture, title, ware.Color, ware.Ground, PictureKind.Ware, font, tint);
        card.Name = NodeName;
        return card;
    }

    /// <summary>The same without a picture. The caller draws the print.</summary>
    public static Control Make(Control parent, string title, Color color, Ground ground) =>
        Make(parent, new Ware(null, color, ground), title);

    /// <summary>The card in a vanilla relic or potion, if it has one.</summary>
    public static Control? In(Node? ware) => ware?.GetNodeOrNull<Control>(NodeName);
}
