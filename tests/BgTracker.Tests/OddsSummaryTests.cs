using BgTracker;

public class OddsSummaryTests
{
    // Five Combats with odds and a known result: win/tie/loss odds, then the damage dealt.
    static readonly CheckedCombat[] Scored =
    [
        Combat(80, 0, 20, damage: 3),
        Combat(80, 10, 10, damage: -2),
        Combat(100, 0, 0, damage: 7),
        Combat(0, 70, 30, damage: 0),
        Combat(0, 0, 100, damage: -4),
    ];

    [Fact]
    public void TheBrierScoreIsTheMeanSquaredDistanceBetweenTheOddsAndWhatHappened()
    {
        var summary = OddsSummary.Of(Scored, Mode.Solo);

        // Wins: 0.2², 0.8², 0, 0 and 0 make 0.68. Losses: 0.2², 0.9², 0, 0.3² and 0 make 0.94.
        Assert.Equal(0.136, summary.Win.Brier, precision: 9);
        Assert.Equal(0.188, summary.Loss.Brier, precision: 9);
    }

    [Fact]
    public void EachModeHasItsOwnSummary()
    {
        CheckedCombat[] combats = [.. Scored, Combat(50, 0, 50, damage: 3) with { Mode = Mode.Duos }];

        Assert.Equal((5, 0.136), (OddsSummary.Of(combats, Mode.Solo).Combats, Math.Round(OddsSummary.Of(combats, Mode.Solo).Win.Brier, 9)));
        Assert.Equal((1, 0.25), (OddsSummary.Of(combats, Mode.Duos).Combats, OddsSummary.Of(combats, Mode.Duos).Win.Brier));
    }

    [Fact]
    public void TheBucketsCompareTheMeanOddsWithHowOftenItHappened()
    {
        var summary = OddsSummary.Of(Scored, Mode.Solo);

        Assert.Equal([new(From: 0, To: 10, Combats: 2, MeanOdds: 0, Happened: 0), new(80, 90, 2, 80, 50), new(90, 100, 1, 100, 100)], summary.Win.Buckets);
        // 10%, 20% and 30% open their buckets; 100% belongs to the last one.
        Assert.Equal([new(0, 10, 1, 0, 0), new(10, 20, 1, 10, 100), new(20, 30, 1, 20, 0), new(30, 40, 1, 30, 0), new(90, 100, 1, 100, 100)], summary.Loss.Buckets);
    }

    [Fact]
    public void CombatsWithoutOddsOrWithoutAResultAreCountedButNotScored()
    {
        var unsupported = new CombatEstimate(1000, 1000, 0, 0, 0, 0, Exact: false, Unsupported: [new("Card A", "a secret"), new("Card B")], Absent: []);

        var summary = OddsSummary.Of([
            .. Scored,
            Combat(100, 0, 0, damage: null),
            new(Mode.Solo, 6, null, unsupported, new(6, -3, false)),
            new(Mode.Solo, 7, null, unsupported with { Unsupported = [], Absent = [new("Card B")] }, new(7, -3, false)),
            new(Mode.Solo, 8, null, new(499, 499, 0, 0, 0, 0, Exact: false, [], []), new(8, -3, false)),
            new(Mode.Solo, 9, null, Estimate: null, new(9, -3, false)),
        ], Mode.Solo);

        Assert.Equal((10, 6, 2, 1, 1), (summary.Combats, summary.WithOdds, summary.Unsupported, summary.TooFewSimulations, summary.Unknown));
        Assert.Equal((1, 1), (summary.UnmodelledEffects, summary.AbsentCards));
        Assert.Equal([("Card B", 2), ("Card A", 1)], summary.ToBlame); // Card A by its real name, although the game hides it
        Assert.Equal((5, 5), (summary.Win.Combats, summary.Loss.Combats));
        Assert.Equal(0.136, summary.Win.Brier, precision: 9);
    }

    static CheckedCombat Combat(int win, int tie, int loss, int? damage) => new(Mode.Solo, 1, null,
        new(Completed: 1000, 10 * win, 10 * tie, 10 * loss, 0, 0, Exact: false, [], []), damage is { } d ? new(1, d, false) : null);
}
