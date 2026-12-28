using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>
/// The Session panel, shown between Games on the left of the overlay: your Rating per Mode and how it moved this Session, the Session's Games,
/// then all older Games on request, newest first. Resting on a Game shows its Final board.
/// </summary>
sealed class SessionPanel : StackPanel
{
    readonly StackPanel rows = new();
    readonly Border finalBoard = new() { VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    SavedGames games = new([], []);
    IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings = new Dictionary<Mode, (int? Start, int? Now)>();
    Cards cards = Cards.None;
    bool showingOlder;

    public SessionPanel()
    {
        Orientation = Orientation.Horizontal;
        // On the 1080p baseline, along the left edge, clear of the game's own buttons.
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(0, 150, 0, 0));
        Visibility = Visibility.Collapsed;
        // The wheel scrolls it; a scroll bar would be the only grey thing on the overlay.
        Children.Add(new ScrollViewer { Content = rows, Width = 250, MaxHeight = 760, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false });
        Children.Add(finalBoard);
    }

    /// <summary>Shows the panel with the saved Games and your Rating per Mode, naming heroes from the card data.</summary>
    public void Show(SavedGames games, IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings, Cards cards)
    {
        (this.games, this.ratings, this.cards) = (games, ratings, cards);
        Visibility = Visibility.Visible;
        Fill();
    }

    void Fill()
    {
        finalBoard.Visibility = Visibility.Collapsed;
        rows.Children.Clear();
        rows.Children.Add(new Cut(0, 8)
        {
            Height = 27, Padding = new Thickness(9, 0, 21, 0), Background = Look.Gold, HorizontalAlignment = HorizontalAlignment.Left, Child = Look.Figure("This Session", 20, Look.OnBright),
        });
        var perMode = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
        foreach (var (mode, rating) in ratings.OrderBy(r => r.Key))
        {
            var first = perMode.Children.Count == 0;
            perMode.Children.Add(new Cut(first ? 0 : 12, 12)
            {
                Width = 129.5, Height = 44, Margin = new Thickness(first ? 0 : -9, 0, 0, 0), Padding = new Thickness(first ? 9 : 17, 0, 12, 0), Background = Look.Night,
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        Look.SideBySide(4, Look.Symbol(mode, 10.5, Look.Muted), Look.Text($"{mode} Rating", 13, Look.Muted)),
                        Look.SideBySide(5, Look.Symbol(Look.Trophy, 14, Look.Gold), Look.Figure(rating.Now?.ToString() ?? "?", 24), Look.Change(rating.Now - rating.Start, 16)),
                    },
                },
            });
        }
        rows.Children.Add(perMode);
        if (games.Session.Count == 0)
            rows.Children.Add(new Cut(0, 8) { Height = 26, Padding = new Thickness(9, 0, 20, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left, Child = Look.Text("No Games in the last 12 hours", 14) });
        foreach (var game in games.Session) rows.Children.Add(Row(game, "HH:mm"));
        if (games.Older.Count == 0) return;

        var label = Look.Text(showingOlder ? "Hide older Games" : $"Show {games.Older.Count} older Game{(games.Older.Count == 1 ? "" : "s")}", 14);
        var button = new Cut(0, 8)
        {
            Height = 25, Margin = new Thickness(0, 3, 0, 3), Padding = new Thickness(9, 0, 21, 0), Background = Look.Raised, HorizontalAlignment = HorizontalAlignment.Left,
            Child = Look.SideBySide(6, Look.Symbol(Look.Past, 12, Look.Gold), label),
        };
        button.MouseLeftButtonDown += (_, _) => { showingOlder = !showingOlder; Fill(); };
        rows.Children.Add(button);
        if (showingOlder) foreach (var game in games.Older) rows.Children.Add(Row(game, "MMM d"));
    }

    // Placement, hero, Mode, APM and end time, Rating change ("?" when unknown).
    DockPanel Row(GameRecord game, string timeFormat)
    {
        const double Slant = 9;
        var overlap = new Thickness(3 - Slant, 0, 0, 0);
        var place = Look.Placement(game, 0, Slant, 21);
        place.Width = 34;
        var hero = Art.Slice(game.Hero, 50, 34, Slant, Slant);
        hero.Margin = overlap;
        var name = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Look.Text(cards.Name(game.Hero), 14, weight: FontWeights.SemiBold),
                Look.SideBySide(8, Look.Symbol(game.Mode, 10.5, Look.Muted), game.Apm is { } apm ? Look.Text($"{apm} APM", 12.5, Look.Muted) : null,
                    Look.Text(game.End.ToString(timeFormat, CultureInfo.InvariantCulture), 12.5, Look.Muted)),
            },
        };
        var change = game.RatingAfter - game.RatingBefore is { } moved ? Look.Change(moved, 17) : Look.Text("?", 17, Look.Muted);
        (change.MinWidth, change.TextAlignment) = (24, TextAlignment.Right);
        var about = new Cut(Slant, Slant)
        {
            Margin = overlap, Padding = new Thickness(14, 0, 14, 0), Background = Look.Night,
            Child = Look.Ends(name, change),
        };
        // A background makes the whole row hoverable, not just what is drawn in it.
        var row = new DockPanel { Height = 34, Margin = new Thickness(0, 0, 0, 2), Background = Brushes.Transparent, Children = { place, hero, about } };
        row.MouseEnter += (_, _) => ShowFinalBoard(game, row);
        row.MouseLeave += (_, _) => finalBoard.Visibility = Visibility.Collapsed;
        return row;
    }

    void ShowFinalBoard(GameRecord game, UIElement row)
    {
        finalBoard.Child = BoardView.Of(game.Hero, "Final board", Look.Text($"{cards.Name(game.Hero)}, {Ordinal.Of(game.Placement)}", 19, Look.OnBright), game.FinalBoard, "Not kept for this Game", cards);
        finalBoard.Margin = new Thickness(12, Math.Max(0, row.TranslatePoint(new Point(0, 0), this).Y), 0, 0);
        finalBoard.Visibility = Visibility.Visible;
    }

    /// <summary>Shows the Final board of the Session's Game at an index, as resting on its row does.</summary>
    public void ShowFinalBoard(int index)
    {
        if (index < games.Session.Count) ShowFinalBoard(games.Session[index], rows.Children[2 + index]);
    }
}
