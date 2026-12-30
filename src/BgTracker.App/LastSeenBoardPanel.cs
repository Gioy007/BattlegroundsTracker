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
    string? hovered; // the hero the game has under the cursor
    (IReadOnlyList<LeaderboardHero>?, string?) followed; // what Follow last sent, on the follower's thread
    volatile bool cursorOnPortrait;

    /// <summary>Whether the cursor is on one of the leaderboard's portraits; read on the log follower's thread.</summary>
    public bool CursorOnPortrait => cursorOnPortrait;

    public LastSeenBoardPanel()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
        new DispatcherTimer(TimeSpan.FromMilliseconds(100), DispatcherPriority.Normal, (_, _) => Update(), Dispatcher).Start();
    }

    /// <summary>Called on the log follower's thread after each line: takes the leaderboard of the Game on screen, and the hero under the cursor, when they change.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var now = (game?.Leaderboard, game?.HoveredHero);
        if (now == followed) return;
        followed = now;
        var (mode, leaderboard, cards) = (game?.Mode ?? Mode.Solo, now.Leaderboard ?? [], tracker.Cards);
        Dispatcher.InvokeAsync(() =>
        {
            hovered = now.HoveredHero;
            if (this.leaderboard != leaderboard)
            {
                (this.mode, this.leaderboard, this.cards, shown) = (mode, leaderboard, cards, null);
                Visibility = Visibility.Collapsed;
            }
            Update();
        });
    }

    void Update()
    {
        var window = Window.GetWindow(this);
        if (window is not { IsLoaded: true, Opacity: > 0 }) { cursorOnPortrait = false; return; }
        var cursor = System.Windows.Forms.Cursor.Position;
        var at = window.PointFromScreen(new Point(cursor.X, cursor.Y));
        var portrait = LeaderboardLayout.PortraitAt(at.X, at.Y, window.ActualWidth, window.ActualHeight, mode);
        cursorOnPortrait = portrait is not null;
        Show(portrait, window);
    }

    /// <summary>
    /// Shows the Last-seen board of the leaderboard's portrait at an index, null for none, beside where the game draws that portrait
    /// in <paramref name="client"/>, an element covering the game's client area.
    /// </summary>
    public void Show(int? index, FrameworkElement client)
    {
        var hero = LeaderboardLayout.HeroUnder(index, leaderboard, hovered);
        if (hero == shown) return;
        shown = hero;
        // Us and our Duos teammate: nothing the game doesn't already show.
        if (hero is not { IsOpponent: true })
        {
            Visibility = Visibility.Collapsed;
            return;
        }
        var note = Look.SideBySide(14,
            hero.Board is { } board ? Look.SideBySide(6, Look.Symbol(Look.Eye, 17, Look.OnBright), Look.Text($"seen on turn {board.Turn}", 19, Look.OnBright)) : null,
            hero.Board?.Deity is { } deity ? Look.SideBySide(6, Art.Slice(CardArt.Icon("Deity"), 38, 26, 7, 7), Look.Text($"Deity {deity}", 19, Look.OnBright)) : null);
        Child = BoardView.Of(hero.Hero, cards.Name(hero.Hero), note, hero.Board?.Minions, "No board seen yet", cards);

        // Right of the portrait, in the coordinates of the overlay's content.
        var (left, top, width, _) = LeaderboardLayout.Portrait(index!.Value, client.ActualWidth, client.ActualHeight, mode);
        var position = client.TranslatePoint(new Point(left + width, top), (UIElement)Parent);
        Margin = new Thickness(position.X + 12, position.Y, 0, 0);
        Visibility = Visibility.Visible;
    }
}
