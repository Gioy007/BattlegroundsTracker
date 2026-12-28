using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>
/// Your Counters, at the bottom of the left margin; nothing while there are none. In Duos your teammate's, under a heading, while their board is on screen.
/// </summary>
sealed class CountersPanel : StackPanel
{
    (IReadOnlyList<Counter>?, bool, bool) shown; // what Follow last sent, on the follower's thread

    public CountersPanel()
    {
        // Clear of the game's own buttons in the corner.
        // shortcut: narrower than 16:9 the game leaves no margins and this covers its leaderboard, move the panels when someone plays at 16:10 or 4:3.
        (Width, HorizontalAlignment, VerticalAlignment, Margin) = (168, HorizontalAlignment.Left, VerticalAlignment.Bottom, new Thickness(0, 0, 0, 60));
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    /// <summary>Called on the log follower's thread after each line: takes the Counters of the Game on screen when they change.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var teammate = game is { TeammateOnScreen: true };
        var counters = teammate ? game!.TeammateCounters : game?.Counters;
        var looking = game is { LookingAtTeammate: true };
        if ((counters, teammate, looking) == shown) return;
        shown = (counters, teammate, looking);
        // In a recruit turn their Counters are those of the last Combat that showed them, which may be a few turns old.
        var heading = looking && counters is not null ? $"Your teammate's, turn {game!.TeammateCountersTurn}" : "Your teammate's";
        Dispatcher.InvokeAsync(() =>
        {
            Children.Clear();
            if (looking || teammate && counters is { Count: > 0 })
                Children.Add(new Cut(0, 7)
                {
                    Height = 21, Padding = new Thickness(8, 0, 16, 0), HorizontalAlignment = HorizontalAlignment.Left, Background = Look.Good,
                    Child = Look.SideBySide(5, Look.Symbol(Mode.Duos, 11, Look.OnBright), Look.Text(heading, 14, Look.OnBright, FontWeights.Bold)),
                });
            if (looking && counters is not { Count: > 0 })
                Children.Add(new Border
                {
                    Padding = new Thickness(8, 3, 8, 4), Background = Look.Night,
                    Child = new TextBlock { Text = counters is null ? "Not known until their board has fought" : "None", TextWrapping = TextWrapping.Wrap, FontSize = 14, Foreground = Look.Ink },
                });
            foreach (var counter in counters ?? [])
            {
                var name = Look.Text(counter.Name, 13.5, Look.Muted);
                (name.TextWrapping, name.LineHeight, name.LineStackingStrategy, name.Margin) = (TextWrapping.Wrap, 13.5, LineStackingStrategy.BlockLineHeight, new Thickness(0, 0, 4, 0));
                Children.Add(new DockPanel
                {
                    Height = 30, Margin = new Thickness(0, 3, 0, 0),
                    Children =
                    {
                        Art.Slice(CardArt.Icon(counter.Name), 38, 30, 0, 8),
                        new Cut(8, 8) { Margin = new Thickness(-5, 0, 0, 0), Padding = new Thickness(12, 0, 11, 0), Background = Look.Night, Child = Look.Ends(name, Look.Figure(counter.Value, 19)) },
                    },
                });
            }
            Visibility = Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        });
    }
}
