using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>
/// The Session panel, shown between Games on the left of the overlay: your Rating per Mode at the Session's start and now,
/// the Session's Games, then all older Games, newest first.
/// It scrolls, so it is one of the overlay's interactive regions.
/// </summary>
sealed class SessionPanel : Border
{
    readonly StackPanel rows = new();

    public SessionPanel()
    {
        Background = new SolidColorBrush(Color.FromArgb(0xD0, 0x10, 0x10, 0x10));
        BorderBrush = new SolidColorBrush(Color.FromRgb(0x8A, 0x6D, 0x3B));
        BorderThickness = new Thickness(2);
        CornerRadius = new CornerRadius(6);
        Padding = new Thickness(12, 8, 12, 8);
        Width = 630;
        MaxHeight = 640;
        Visibility = Visibility.Collapsed;
        Child = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        // On the 1080p baseline, along the left edge, clear of the game's own buttons.
        Canvas.SetLeft(this, 24);
        Canvas.SetTop(this, 200);
    }

    /// <summary>Shows the panel with the saved Games and your Rating per Mode, naming heroes from the card data.</summary>
    public void Show((IReadOnlyList<GameRecord> Session, IReadOnlyList<GameRecord> Older) games, IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings, Cards cards)
    {
        Visibility = Visibility.Visible;
        rows.Children.Clear();
        rows.Children.Add(Header("Session (last 12 hours)"));
        foreach (var (mode, rating) in ratings.OrderBy(r => r.Key))
            rows.Children.Add(Text($"{mode} Rating: {rating.Start?.ToString() ?? "unknown"} at start, {rating.Now?.ToString() ?? "unknown"} now", Brushes.White));
        if (games.Session.Count == 0) rows.Children.Add(Text("No Games yet", Brushes.Gray));
        foreach (var game in games.Session) rows.Children.Add(Row(game, "HH:mm", cards));
        if (games.Older.Count == 0) return;
        rows.Children.Add(Header("Older Games"));
        foreach (var game in games.Older) rows.Children.Add(Row(game, "MMM d, HH:mm", cards));
    }

    // Hero, Mode, Placement, Rating change ("?" when unknown), APM and end time, in fixed columns that line up across rows;
    // the hero's name takes the width left.
    static Grid Row(GameRecord game, string timeFormat, Cards cards)
    {
        var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        string[] cells = [cards.Name(game.Hero), game.Mode.ToString(), Ordinal(game.Placement), (game.RatingAfter - game.RatingBefore)?.ToString("+0;-0;0") ?? "?",
            game.Apm is { } apm ? $"{apm} APM" : "", game.End.ToString(timeFormat, CultureInfo.InvariantCulture)];
        double[] widths = [0, 64, 50, 56, 76, 128];
        for (var i = 0; i < cells.Length; i++)
        {
            row.ColumnDefinitions.Add(new() { Width = i == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(widths[i]) });
            var cell = Text(cells[i], i == 2 ? Brushes.Gold : Brushes.White);
            cell.Margin = new Thickness(i == 0 ? 0 : 12, 0, 0, 0);
            cell.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetColumn(cell, i);
            row.Children.Add(cell);
        }
        return row;
    }

    static TextBlock Header(string text)
    {
        var header = Text(text, new SolidColorBrush(Color.FromRgb(0xE8, 0xC0, 0x6A)));
        header.FontWeight = FontWeights.Bold;
        header.Margin = new Thickness(0, 6, 0, 4);
        return header;
    }

    static TextBlock Text(string text, Brush color) => new() { Text = text, Foreground = color, FontSize = 18 };

    static string Ordinal(int placement) => placement switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{placement}th" };
}
