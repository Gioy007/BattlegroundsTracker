namespace BgTracker;

/// <summary>The Combat odds of a Combat, or why there are none.</summary>
public abstract record CombatOdds
{
    /// <summary>Your chances, as percentages of the completed simulations.</summary>
    /// <param name="KnocksOut">The chance that the Combat knocks the opponent, or in Duos the opponents' team, out of the Game.</param>
    /// <param name="KnockedOut">The chance that it knocks you, or in Duos your team, out.</param>
    /// <param name="LeastLoss">The least damage a loss did to you, or in Duos to your team; 0 without a loss.</param>
    /// <param name="WorstLoss">The most damage a loss did; 0 without a loss. One too rare to be simulated can do less or more.</param>
    public sealed record Odds(double Win, double Tie, double Loss, double KnocksOut, double KnockedOut, int Simulations, int LeastLoss = 0, int WorstLoss = 0) : CombatOdds;

    /// <summary>The engine can't model something in the Combat: any odds would be wrong.</summary>
    /// <param name="Cards">Names of the cards to blame, each once; one that the game hides is only "a secret" or "a hidden card".</param>
    public sealed record Unsupported(IReadOnlyList<string> Cards) : CombatOdds;

    /// <summary>Time ran out before enough simulations completed.</summary>
    public sealed record TooFewSimulations(int Completed) : CombatOdds;

    const int MinSimulations = 500;

    internal static CombatOdds From(CombatEstimate estimate)
    {
        if (estimate.Unsupported.Concat(estimate.Absent).Select(c => c.OnScreen ?? c.Name).Distinct().ToList() is { Count: > 0 } cards) return new Unsupported(cards);
        if (!estimate.Exact && estimate.Completed < MinSimulations) return new TooFewSimulations(estimate.Completed);
        double Percent(int count) => 100.0 * count / estimate.Completed;
        return new Odds(Percent(estimate.Wins), Percent(estimate.Ties), Percent(estimate.Losses),
            Percent(estimate.KnocksOut), Percent(estimate.KnockedOut), estimate.Completed, estimate.LeastLoss, estimate.WorstLoss);
    }
}

// Combat odds: the engine follows every line, and simulates live Combats off the log follower's thread.
public sealed partial class Tracker
{
    // The log writes a Duos Combat in one burst: this long after its first attack, it has told which Reserve boards enter and how they stand then.
    static readonly TimeSpan DuosWait = TimeSpan.FromSeconds(0.25);

    ICombatOddsEngine? oddsEngine;
    List<string>? gameHeader; // the game's lines up to its build, which an engine created there still has to see
    Combat? pastCombat; // the latest Combat whose first attack is in the log's past
    volatile int snapshots; // counts the snapshots to estimate
    Combat? duosCombat; // the latest Duos Combat with a first attack
    DateTime? duosEstimateAt; // when its one estimate is due; null once started

    /// <summary>The estimates under way of the latest Combat's odds; completed when there are none.</summary>
    public Task CombatOddsEstimate { get; private set; } = Task.CompletedTask;

    // The engine needs the card data. One that couldn't be created, or broke, is tried again at the next game.
    void CreateOddsEngine()
    {
        try
        {
            if (oddsEngine is null && newOddsEngine?.Invoke() is { } engine)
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
        bool newSnapshot;
        try { newSnapshot = engine.Feed(line); }
        catch (Exception) { oddsEngine = null; return; } // it missed a line: its boards can't be trusted any more

        if (Game is not { Combat: { } combat } game) return;
        if (newSnapshot && now < liveFrom) pastCombat = combat;
        if (game.Mode == Mode.Duos ? !DuosEstimateIsDue(combat, newSnapshot) : !newSnapshot) return;
        if (ReferenceEquals(combat, pastCombat)) return;
        var snapshot = ++snapshots;
        CombatOddsEstimate = CombatOddsEstimate.ContinueWith(_ =>
        {
            if (snapshot != snapshots) return; // a newer snapshot came while this one waited for the estimate before it
            try { game.estimated = Tuple.Create(combat, CombatOdds.From(engine.Estimate())); }
            catch (Exception) { } // the odds stay as they were: unknown, or those of the snapshot before
        }, TaskScheduler.Default);
    }

    // Duos odds never change, and come after the same wait in every Combat: when they came or changed would tell that a Reserve board had to enter (ADR 0004).
    bool DuosEstimateIsDue(Combat combat, bool newSnapshot)
    {
        if (newSnapshot && !ReferenceEquals(combat, duosCombat)) (duosCombat, duosEstimateAt) = (combat, now + DuosWait);
        if (!ReferenceEquals(combat, duosCombat) || duosEstimateAt is not { } due || now < due) return false;
        duosEstimateAt = null;
        return true;
    }
}
