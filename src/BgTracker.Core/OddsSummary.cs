namespace BgTracker;

/// <summary>How well the Combat odds of a Mode's checked Combats matched how the Combats ended, and how often there were none.</summary>
/// <param name="Unknown">Combats without an estimate, such as those without a single attack.</param>
/// <param name="UnmodelledEffects">Unsupported Combats with an effect the engine can't model.</param>
/// <param name="AbsentCards">Unsupported Combats with a card the engine's card data doesn't have; one can count in both.</param>
/// <param name="ToBlame">The cards that made odds unsupported, by their real names, each with the number of Combats it did so in, most first.</param>
/// <param name="Win">The score of the chances to win.</param>
/// <param name="Loss">The score of the chances to lose.</param>
public sealed record OddsSummary(int Combats, int WithOdds, int Unsupported, int TooFewSimulations, int Unknown,
    int UnmodelledEffects, int AbsentCards, IReadOnlyList<(string Card, int Combats)> ToBlame, OddsScore Win, OddsScore Loss)
{
    public static OddsSummary Of(IEnumerable<CheckedCombat> all, Mode mode)
    {
        var combats = all.Where(c => c.Mode == mode).ToList();
        var unsupported = combats.Where(c => c.Odds is CombatOdds.Unsupported).ToList();
        var scored = combats.Where(c => c is { Odds: CombatOdds.Odds, Result: not null }).Select(c => (Odds: (CombatOdds.Odds)c.Odds!, c.Result!.Damage)).ToList();
        return new(combats.Count,
            WithOdds: combats.Count(c => c.Odds is CombatOdds.Odds),
            unsupported.Count,
            TooFewSimulations: combats.Count(c => c.Odds is CombatOdds.TooFewSimulations),
            Unknown: combats.Count(c => c.Odds is null),
            UnmodelledEffects: unsupported.Count(c => c.Estimate!.Unsupported.Count > 0),
            AbsentCards: unsupported.Count(c => c.Estimate!.Absent.Count > 0),
            ToBlame: [.. unsupported.SelectMany(c => c.ToBlame).CountBy(card => card).OrderByDescending(c => c.Value).Select(c => (c.Key, c.Value))],
            Win: OddsScore.Of([.. scored.Select(c => (c.Odds.Win, c.Damage > 0))]),
            Loss: OddsScore.Of([.. scored.Select(c => (c.Odds.Loss, c.Damage < 0))]));
    }
}

/// <summary>How well the chances given to one outcome, over a number of Combats, matched how often it happened.</summary>
/// <param name="Brier">The Brier score: the mean squared distance between the chance, 0 to 1, and what happened, 0 or 1. 0 is perfect; not a number without Combats.</param>
/// <param name="Buckets">The Combats by chance, 10 points to a bucket, without the empty buckets.</param>
public sealed record OddsScore(int Combats, double Brier, IReadOnlyList<OddsBucket> Buckets)
{
    internal static OddsScore Of(IReadOnlyList<(double Percent, bool Happened)> chances) => new(chances.Count,
        chances.Select(c => Math.Pow(c.Percent / 100 - (c.Happened ? 1 : 0), 2)).DefaultIfEmpty(double.NaN).Average(),
        [.. chances.GroupBy(c => Math.Min((int)(c.Percent / 10), 9)).OrderBy(b => b.Key).Select(b =>
            new OddsBucket(10 * b.Key, 10 * b.Key + 10, b.Count(), b.Average(c => c.Percent), 100.0 * b.Count(c => c.Happened) / b.Count()))]);
}

/// <summary>Combats whose chance was From to To percent: the mean of those chances next to how often it happened, both in percent.</summary>
public sealed record OddsBucket(int From, int To, int Combats, double MeanOdds, double Happened);
