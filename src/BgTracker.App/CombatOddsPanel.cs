using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>
/// The Combat odds of the latest Combat, or why there are none, at the top centre: from the Combat's first estimate until the next one starts
/// or the client has shown the Game's end. They read like a match's score between your hero and the opponent's, in Duos for the two teams;
/// under it a bar splits the outcomes, with the knock-outs at its two ends, and on the side of the loss the most damage it can do.
/// </summary>
sealed class CombatOddsPanel : Border
{
    Game? game;
    (Game?, Combat?, Task?) shown; // what Follow last sent, on the follower's thread

    public CombatOddsPanel()
    {
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Top);
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    /// <summary>
    /// Called on the log follower's thread after each line: takes the Game on screen, and shows its latest Combat odds now and when the estimate
    /// under way ends, which may be long before the next line.
    /// </summary>
    public void Follow(Tracker tracker)
    {
        var (onScreen, estimate) = (tracker.GameOnScreen, tracker.CombatOddsEstimate);
        var now = (onScreen, onScreen?.Combat, estimate);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() => { game = onScreen; Update(); });
        estimate.ContinueWith(_ => Dispatcher.InvokeAsync(Update), TaskScheduler.Default);
    }

    void Update()
    {
        var odds = game?.CombatOdds;
        Child = odds switch
        {
            null => null,
            CombatOdds.Odds known => Chart(known, game!),
            _ => new Cut(10, 10)
            {
                Background = Look.Night, Padding = new Thickness(20, 5, 20, 6),
                Child = Look.SideBySide(7, Look.Symbol(Look.Warning, 14, Look.Gold), new TextBlock { Text = CombatOddsText.Of(odds), MaxWidth = 340, TextWrapping = TextWrapping.Wrap, FontSize = 15, Foreground = Look.Ink }),
            },
        };
        Visibility = odds is null ? Visibility.Collapsed : Visibility.Visible;
    }

    static StackPanel Chart(CombatOdds.Odds odds, Game game)
    {
        const double Slant = 10, High = 38;
        var overlap = new Thickness(3 - Slant, 0, 0, 0);
        var theirs = Art.Slice(game.Combat?.Opponent, 58, High, -Slant, 0);
        theirs.Margin = overlap;
        var score = new StackPanel
        {
            Orientation = Orientation.Horizontal, Height = High,
            Children =
            {
                Art.Slice(game.Hero, 48, High, 0, Slant),
                new Cut(Slant, Slant)
                {
                    Width = 100, Margin = overlap, Background = Look.Good,
                    Child = Look.SideBySide(5, Look.Text("Win", 15, Look.OnBright, FontWeights.Bold), Look.Figure($"{odds.Win:0}", 36, Look.OnBright)).Centered(),
                },
                new Cut(Slant, -Slant)
                {
                    Width = 82, Margin = overlap, Background = Look.Night,
                    Child = Look.SideBySide(5, Look.Text("Tie", 14, Look.Muted), Look.Figure($"{odds.Tie:0}", 24)).Centered(),
                },
                new Cut(-Slant, -Slant)
                {
                    Width = 100, Margin = overlap, Background = Look.Bad,
                    Child = Look.SideBySide(5, Look.Figure($"{odds.Loss:0}", 36, Look.OnBright), Look.Text("Loss", 15, Look.OnBright, FontWeights.Bold)).Centered(),
                },
                theirs,
            },
        };

        var bar = new Grid { Height = 5, Margin = new Thickness(0, 3, 0, 3) };
        foreach (var (share, color) in new[]
        {
            (odds.KnocksOut, Look.GoodStrong), (odds.Win - odds.KnocksOut, Look.Good), (odds.Tie, Look.Even),
            (odds.Loss - odds.KnockedOut, Look.Bad), (odds.KnockedOut, Look.BadStrong),
        })
        {
            if (share < 0.5) continue; // thinner than the gap between two parts
            bar.ColumnDefinitions.Add(new() { Width = new GridLength(share, GridUnitType.Star) });
            var part = new Border { Background = color, Margin = new Thickness(bar.Children.Count == 0 ? 0 : 2, 0, 0, 0) };
            Grid.SetColumn(part, bar.Children.Count);
            bar.Children.Add(part);
        }

        // The skulls have the colours of the bar's two ends, and stand under the side that knocks out; none without a chance of it.
        var (loses, dies) = (odds.Loss >= 0.5, odds.KnockedOut >= 0.5);
        var knocksOut = new Cut(0, 6)
        {
            Height = 20, Padding = new Thickness(8, 0, 14, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left,
            Visibility = odds.KnocksOut < 0.5 ? Visibility.Hidden : Visibility.Visible,
            Child = Look.SideBySide(5, Look.Symbol(Look.Skull, 12, Look.GoodStrong), Look.Text($"{odds.KnocksOut:0}%", 14, weight: FontWeights.SemiBold)),
        };
        var knockedOut = new Cut(6, 0)
        {
            Height = 20, Padding = new Thickness(14, 0, 8, 0), Background = Look.Night,
            Visibility = loses ? Visibility.Visible : Visibility.Hidden,
            Child = Look.SideBySide(10, Look.Text($"Up to {odds.WorstLoss} damage", 14),
                dies ? Look.SideBySide(5, Look.Text($"{odds.KnockedOut:0}%", 14, weight: FontWeights.SemiBold), Look.Symbol(Look.Skull, 12, Look.BadStrong)) : null),
        };
        return new() { Width = 360, Children = { score, bar, Look.Ends(knocksOut, knockedOut) } };
    }
}
