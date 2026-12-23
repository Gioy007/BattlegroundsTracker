using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>A board of minions, left to right: pictures with their stats and names, the Golden ones in gold.</summary>
static class BoardView
{
    /// <summary>A title, a note next to it, and the board, or what to say when there is none.</summary>
    public static StackPanel Of(string title, string note, IReadOnlyList<Minion>? board, string missing, Cards cards)
    {
        var heading = Look.Text(note, 14, Look.Muted);
        (heading.Margin, heading.VerticalAlignment) = (new Thickness(10, 0, 0, 1), VerticalAlignment.Bottom);
        var view = new StackPanel { Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { Look.Text(title, 17, weight: FontWeights.Bold), heading } } } };
        if (board is not { Count: > 0 })
        {
            view.Children.Add(Look.Text(board is null ? missing : "Empty board", 14, Look.Muted));
            return view;
        }
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 10, -4, 0) };
        foreach (var minion in board) row.Children.Add(Of(minion, cards));
        view.Children.Add(row);
        return view;
    }

    static StackPanel Of(Minion minion, Cards cards)
    {
        var name = Look.Text(cards.Name(minion.CardId), 12, minion.Golden ? Look.Gold : Look.Ink);
        (name.TextWrapping, name.TextAlignment, name.MaxHeight, name.Margin) = (TextWrapping.Wrap, TextAlignment.Center, 31, new Thickness(0, 8, 0, 0));
        var frame = new Border { Width = 82, Height = 82, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), BorderBrush = minion.Golden ? Look.Gold : Look.Line };
        return new()
        {
            Width = 88, Margin = new Thickness(4, 0, 4, 0),
            Children =
            {
                new Grid
                {
                    Width = 88, Height = 86,
                    Children = { Art.Portrait(minion.CardId, 80), frame, Stat(minion.Attack, Look.Gold, HorizontalAlignment.Left), Stat(minion.Health, Look.Health, HorizontalAlignment.Right) },
                },
                name,
            },
        };
    }

    static Border Stat(int value, System.Windows.Media.Brush color, HorizontalAlignment side) => new()
    {
        Background = Look.Deep, CornerRadius = new CornerRadius(5), MinWidth = 26, Padding = new Thickness(5, 2, 5, 2),
        HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Bottom,
        Child = new TextBlock { Text = $"{value}", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = color, TextAlignment = TextAlignment.Center },
    };
}
