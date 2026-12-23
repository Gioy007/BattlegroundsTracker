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
    readonly Border finalBoard = new()
    {
        Background = Look.Night, CornerRadius = new CornerRadius(6), Padding = new Thickness(14, 10, 14, 12), VerticalAlignment = VerticalAlignment.Top,
        IsHitTestVisible = false, Visibility = Visibility.Collapsed,
    };
    SavedGames games = new([], []);
    IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings = new Dictionary<Mode, (int? Start, int? Now)>();
    Cards cards = Cards.None;
    bool showingOlder;

    public SessionPanel()
    {
        Orientation = Orientation.Horizontal;
        // On the 1080p baseline, along the left edge, clear of the game's own buttons.
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(24, 150, 0, 0));
        Visibility = Visibility.Collapsed;
        Children.Add(new Border
        {
            Background = Look.Night, CornerRadius = new CornerRadius(6), Padding = new Thickness(18, 14, 18, 14), Width = 420, MaxHeight = 760,
            // The wheel scrolls it; a scroll bar would be the only grey thing on the overlay.
            Child = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false },
        });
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
        rows.Children.Add(Look.Text("This Session", 18, weight: FontWeights.Bold));
        var perMode = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 8, 0, 8) };
        foreach (var (mode, rating) in ratings.OrderBy(r => r.Key))
        {
            var change = Look.Change(rating.Now - rating.Start, 16);
            (change.VerticalAlignment, change.Margin) = (VerticalAlignment.Bottom, new Thickness(8, 0, 0, 5));
            perMode.Children.Add(new StackPanel
            {
                Children =
                {
                    Look.Text($"{mode} Rating", 14, Look.Muted),
                    new StackPanel { Orientation = Orientation.Horizontal, Children = { Look.Text(rating.Now?.ToString() ?? "?", 34, weight: FontWeights.Bold), change } },
                },
            });
        }
        rows.Children.Add(perMode);
        if (games.Session.Count == 0) rows.Children.Add(Look.Text("No Games in the last 12 hours", 15, Look.Muted));
        foreach (var game in games.Session) rows.Children.Add(Row(game, "HH:mm"));
        if (games.Older.Count == 0) return;

        var label = Look.Text(showingOlder ? "Hide older Games" : $"Show {games.Older.Count} older Game{(games.Older.Count == 1 ? "" : "s")}");
        (label.HorizontalAlignment, label.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var button = new Border { Child = label, Height = 32, Background = Look.Raised, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 10, 0, 0) };
        button.MouseLeftButtonDown += (_, _) => { showingOlder = !showingOlder; Fill(); };
        rows.Children.Add(button);
        if (showingOlder) foreach (var game in games.Older) rows.Children.Add(Row(game, "MMM d"));
    }

    // Placement, hero, Mode and APM, Rating change ("?" when unknown) and end time.
    Border Row(GameRecord game, string timeFormat)
    {
        var place = Look.Placement(game);
        var hero = Art.Portrait(game.Hero, 36);
        var name = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { Look.Text(cards.Name(game.Hero), 15), Look.Text(game.Mode + (game.Apm is { } apm ? $", {apm} APM" : ""), 13, Look.Muted) },
        };
        var change = game.RatingAfter - game.RatingBefore is { } moved ? Look.Change(moved, 16) : Look.Text("?", 16, Look.Muted);
        var time = Look.Text(game.End.ToString(timeFormat, CultureInfo.InvariantCulture), 14, Look.Muted);
        foreach (var cell in new[] { change, time }) (cell.HorizontalAlignment, cell.VerticalAlignment) = (HorizontalAlignment.Right, VerticalAlignment.Center);

        var line = new Grid();
        foreach (var (width, cell) in new (double, FrameworkElement)[] { (36, place), (48, hero), (0, name), (52, change), (58, time) })
        {
            if (cell is Border) cell.HorizontalAlignment = HorizontalAlignment.Left;
            line.ColumnDefinitions.Add(new() { Width = width == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(width) });
            Grid.SetColumn(cell, line.Children.Count);
            line.Children.Add(cell);
        }
        // A background makes the whole row hoverable, not just what is drawn in it.
        var row = new Border { Child = line, Background = Brushes.Transparent, BorderBrush = Look.Line, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 6, 0, 6) };
        row.MouseEnter += (_, _) => ShowFinalBoard(game, row);
        row.MouseLeave += (_, _) => finalBoard.Visibility = Visibility.Collapsed;
        return row;
    }

    void ShowFinalBoard(GameRecord game, UIElement row)
    {
        finalBoard.Child = BoardView.Of("Final board", $"{cards.Name(game.Hero)}, {Ordinal.Of(game.Placement)}", game.FinalBoard, "Not kept for this Game", cards);
        finalBoard.Margin = new Thickness(12, Math.Max(0, row.TranslatePoint(new Point(0, 0), this).Y), 0, 0);
        finalBoard.Visibility = Visibility.Visible;
    }

    /// <summary>Shows the Final board of the Session's Game at an index, as resting on its row does.</summary>
    public void ShowFinalBoard(int index)
    {
        if (index < games.Session.Count) ShowFinalBoard(games.Session[index], rows.Children[2 + index]);
    }
}
