using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>In a Game, at the top of the left margin: its turn and your APM, then your Rating, how it moved this Session and the Session's Placements in this Mode.</summary>
sealed class TurnPanel : Border
{
    const int Placements = 7; // what one line holds

    public TurnPanel()
    {
        (Width, Background, CornerRadius, Padding) = (220, Look.Night, new CornerRadius(6), new Thickness(12, 9, 12, 11));
        (HorizontalAlignment, VerticalAlignment, Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(8, 12, 0, 0));
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    /// <summary>Shows the Game on screen with the Session as it was when the Game began.</summary>
    public void Show(Mode mode, int turn, int? apm, SavedGames games, IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings)
    {
        Visibility = Visibility.Visible;
        var rows = new StackPanel { Children = { Look.Ends(Look.Text(turn == 0 ? mode.ToString() : $"Turn {turn}", 22, weight: FontWeights.Bold), Bottom(Look.Text(apm is null ? "" : $"{apm} APM", 14, Look.Muted))) } };
        if (ratings.GetValueOrDefault(mode) is { Now: { } now } rating)
            rows.Children.Add(Look.Ends(Look.Text($"Rating {now}"), Look.Change(now == rating.Start ? null : now - rating.Start, 14)));
        var played = games.Session.Where(g => g.Mode == mode).Take(Placements).Reverse().ToList();
        if (played.Count > 0)
        {
            var places = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var game in played)
            {
                var place = Look.Placement(game);
                place.Margin = new Thickness(0, 0, 4, 0);
                places.Children.Add(place);
            }
            rows.Children.Add(places);
        }
        Child = rows;
    }

    static TextBlock Bottom(TextBlock text)
    {
        (text.VerticalAlignment, text.Margin) = (VerticalAlignment.Bottom, new Thickness(0, 0, 0, 3));
        return text;
    }
}
