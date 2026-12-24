using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>
/// The Combat odds of the latest Combat, or why there are none, at the top centre: from the Combat's first estimate until the next one starts
/// or the client has shown the Game's end. They read like a match's score between your hero and the opponent's; under it a bar splits the outcomes,
/// with the knock-outs at its two ends.
/// </summary>
sealed class CombatOddsPanel : Border
{
    Game? game;
    (Game?, Combat?, Task?) shown; // what Follow last sent, on the follower's thread

    public CombatOddsPanel()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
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
        // The odds of Duos Combats stay in the console until they prove as good as Solo's.
        var odds = game is { Mode: Mode.Solo } ? game.CombatOdds : null;
        Child = odds switch
        {
            null => null,
            CombatOdds.Odds known => Chart(known, game!.Hero, game.Combat?.Opponent),
            _ => new Cut(14, 14)
            {
                Background = Look.Night, Padding = new Thickness(28, 8, 28, 9),
                Child = Look.SideBySide(10, Look.Symbol(Look.Warning, 20, Look.Gold), new TextBlock { Text = CombatOddsText.Of(odds), MaxWidth = 540, TextWrapping = TextWrapping.Wrap, FontSize = 20, Foreground = Look.Ink }),
            },
        };
        Visibility = odds is null ? Visibility.Collapsed : Visibility.Visible;
    }

    static StackPanel Chart(CombatOdds.Odds odds, string? hero, string? opponent)
    {
        const double Slant = 20;
        var overlap = new Thickness(4 - Slant, 0, 0, 0);
        var theirs = Art.Slice(opponent, 112, 74, -Slant, 0);
        theirs.Margin = overlap;
        var score = new StackPanel
        {
            Orientation = Orientation.Horizontal, Height = 74,
            Children =
            {
                Art.Slice(hero, 96, 74, 0, Slant),
                new Cut(Slant, Slant)
                {
                    Width = 176, Margin = overlap, Background = Look.Good,
                    Child = Look.SideBySide(8, Look.Text("Win", 27, Look.OnBright, FontWeights.Bold), Look.Figure($"{odds.Win:0}", 70, Look.OnBright)).Centered(),
                },
                new Cut(Slant, -Slant)
                {
                    Width = 144, Margin = overlap, Background = Look.Night,
                    Child = new StackPanel { Children = { Look.Text("Tie", 18, Look.Muted).Centered(), Look.Figure($"{odds.Tie:0}", 36).Centered() } }.Centered(),
                },
                new Cut(-Slant, -Slant)
                {
                    Width = 176, Margin = overlap, Background = Look.Bad,
                    Child = Look.SideBySide(8, Look.Figure($"{odds.Loss:0}", 70, Look.OnBright), Look.Text("Loss", 27, Look.OnBright, FontWeights.Bold)).Centered(),
                },
                theirs,
            },
        };

        var bar = new Grid { Height = 9, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var (share, color) in new[]
        {
            (odds.KnocksOut, Look.GoodStrong), (odds.Win - odds.KnocksOut, Look.Good), (odds.Tie, Look.Even),
            (odds.Loss - odds.KnockedOut, Look.Bad), (odds.KnockedOut, Look.BadStrong),
        })
        {
            if (share < 0.5) continue; // thinner than the gap between two parts
            bar.ColumnDefinitions.Add(new() { Width = new GridLength(share, GridUnitType.Star) });
            var part = new Border { Background = color, Margin = new Thickness(bar.Children.Count == 0 ? 0 : 3, 0, 0, 0) };
            Grid.SetColumn(part, bar.Children.Count);
            bar.Children.Add(part);
        }

        // The skulls have the colours of the bar's two ends, and tell what those are.
        var knocksOut = new Cut(0, 10)
        {
            Height = 30, Padding = new Thickness(12, 0, 22, 0), Background = Look.Night, HorizontalAlignment = HorizontalAlignment.Left,
            Child = Look.SideBySide(7, Look.Symbol(Look.Skull, 16, Look.GoodStrong), Look.Text($"Knocks opponent out {odds.KnocksOut:0}%", 19)),
        };
        var knockedOut = new Cut(10, 0)
        {
            Height = 30, Padding = new Thickness(22, 0, 12, 0), Background = Look.Night,
            Child = Look.SideBySide(7, Look.Text($"Knocks you out {odds.KnockedOut:0}%", 19), Look.Symbol(Look.Skull, 16, Look.BadStrong)),
        };
        return new() { Width = 640, Children = { score, bar, Look.Ends(knocksOut, knockedOut) } };
    }
}
