namespace BgTracker;

/// <summary>Where the game draws hero pick, in proportion to its client area: the heroes side by side, each over its Reroll button, and Confirm in the middle under them.</summary>
public static class HeroPickLayout
{
    // Shares of the client height, whatever the window's width.
    // shortcut: measured on Blizzard's own picture of four heroes from 2024, measure again when a tip is off its hero or over a button.
    const double Pitch = 0.3192, Right = 0.0046, Top = 0.7273, Width = 0.2389, Clear = 0.0741, Credit = 0.8485;

    /// <summary>The place of the text under a hero, the leftmost being 0 of so many: under its Reroll button, and further out where Confirm would be in the way.</summary>
    public static (double Left, double Top, double Width) Tip(int index, int count, double width, double height)
    {
        var fromCentre = (index - (count - 1) / 2.0) * Pitch;
        var left = fromCentre < 0 ? Math.Min(fromCentre - Width / 2, -Clear - Width) : Math.Max(fromCentre - Width / 2, Clear);
        return (width / 2 + (Right + left) * height, Top * height, Width * height);
    }

    /// <summary>The place under Confirm, between the texts of the middle heroes.</summary>
    public static (double Left, double Top, double Width) UnderConfirm(double width, double height) => (width / 2 + (Right - Clear) * height, Credit * height, 2 * Clear * height);
}
