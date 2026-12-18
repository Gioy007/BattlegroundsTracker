namespace BgTracker;

/// <summary>When the overlay shows over the game window.</summary>
public static class OverlayVisibility
{
    /// <summary>
    /// Only while the game is in front and not minimized, as HDT does, so it never floats over other windows.
    /// The overlay itself in front counts as the game: clicking its controls must not hide it.
    /// </summary>
    public static bool Shown(nint foreground, nint game, nint overlay, bool gameMinimized) =>
        !gameMinimized && (foreground == game || foreground == overlay);
}
