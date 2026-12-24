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
        Children.Add(new ScrollViewer { Content = rows, Width = 440, MaxHeight = 760, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false });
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
        rows.Children.Add(new Cut(0, 14)
        {
            Height = 44, Padding = new Thickness(14, 0, 34, 0), Background = Look.Gold, HorizontalAlignment = HorizontalAlignment.Left, Child = Look.Figure("This Session", 33, Look.OnBright),
        });
        var perMode = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var (mode, rating) in ratings.OrderBy(r => r.Key))
        {
            var first = perMode.Children.Count == 0;
            perMode.Children.Add(new Cut(first ? 0 : 20, 20)
            {
                Width = 228, Height = 74, Margin = new Thickness(first ? 0 : -16, 0, 0, 0), Padding = new Thickness(first ? 14 : 28, 0, 20, 0), Background = Look.Night,
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        Look.SideBySide(6, Look.Symbol(mode, 15, Look.Muted), Look.Text($"{mode} Rating", 18, Look.Muted)),
                        Look.SideBySide(9, Look.Symbol(Look.Trophy, 22, Look.Gold), Look.Figure(rating.Now?.ToString() ?? "?", 42), Look.Change(rating.Now - rating.Start, 25)),
                    },
                },
            });
        }
        rows.Children.Add(perMode);
        if (games.Session.Count == 0)
            rows.Children.Add(new Cut(0, 12) { Height = 40, Padding = new Thickness(14, 0, 30, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left, Child = Look.Text("No Games in the last 12 hours", 20) });
        foreach (var game in games.Session) rows.Children.Add(Row(game, "HH:mm"));
        if (games.Older.Count == 0) return;

        var label = Look.Text(showingOlder ? "Hide older Games" : $"Show {games.Older.Count} older Game{(games.Older.Count == 1 ? "" : "s")}", 20);
        var button = new Cut(0, 12)
        {
            Height = 38, Margin = new Thickness(0, 4, 0, 4), Padding = new Thickness(14, 0, 32, 0), Background = Look.Raised, HorizontalAlignment = HorizontalAlignment.Left,
            Child = Look.SideBySide(9, Look.Symbol(Look.Past, 16, Look.Gold), label),
        };
        button.MouseLeftButtonDown += (_, _) => { showingOlder = !showingOlder; Fill(); };
        rows.Children.Add(button);
        if (showingOlder) foreach (var game in games.Older) rows.Children.Add(Row(game, "MMM d"));
    }

    // Placement, hero, Mode and APM, Rating change ("?" when unknown) and end time.
    DockPanel Row(GameRecord game, string timeFormat)
    {
        const double Slant = 14;
        var overlap = new Thickness(4 - Slant, 0, 0, 0);
        var place = Look.Placement(game, 0, Slant, 34);
        place.Width = 54;
        var hero = Art.Slice(game.Hero, 80, 50, Slant, Slant);
        hero.Margin = overlap;
        var name = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Look.Text(cards.Name(game.Hero), 20, weight: FontWeights.SemiBold),
                Look.SideBySide(14, Look.SideBySide(5, Look.Symbol(game.Mode, 13, Look.Muted), Look.Text($"{game.Mode}", 16, Look.Muted)),
                    game.Apm is { } apm ? Look.SideBySide(4, Look.Symbol(Look.Bolt, 12, Look.Muted), Look.Text($"{apm} APM", 16, Look.Muted)) : null),
            },
        };
        var change = game.RatingAfter - game.RatingBefore is { } moved ? Look.Change(moved, 25) : Look.Text("?", 25, Look.Muted);
        var time = Look.Text(game.End.ToString(timeFormat, CultureInfo.InvariantCulture), 17, Look.Muted);
        (change.Width, time.Width, change.TextAlignment, time.TextAlignment) = (56, 52, TextAlignment.Right, TextAlignment.Right);
        var about = new Cut(Slant, Slant)
        {
            Margin = overlap, Padding = new Thickness(22, 0, 22, 0), Background = Look.Night,
            Child = Look.Ends(name, new StackPanel { Orientation = Orientation.Horizontal, Children = { change, time } }),
        };
        // A background makes the whole row hoverable, not just what is drawn in it.
        var row = new DockPanel { Height = 50, Margin = new Thickness(0, 0, 0, 3), Background = Brushes.Transparent, Children = { place, hero, about } };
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
