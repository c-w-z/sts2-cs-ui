using Godot;

namespace CsUi;

/// <summary>Relics and potions that a room offers, as upright small cards.</summary>
internal static class WareCard
{
    public const string FontPath = "res://themes/kreon_bold_shared.tres";

    private const string NodeName = "CsUiWare";

    public static Control Make(Control parent, Texture2D icon, string title, SmallCard.Pattern pattern)
    {
        Font font = ResourceLoader.Load<Font>(FontPath);
        Control card = SmallCard.MakeUpright(parent, icon, title, MainColor.Of(icon), pattern, font);
        card.Name = NodeName;
        return card;
    }

    /// <summary>The card in a vanilla relic or potion, if it has one.</summary>
    public static Control? In(Node? ware) => ware?.GetNodeOrNull<Control>(NodeName);
}
