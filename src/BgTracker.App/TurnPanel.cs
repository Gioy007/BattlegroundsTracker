using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>In a Game, at the top of the left margin: its turn and your APM, then your Rating, how it moved this Session and the Session's Placements in this Mode.</summary>
sealed class TurnPanel : Border
{
    const int Placements = 7; // what one line holds
    (Mode?, int?, int?, int?) shown; // what Follow last sent, on the follower's thread

    public TurnPanel()
    {
        (Width, Background, CornerRadius, Padding) = (220, Look.Night, new CornerRadius(6), new Thickness(12, 9, 12, 11));
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(8, 12, 0, 0));
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    /// <summary>Called on the log follower's thread after each line: takes the Game on screen when what it shows of it changes.</summary>
    /// <param name="games">The saved Games as they were when the Game began, and <paramref name="ratings"/> your Rating per Mode then.</param>
    public void Follow(Tracker tracker, SavedGames games, IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings)
    {
        var game = tracker.GameOnScreen;
        var now = (game?.Mode, game?.Turn, game?.Apm, game?.RatingBefore);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() =>
        {
            Visibility = now.Mode is null ? Visibility.Collapsed : Visibility.Visible;
            // Before the Session's first Game the saved ones have no Rating, and memory none either while Hearthstone is closed.
            if (now is ({ } mode, { } turn, var apm, var before)) Fill(mode, turn, apm, games, ratings.GetValueOrDefault(mode) is { Now: not null } known ? known : (before, before));
        });
    }

    void Fill(Mode mode, int turn, int? apm, SavedGames games, (int? Start, int? Now) rating)
    {
        var rows = new StackPanel { Children = { Look.Ends(Look.Text(turn == 0 ? mode.ToString() : $"Turn {turn}", 22, weight: FontWeights.Bold), Bottom(Look.Text(apm is null ? "" : $"{apm} APM", 14, Look.Muted))) } };
        if (rating.Now is { } now)
            rows.Children.Add(Look.Ends(Look.Text($"Rating {now}"), Look.Change(now == rating.Start ? null : now - rating.Start, 14)));
        var played = games.Session.Where(g => g.Mode == mode).Take(Placements).Reverse().ToList();
        if (played.Count > 0)
        {
            var places = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var game in played)
            {
                var place = Look.Placement(game);
                place.Margin = new Thickness(0, 0, 4, 0);
                places.Children.Add(place);
            }
            rows.Children.Add(places);
        }
        Child = rows;
    }

    static TextBlock Bottom(TextBlock text)
    {
        (text.VerticalAlignment, text.Margin) = (VerticalAlignment.Bottom, new Thickness(0, 0, 0, 3));
        return text;
    }
}
