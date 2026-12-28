namespace BgTracker;

/// <summary>Where the game draws the shop's cards, in proportion to its client area: side by side, centred, a Tavern spell in line with the minions.</summary>
public static class ShopLayout
{
    /// <summary>The bounds of a card in the client area, the leftmost being 0 of so many.</summary>
    public static (double Left, double Top, double Width, double Height) Card(int index, int count, double width, double height)
    {
        // Shares of the client height, whatever the window's width.
        // shortcut: what two other trackers use, never measured here, measure them on the client when a frame sits beside its card.
        const double Pitch = 0.1276, Card = 0.115, Top = 0.294, Height = 0.164;
        var centre = width / 2 + (index - (count - 1) / 2.0) * Pitch * height;
        return (centre - Card / 2 * height, Top * height, Card * height, Height * height);
    }
}
