using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// Shows an opponent's Last-seen board while the cursor rests on their portrait on the in-game leaderboard.
/// The cursor is polled and the panel is not hit-testable, so the overlay stays click-through around it.
/// </summary>
sealed class LastSeenBoardPanel : Border
{
    readonly StackPanel rows = new();
    Mode mode;
    IReadOnlyList<LeaderboardHero> leaderboard = [];
    Cards cards = Cards.None;
    LeaderboardHero? shown;
    IReadOnlyList<LeaderboardHero>? followed; // what Follow last sent, on the follower's thread

    public LastSeenBoardPanel()
    {
        Child = rows;
        Background = new SolidColorBrush(Color.FromArgb(0xD0, 0, 0, 0));
        Padding = new Thickness(12, 6, 12, 8);
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
        new DispatcherTimer(TimeSpan.FromMilliseconds(100), DispatcherPriority.Normal, (_, _) => Update(), Dispatcher).Start();
    }

    /// <summary>Called on the log follower's thread after each line: takes the leaderboard of the Game in progress when it changes.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameInProgress;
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
        Fill(hero);

        // Right of the portrait, in the coordinates of the overlay's content.
        var (left, top, width, _) = LeaderboardLayout.Portrait(index!.Value, client.ActualWidth, client.ActualHeight, mode);
        var position = client.TranslatePoint(new Point(left + width, top), (UIElement)Parent);
        Canvas.SetLeft(this, position.X);
        Canvas.SetTop(this, position.Y);
        Visibility = Visibility.Visible;
    }

    void Fill(LeaderboardHero hero)
    {
        rows.Children.Clear();
        if (hero.Board is not { } board)
        {
            rows.Children.Add(Row(cards.Name(hero.Hero), Brushes.White, FontWeights.Bold));
            rows.Children.Add(Row("No board seen yet", Brushes.LightGray));
        }
        else
        {
            rows.Children.Add(Row($"{cards.Name(hero.Hero)}, seen on turn {board.Turn}", Brushes.White, FontWeights.Bold));
            if (board.Minions.Count == 0) rows.Children.Add(Row("Empty board", Brushes.LightGray));
            foreach (var minion in board.Minions)
                rows.Children.Add(Row($"{cards.Name(minion.CardId)}  {minion.Attack}/{minion.Health}{(minion.Golden ? "  Golden" : "")}",
                    minion.Golden ? Brushes.Gold : Brushes.White));
        }
    }

    static TextBlock Row(string text, Brush color, FontWeight? weight = null) =>
        new() { Text = text, Foreground = color, FontSize = 20, FontWeight = weight ?? FontWeights.Normal };
}
