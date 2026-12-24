using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>Your Counters, at the bottom of the left margin; nothing while there are none.</summary>
sealed class CountersPanel : StackPanel
{
    IReadOnlyList<Counter>? shown; // what Follow last sent, on the follower's thread

    public CountersPanel()
    {
        // Clear of the game's own buttons in the corner.
        // shortcut: narrower than 16:9 the game leaves no margins and this covers its leaderboard, move the panels when someone plays at 16:10 or 4:3.
        (Width, HorizontalAlignment, VerticalAlignment, Margin) = (236, HorizontalAlignment.Left, VerticalAlignment.Bottom, new Thickness(0, 0, 0, 60));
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
            Children.Clear();
            foreach (var counter in counters ?? [])
            {
                var name = Look.Text(counter.Name, 17, Look.Muted);
                (name.TextWrapping, name.LineHeight, name.LineStackingStrategy, name.Margin) = (TextWrapping.Wrap, 17, LineStackingStrategy.BlockLineHeight, new Thickness(0, 0, 6, 0));
                Children.Add(new DockPanel
                {
                    Height = 44, Margin = new Thickness(0, 4, 0, 0),
                    Children =
                    {
                        Art.Slice(CardArt.Icon(counter.Name), 58, 44, 0, 12),
                        new Cut(12, 12) { Margin = new Thickness(-9, 0, 0, 0), Padding = new Thickness(18, 0, 16, 0), Background = Look.Night, Child = Look.Ends(name, Look.Figure(counter.Value, 27)) },
                    },
                });
            }
            Visibility = Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        });
    }
}
