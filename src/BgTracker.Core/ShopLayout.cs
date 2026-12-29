namespace BgTracker;

/// <summary>Where the game draws the shop's cards, in proportion to its client area: side by side, centred, a Tavern spell in line with the minions.</summary>
public static class ShopLayout
{
    /// <summary>The bounds in the client area of a frame around a card's Tier flag, the leftmost card being 0 of so many.</summary>
    public static (double Left, double Top, double Width, double Height) Frame(int index, int count, double width, double height)
    {
        // Shares of the client height, whatever the window's width.
        // shortcut: measured on shops of four and five, measure again when the frames miss their cards in a fuller one.
        const double Pitch = 0.1293, Top = 0.2756, Width = 0.0499, Height = 0.0554;
        var centre = width / 2 + (index - (count - 1) / 2.0) * Pitch * height;
        return (centre - Width / 2 * height, Top * height, Width * height, Height * height);
    }
}
