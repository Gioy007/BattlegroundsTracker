using BgTracker;

public class OverlayVisibilityTests
{
    // Window handles.
    const int Game = 1, Overlay = 2, Other = 3;

    [Theory]
    [InlineData(Game, false, true)]
    [InlineData(Overlay, false, true)] // a click on the overlay's own controls
    [InlineData(Other, false, false)]  // another window in front of the game
    [InlineData(Game, true, false)]    // the game minimized
    public void TheOverlayShowsOnlyWhileTheGameIsInFront(int foreground, bool gameMinimized, bool shown)
    {
        Assert.Equal(shown, OverlayVisibility.Shown(foreground, Game, Overlay, gameMinimized));
    }
}
