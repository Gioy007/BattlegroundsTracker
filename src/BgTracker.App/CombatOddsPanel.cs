using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>
/// The Combat odds of the latest Combat, or why there are none, at the top centre: from the Combat's first estimate until the next one starts
/// or the client has shown the Game's end. They read like a match's score between your hero and the opponent's, in Duos between both heroes of
/// the two teams; under it a bar splits the outcomes, with the knock-outs at its two ends. Beside the heroes are the chance that each side
/// knocks the other out, and on the side of the loss the damage it does, from the least to the most.
/// </summary>
sealed class CombatOddsPanel : Border
{
    Game? game;
    (Game?, Combat?, Task?) shown; // what Follow last sent, on the follower's thread

    public CombatOddsPanel()
    {
        VerticalAlignment = VerticalAlignment.Top;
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
                HorizontalAlignment = HorizontalAlignment.Center, Background = Look.Night, Padding = new Thickness(20, 5, 20, 6),
                Child = Look.SideBySide(7, Look.Symbol(Look.Warning, 14, Look.Gold), new TextBlock { Text = CombatOddsText.Of(odds), MaxWidth = 340, TextWrapping = TextWrapping.Wrap, FontSize = 15, Foreground = Look.Ink }),
            },
        };
        Visibility = odds is null ? Visibility.Collapsed : Visibility.Visible;
    }

    static Grid Chart(CombatOdds.Odds odds, Game game)
    {
        const double Slant = 10, High = 38;
        var overlap = new Thickness(3 - Slant, 0, 0, 0);
        // A hero of our team, or of theirs with the slant the other way.
        Cut Hero(string? hero, double slant)
        {
            var slice = Art.Slice(hero, 58, High, slant, slant);
            slice.Margin = overlap;
            return slice;
        }
        var score = new StackPanel
        {
            Orientation = Orientation.Horizontal, Height = High,
            Children =
            {
                Hero(game.Hero, Slant),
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
                Hero(game.Combat?.Opponent, -Slant),
            },
        };
        if (game.Combat?.Teammate is { } teammate) score.Children.Insert(0, Hero(teammate, Slant));
        if (game.Combat?.OpponentTeammate is { } theirTeammate) score.Children.Add(Hero(theirTeammate, -Slant));
        ((Cut)score.Children[0]).Margin = default;

        var bar = new Grid { Height = 5, Margin = new Thickness(0, 3, 0, 0) };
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

        // The skulls have the colours of the bar's two ends, and stand on the side that knocks out; none without a chance of it.
        var knocksOut = odds.KnocksOut < 0.5 ? null : Look.SideBySide(6, Look.Symbol(Look.Skull, 15, Look.GoodStrong), Look.Figure($"{odds.KnocksOut:0}%", 18)).Centered();
        var knockedOut = odds.KnockedOut < 0.5 ? null : Look.SideBySide(6, Look.Figure($"{odds.KnockedOut:0}%", 18), Look.Symbol(Look.Skull, 15, Look.BadStrong)).Centered();
        var damage = odds.Loss < 0.5 ? null : Look.Text(CombatOddsText.DamageOf(odds), 13).Centered();
        // As much room on both sides keeps the score at the centre.
        var chart = new Grid { ColumnDefinitions = { new(), new() { Width = GridLength.Auto }, new() } };
        void Place(int column, UIElement element)
        {
            Grid.SetColumn(element, column);
            chart.Children.Add(element);
        }
        void Beside(int column, double slant, HorizontalAlignment side, Thickness margin, params FrameworkElement?[] lines)
        {
            if (lines.All(line => line is null)) return;
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            foreach (var line in lines.OfType<FrameworkElement>()) stack.Children.Add(line);
            Place(column, new Cut(slant, slant)
            {
                Height = High, Padding = new Thickness(Slant + 6, 0, Slant + 6, 0), Margin = margin, Background = Look.Night,
                HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Top, Child = stack,
            });
        }
        Beside(0, Slant, HorizontalAlignment.Right, new Thickness(0, 0, 3 - Slant, 0), knocksOut);
        Place(1, new StackPanel { Children = { score, bar } });
        Beside(2, -Slant, HorizontalAlignment.Left, overlap, knockedOut, damage);
        return chart;
    }
}
