namespace BgTracker;

/// <summary>
/// Where the game draws the leaderboard's portraits, in proportion to its client area: the board is a 4:3 area
/// centred in the window, and the leaderboard runs down its left edge.
/// </summary>
public static class LeaderboardLayout
{
    /// <summary>The bounds of a portrait in the client area, the top one being 0.</summary>
    public static (double Left, double Top, double Width, double Height) Portrait(int index, double width, double height, Mode mode)
    {
        // Shares of the client height, measured on the Solo client; Duos has eight smaller portraits with a gap between teams.
        // shortcut: the Duos shares come from HDT and were never measured here, measure them on the Duos client when a hover picks the wrong portrait.
        var gaps = mode == Mode.Duos ? 0.137 : 0;
        var portrait = 0.69 * (1 - gaps) / 8;
        var top = 0.15 + index * portrait + index / 2 * (0.69 * gaps / 3);
        return ((width - height * 4 / 3) / 2, top * height, 0.11 * height, portrait * height);
    }

    /// <summary>The portrait under a point of the client area, or null.</summary>
    public static int? PortraitAt(double x, double y, double width, double height, Mode mode)
    {
        for (var i = 0; i < 8; i++)
        {
            var (left, top, w, h) = Portrait(i, width, height, mode);
            if (x >= left && x < left + w && y >= top && y < top + h) return i;
        }
        return null;
    }

    /// <summary>The hero under the cursor, which is on the portrait at a place from the top, null for none: the one the game says, or else the one that should be there.</summary>
    /// <param name="hovered">The Game's <see cref="Game.HoveredHero"/>.</param>
    public static LeaderboardHero? HeroUnder(int? portrait, IReadOnlyList<LeaderboardHero> leaderboard, string? hovered) =>
        portrait is null || hovered == "" ? null
        : leaderboard.FirstOrDefault(h => h.Hero == hovered) ?? leaderboard.ElementAtOrDefault(portrait.Value);
}
