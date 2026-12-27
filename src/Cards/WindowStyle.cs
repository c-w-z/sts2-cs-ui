namespace CsUi;

/// <summary>What the player chose for the windows of creatures: <see cref="CardSlots"/>.</summary>
internal static class WindowStyle
{
    /// <summary>Of the whole window. At 1, cards are as large in it as in the hand of the player.</summary>
    public static readonly SavedChoice Size = new("window_size.txt", 1f, 0.6f, 0.7f, 0.8f, 0.9f, 1f, 1.1f, 1.2f);

    public static readonly SavedChoice Text = new("window_text.txt", 1f, 1f, 0f);

    /// <summary>The part of a creature that its window covers, from its head. Below 0 it does not even cover the intents.</summary>
    public static readonly SavedChoice Cover = new("window_cover.txt", 0.35f, -1f, 0.2f, 0.35f, 0.5f, 0.65f);

    /// <summary>From 0, where the window faces the player, to 1, where it lies on the table.</summary>
    public static readonly SavedChoice Lean = new("window_lean.txt", 0.35f, 0f, 0.35f, 0.7f, 1f);
}
