using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>
/// The Combat odds of the latest Combat, or why there are none, at the top centre: from the Combat's first estimate until the next one starts
/// or the client has shown the Game's end. A bar splits the outcomes, with the knock-outs at its two ends.
/// </summary>
sealed class CombatOddsPanel : Border
{
    Game? game;
    (Game?, Combat?, Task?) shown; // what Follow last sent, on the follower's thread

    public CombatOddsPanel()
    {
        (Background, CornerRadius, Padding, Margin) = (Look.Night, new CornerRadius(6), new Thickness(16, 7, 16, 10), new Thickness(0, 0, 0, 6));
        HorizontalAlignment = HorizontalAlignment.Center;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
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
        // The odds of Duos Combats stay in the console until they are as good as Solo's (ADR 0004).
        var odds = game is { Mode: Mode.Solo } ? game.CombatOdds : null;
        Child = odds switch
        {
            null => null,
            CombatOdds.Odds known => Chart(known),
            _ => new TextBlock { Text = CombatOddsText.Of(odds), MaxWidth = 448, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 15, Foreground = Look.Muted },
        };
        Visibility = odds is null ? Visibility.Collapsed : Visibility.Visible;
    }

    static StackPanel Chart(CombatOdds.Odds odds)
    {
        var tie = Look.Text($"Tie {odds.Tie:0}%", 16, Look.Muted);
        (tie.HorizontalAlignment, tie.VerticalAlignment, tie.Margin) = (HorizontalAlignment.Center, VerticalAlignment.Bottom, new Thickness(0, 0, 0, 3));
        var (win, loss) = (Look.Text($"Win {odds.Win:0}%", 26, Look.Good, FontWeights.Bold), Look.Text($"Loss {odds.Loss:0}%", 26, Look.Bad, FontWeights.Bold));
        loss.HorizontalAlignment = HorizontalAlignment.Right;

        var bar = new Grid { Height = 10, Margin = new Thickness(0, 5, 0, 7) };
        foreach (var (share, color) in new[]
        {
            (odds.KnocksOut, Look.GoodStrong), (odds.Win - odds.KnocksOut, Look.Good), (odds.Tie, Look.Even),
            (odds.Loss - odds.KnockedOut, Look.Bad), (odds.KnockedOut, Look.BadStrong),
        })
        {
            if (share < 0.5) continue; // thinner than the gap between two parts
            bar.ColumnDefinitions.Add(new() { Width = new GridLength(share, GridUnitType.Star) });
            var part = new Border { Background = color, Margin = new Thickness(bar.Children.Count == 0 ? 0 : 2, 0, 0, 0) };
            Grid.SetColumn(part, bar.Children.Count);
            bar.Children.Add(part);
        }
        // Rounded at its ends, whatever part is there.
        bar.Clip = new RectangleGeometry(new Rect(0, 0, 448, 10), 5, 5);

        return new()
        {
            Width = 448,
            Children = { new Grid { Children = { win, tie, loss } }, bar, Look.Ends(Look.Text($"Knocks opponent out {odds.KnocksOut:0}%"), Look.Text($"Knocks you out {odds.KnockedOut:0}%")) },
        };
    }
}
