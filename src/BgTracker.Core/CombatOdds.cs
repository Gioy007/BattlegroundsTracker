namespace BgTracker;

/// <summary>The Combat odds of a Combat, or why there are none.</summary>
public abstract record CombatOdds
{
    /// <summary>Your chances, as percentages of the completed simulations.</summary>
    /// <param name="KnocksOut">The chance that the Combat knocks the opponent out of the Game.</param>
    /// <param name="KnockedOut">The chance that it knocks you out.</param>
    public sealed record Odds(double Win, double Tie, double Loss, double KnocksOut, double KnockedOut, int Simulations) : CombatOdds;

    /// <summary>The engine can't model something in the Combat: any odds would be wrong.</summary>
    /// <param name="Cards">Names of the cards to blame, each once; a hidden secret is only "a secret".</param>
    public sealed record Unsupported(IReadOnlyList<string> Cards) : CombatOdds;

    /// <summary>Time ran out before enough simulations completed.</summary>
    public sealed record TooFewSimulations(int Completed) : CombatOdds;

    const int MinSimulations = 500;

    internal static CombatOdds From(CombatEstimate estimate)
    {
        if (estimate.Unsupported.Concat(estimate.Absent).Select(c => c.HiddenSecret ? "a secret" : c.Name).Distinct().ToList() is { Count: > 0 } cards) return new Unsupported(cards);
        if (!estimate.Exact && estimate.Completed < MinSimulations) return new TooFewSimulations(estimate.Completed);
        double Percent(int count) => 100.0 * count / estimate.Completed;
        return new Odds(Percent(estimate.Wins), Percent(estimate.Ties), Percent(estimate.Losses),
            Percent(estimate.KnocksOut), Percent(estimate.KnockedOut), estimate.Completed);
    }
}

// Combat odds: the engine follows every line, and simulates live Solo Combats off the log follower's thread.
public sealed partial class Tracker
{
    ICombatOddsEngine? oddsEngine;
    List<string>? gameHeader; // the game's lines up to its build, which an engine created there still has to see
    Combat? pastCombat; // the latest Combat whose first attack is in the log's past
    volatile int snapshots; // counts the snapshots to estimate

    /// <summary>The estimates under way of the latest Combat's odds; completed when there are none.</summary>
    public Task CombatOddsEstimate { get; private set; } = Task.CompletedTask;

    // The engine needs the card data of the log's build. One that couldn't be created, or broke, is tried again at the next game.
    void CreateOddsEngine()
    {
        try
        {
            if (oddsEngine is null && newOddsEngine?.Invoke(Cards.Build) is { } engine)
            {
                foreach (var line in gameHeader ?? []) engine.Feed(line);
                oddsEngine = engine;
            }
        }
        catch (Exception) { } // no engine, no odds
        gameHeader = null;
    }

    void FeedOddsEngine(string line)
    {
        gameHeader?.Add(line);
        if (oddsEngine is not { } engine) return;
        try { if (!engine.Feed(line)) return; }
        catch (Exception) { oddsEngine = null; return; } // it missed a line: its boards can't be trusted any more

        if (Game is not { HasCombatOdds: true, Combat: { } combat } game) return;
        if (now < liveFrom) pastCombat = combat;
        if (ReferenceEquals(combat, pastCombat)) return;
        var snapshot = ++snapshots;
        CombatOddsEstimate = CombatOddsEstimate.ContinueWith(_ =>
        {
            if (snapshot != snapshots) return; // a newer snapshot came while this one waited for the estimate before it
            try { game.estimated = Tuple.Create(combat, CombatOdds.From(engine.Estimate())); }
            catch (Exception) { } // the odds stay as they were: unknown, or those of the snapshot before
        }, TaskScheduler.Default);
    }
}
