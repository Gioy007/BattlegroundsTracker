using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>A hero and a board of minions, left to right: pictures with what they have, such as Taunt, their stats and names, the Golden ones in gold.</summary>
static class BoardView
{
    /// <summary>A title and a note next to it, then the hero and the board, or what to say when there is none.</summary>
    public static StackPanel Of(string hero, string title, FrameworkElement note, IReadOnlyList<Minion>? board, string missing, Cards cards)
    {
        const double Height = 138, Slant = 16;
        var heading = new Cut(0, 14)
        {
            Height = 40, Padding = new Thickness(14, 0, 34, 0), Background = Look.Gold, HorizontalAlignment = HorizontalAlignment.Left,
            Child = Look.SideBySide(14, Look.Figure(title, 30, Look.OnBright), note),
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { Art.Slice(hero, 150, Height, 0, Slant) } };
        if (board is not { Count: > 0 })
            row.Children.Add(new Cut(Slant, Slant) { Padding = new Thickness(30, 0, 34, 0), Background = Look.Night, Child = Look.Text(board is null ? missing : "Empty board", 22) });
        foreach (var minion in board ?? []) row.Children.Add(Of(minion, Height, Slant, cards));
        foreach (FrameworkElement part in row.Children) part.Margin = new Thickness(part == row.Children[0] ? 0 : 6 - Slant, 0, 0, 0);
        return new() { Children = { heading, row } };
    }

    static readonly (MinionKeywords, string)[] Words =
        [.. Enum.GetValues<MinionKeywords>().Where(k => k != MinionKeywords.None).Select(k => (k, k == MinionKeywords.DivineShield ? "Divine Shield" : $"{k}"))];

    static Cut Of(Minion minion, double height, double slant, Cards cards)
    {
        var (back, attack, health, ink) = minion.Golden ? (Look.Gold, Look.OnBright, Look.OnBright, Look.OnBright) : (Look.Deep, Look.Gold, Look.Bad, Look.Ink);
        // A long name shrinks to fit.
        var name = new Viewbox { Height = 17, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(4, 0, 14, 0), Child = Look.Text(cards.Name(minion.CardId), 14, ink) };
        var stats = Look.Ends(Look.Figure($"{minion.Attack}", 28, attack), Look.Figure($"{minion.Health}", 28, health));
        stats.Margin = new Thickness(14, 0, 22, 0);
        var keywords = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 12, 2) };
        foreach (var (keyword, word) in Words)
            if (minion.Keywords.HasFlag(keyword))
                keywords.Children.Add(new Border { Background = Look.Night, Margin = new Thickness(0, 2, 2, 0), Padding = new Thickness(4, 0, 4, 1), Child = Look.Text(word, 13, weight: FontWeights.SemiBold) });
        var picture = new Grid { Children = { Art.Slice(minion.CardId, 116, 86, 0, 0), keywords } };
        return new(slant, slant)
        {
            Width = 116, Height = height, Background = back,
            Child = new StackPanel { Children = { picture, stats, name } },
        };
    }
}
