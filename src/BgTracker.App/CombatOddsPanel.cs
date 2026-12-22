using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>
/// The Combat odds of the latest Combat, or why there are none, under the Tier bar: from the Combat's first estimate until the next one starts
/// or the client has shown the Game's end. A Duos Game has no Combat odds, so nothing shows there.
/// </summary>
sealed class CombatOddsPanel : Border
{
    readonly TextBlock text = new() { Foreground = Brushes.White, FontSize = 18, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
    Game? game;
    (Game?, Combat?, Task?) shown; // what Follow last sent, on the follower's thread

    public CombatOddsPanel(TierBar tierBar)
    {
        Child = text;
        Background = new SolidColorBrush(Color.FromArgb(0xD0, 0, 0, 0));
        CornerRadius = new CornerRadius(4);
        Padding = new Thickness(12, 4, 12, 6);
        MaxWidth = 560;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
        // Centred under the Tier bar, or under its list while one is open.
        LayoutUpdated += (_, _) =>
        {
            Canvas.SetLeft(this, Canvas.GetLeft(tierBar) + (tierBar.ActualWidth - ActualWidth) / 2);
            Canvas.SetTop(this, Canvas.GetTop(tierBar) + tierBar.ActualHeight + 4);
        };
    }

    /// <summary>
    /// Called on the log follower's thread after each line: takes the Game on screen, and shows its latest Combat odds now and when the estimate
    /// under way ends, which may be long before the next line.
    /// </summary>
    public void Follow(Tracker tracker)
    {
        var (onScreen, estimate) = (tracker.GameOnScreen, tracker.CombatOddsEstimate);
        var now = (onScreen, onScreen?.Combat, estimate);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() => { game = onScreen; Update(); });
        estimate.ContinueWith(_ => Dispatcher.InvokeAsync(Update), TaskScheduler.Default);
    }

    void Update()
    {
        var odds = game?.CombatOdds;
        if (odds is not null) text.Text = CombatOddsText.Of(odds);
        Visibility = odds is null ? Visibility.Collapsed : Visibility.Visible;
    }
}
