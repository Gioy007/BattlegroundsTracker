using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// Shows an opponent's Last-seen board while the cursor rests on their portrait on the in-game leaderboard.
/// The cursor is polled and the panel is not hit-testable, so the overlay stays click-through around it.
/// </summary>
sealed class LastSeenBoardPanel : Border
{
    Mode mode;
    IReadOnlyList<LeaderboardHero> leaderboard = [];
    Cards cards = Cards.None;
    LeaderboardHero? shown;
    IReadOnlyList<LeaderboardHero>? followed; // what Follow last sent, on the follower's thread

    public LastSeenBoardPanel()
    {
        Background = Look.Night;
        CornerRadius = new CornerRadius(6);
        Padding = new Thickness(14, 10, 14, 12);
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
        new DispatcherTimer(TimeSpan.FromMilliseconds(100), DispatcherPriority.Normal, (_, _) => Update(), Dispatcher).Start();
    }

    /// <summary>Called on the log follower's thread after each line: takes the leaderboard of the Game on screen when it changes.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        if (game?.Leaderboard == followed) return;
        followed = game?.Leaderboard;
        var (mode, leaderboard, cards) = (game?.Mode ?? Mode.Solo, followed ?? [], tracker.Cards);
        Dispatcher.InvokeAsync(() =>
        {
            (this.mode, this.leaderboard, this.cards, shown) = (mode, leaderboard, cards, null);
            Visibility = Visibility.Collapsed;
            Update();
        });
    }

    void Update()
    {
        var window = Window.GetWindow(this);
        if (window is not { IsLoaded: true, Opacity: > 0 }) return;
        var cursor = System.Windows.Forms.Cursor.Position;
        var at = window.PointFromScreen(new Point(cursor.X, cursor.Y));
        Show(LeaderboardLayout.PortraitAt(at.X, at.Y, window.ActualWidth, window.ActualHeight, mode), window);
    }

    /// <summary>
    /// Shows the Last-seen board of the leaderboard's portrait at an index, null for none, beside where the game draws that portrait
    /// in <paramref name="client"/>, an element covering the game's client area.
    /// </summary>
    public void Show(int? index, FrameworkElement client)
    {
        var hero = index < leaderboard.Count ? leaderboard[index.Value] : null;
        if (hero == shown) return;
        shown = hero;
        // Us and our Duos teammate: nothing the game doesn't already show.
        if (hero is not { IsOpponent: true })
        {
            Visibility = Visibility.Collapsed;
            return;
        }
        Child = BoardView.Of(cards.Name(hero.Hero), hero.Board is { } board ? $"seen on turn {board.Turn}{(board.Deity is { } deity ? $", Deity {deity}" : "")}" : "", hero.Board?.Minions, "No board seen yet", cards);

        // Right of the portrait, in the coordinates of the overlay's content.
        var (left, top, width, _) = LeaderboardLayout.Portrait(index!.Value, client.ActualWidth, client.ActualHeight, mode);
        var position = client.TranslatePoint(new Point(left + width, top), (UIElement)Parent);
        Margin = new Thickness(position.X + 12, position.Y, 0, 0);
        Visibility = Visibility.Visible;
    }
}
