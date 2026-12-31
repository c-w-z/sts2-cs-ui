using Godot;

namespace CsUi;

/// <summary>Relics and potions that a room offers, as upright small cards.</summary>
internal static class WareCard
{
    public const string FontPath = "res://themes/kreon_bold_shared.tres";

    private const string NodeName = "CsUiWare";

    /// <summary>
    /// Makes a card, in place of one that the parent already has. Without a color, it has that of its icon. For the other
    /// parameters see <see cref="SmallCard.MakeUpright"/>.
    /// </summary>
    public static Control Make(
        Control parent, Texture2D? icon, string title, Ground ground, PictureKind kind, Color? color = null, Color? tint = null)
    {
        if (In(parent) is { } old)
        {
            parent.RemoveChild(old);
            old.QueueFree();
        }
        Font font = ResourceLoader.Load<Font>(FontPath);
        Control card = SmallCard.MakeUpright(parent, icon, title, color ?? MainColor.Of(icon), ground, kind, font, tint);
        card.Name = NodeName;
        return card;
    }

    /// <summary>The card in a vanilla relic or potion, if it has one.</summary>
    public static Control? In(Node? ware) => ware?.GetNodeOrNull<Control>(NodeName);
}
