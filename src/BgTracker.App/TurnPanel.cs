using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>In a Game, at the top of the left margin: its turn and your APM, then your Rating, how it moved this Session and the Session's Placements in this Mode.</summary>
sealed class TurnPanel : StackPanel
{
    const int Placements = 7; // what one line holds
    (Mode?, int?, int?, int?) shown; // what Follow last sent, on the follower's thread

    public TurnPanel()
    {
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(0, 12, 0, 0));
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
        Children.Clear();
        var title = turn == 0 ? Look.Figure($"{mode}", 40, Look.OnBright)
            : (FrameworkElement)Look.SideBySide(8, Look.Text("Turn", 28, Look.OnBright, FontWeights.Bold), Look.Figure($"{turn}", 56, Look.OnBright));
        var top = new StackPanel { Orientation = Orientation.Horizontal, Height = 58, Children = { new Cut(0, 16) { Width = 150, Background = Look.Gold, Padding = new Thickness(14, 0, 0, 0), Child = title } } };
        if (apm is not null)
            top.Children.Add(new Cut(16, 16)
            {
                Width = 98, Margin = new Thickness(-12, 0, 0, 0), Background = Look.Night,
                Child = Look.SideBySide(5, Look.Symbol(Look.Bolt, 14, Look.Gold), Look.Text($"{apm} APM", 19)).Centered(),
            });
        Children.Add(top);
        if (rating.Now is { } now)
            Children.Add(new Cut(0, 11)
            {
                Width = 222, Height = 38, Margin = new Thickness(0, 4, 0, 0), Padding = new Thickness(14, 0, 20, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left,
                Child = Look.Ends(Look.SideBySide(8, Look.Symbol(Look.Trophy, 16, Look.Gold), Look.Text("Rating", 19), Look.Figure($"{now}", 27)), Look.Change(now == rating.Start ? null : now - rating.Start, 23)),
            });
        var places = new StackPanel { Orientation = Orientation.Horizontal, Height = 30, Margin = new Thickness(0, 4, 0, 0) };
        foreach (var game in games.Session.Where(g => g.Mode == mode).Take(Placements).Reverse())
        {
            var place = Look.Placement(game, places.Children.Count == 0 ? 0 : 8, 8, 22);
            (place.Width, place.Margin) = (38, new Thickness(places.Children.Count == 0 ? 0 : -5, 0, 0, 0));
            places.Children.Add(place);
        }
        if (places.Children.Count > 0) Children.Add(places);
    }
}
