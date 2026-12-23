using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>Your Counters, at the bottom of the left margin; nothing while there are none.</summary>
sealed class CountersPanel : Border
{
    readonly StackPanel rows = new();
    IReadOnlyList<Counter>? shown; // what Follow last sent, on the follower's thread

    public CountersPanel()
    {
        (Width, Background, CornerRadius, Padding, Child) = (220, Look.Night, new CornerRadius(6), new Thickness(12, 5, 12, 5), rows);
        // Clear of the game's own buttons in the corner.
        // shortcut: narrower than 16:9 the game leaves no margins and this covers its leaderboard, move the panels when someone plays at 16:10 or 4:3.
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Bottom, new Thickness(8, 0, 0, 60));
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    /// <summary>Called on the log follower's thread after each line: takes the Counters of the Game on screen when they change.</summary>
    public void Follow(Tracker tracker)
    {
        var counters = tracker.GameOnScreen?.Counters;
        if (counters == shown) return;
        shown = counters;
        Dispatcher.InvokeAsync(() =>
        {
            rows.Children.Clear();
            foreach (var counter in counters ?? [])
            {
                var name = Look.Text(counter.Name, 14, Look.Muted);
                name.VerticalAlignment = VerticalAlignment.Center;
                rows.Children.Add(new Border
                {
                    BorderBrush = Look.Line, BorderThickness = new Thickness(0, rows.Children.Count == 0 ? 0 : 1, 0, 0), Padding = new Thickness(0, 5, 0, 5),
                    Child = Look.Ends(name, Look.Text(counter.Value, 17, weight: FontWeights.Bold)),
                });
            }
            Visibility = rows.Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        });
    }
}
