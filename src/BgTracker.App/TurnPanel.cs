using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>In a Game, at the top of the left margin: its turn and your APM, then your Rating, how it moved this Session, the Session's Placements in this Mode and the Lobby tribes.</summary>
sealed class TurnPanel : StackPanel
{
    const int Placements = 7; // what one line holds
    (Mode?, int?, int?, int?, IReadOnlyList<string>?) shown; // what Follow last sent, on the follower's thread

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
        var now = (game?.Mode, game?.Turn, game?.Apm, game?.RatingBefore, game?.LobbyTribes);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() =>
        {
            Visibility = now.Mode is null ? Visibility.Collapsed : Visibility.Visible;
            // Before the Session's first Game the saved ones have no Rating, and memory none either while Hearthstone is closed.
            if (now is ({ } mode, { } turn, var apm, var before, var tribes)) Fill(mode, turn, apm, games, ratings.GetValueOrDefault(mode) is { Now: not null } known ? known : (before, before), tribes ?? []);
        });
    }

    void Fill(Mode mode, int turn, int? apm, SavedGames games, (int? Start, int? Now) rating, IReadOnlyList<string> tribes)
    {
        Children.Clear();
        var title = turn == 0 ? Look.Figure($"{mode}", 25, Look.OnBright)
            : (FrameworkElement)Look.SideBySide(5, Look.Text("Turn", 18, Look.OnBright, FontWeights.Bold), Look.Figure($"{turn}", 34, Look.OnBright));
        var top = new StackPanel { Orientation = Orientation.Horizontal, Height = 36, Children = { new Cut(0, 10) { Width = 94, Background = Look.Gold, Padding = new Thickness(9, 0, 0, 0), Child = title } } };
        if (apm is not null)
            top.Children.Add(new Cut(10, 10)
            {
                Width = 72, Margin = new Thickness(-7, 0, 0, 0), Background = Look.Night,
                Child = Look.SideBySide(4, Look.Symbol(Look.Bolt, 11, Look.Gold), Look.Text($"{apm} APM", 14)).Centered(),
            });
        Children.Add(top);
        if (rating.Now is { } now)
            Children.Add(new Cut(0, 7)
            {
                Width = 150, Height = 25, Margin = new Thickness(0, 3, 0, 0), Padding = new Thickness(9, 0, 13, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left,
                Child = Look.Ends(Look.SideBySide(5, Look.Symbol(Look.Trophy, 12, Look.Gold), Look.Text("Rating", 14), Look.Figure($"{now}", 19)), Look.Change(now == rating.Start ? null : now - rating.Start, 16)),
            });
        var places = new StackPanel { Orientation = Orientation.Horizontal, Height = 20, Margin = new Thickness(0, 3, 0, 0) };
        foreach (var game in games.Session.Where(g => g.Mode == mode).Take(Placements).Reverse())
        {
            var place = Look.Placement(game, places.Children.Count == 0 ? 0 : 5, 5, 15);
            (place.Width, place.Margin) = (25, new Thickness(places.Children.Count == 0 ? 0 : -3, 0, 0, 0));
            places.Children.Add(place);
        }
        if (places.Children.Count > 0) Children.Add(places);
        foreach (var (index, tribe) in tribes.Select(Tribes.DisplayName).Index())
            Children.Add(new Cut(0, 5)
            {
                Width = 98, Height = 20, Margin = new Thickness(0, index == 0 ? 5 : 1, 0, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left,
                Child = Look.SideBySide(6, Art.Slice(CardArt.Icon(tribe), 28, 20, 0, 5), Look.Text(tribe, 14)),
            });
    }
}
