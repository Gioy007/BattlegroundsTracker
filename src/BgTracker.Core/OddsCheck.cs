namespace BgTracker;

/// <summary>How a Combat really ended.</summary>
/// <param name="Damage">What the opponent's hero took; negative when ours did, 0 for a tie.</param>
/// <param name="LoserKnockedOut">The damage knocked the hero that took it out of the Game.</param>
public sealed record CombatResult(int Turn, int Damage, bool LoserKnockedOut);

/// <summary>A Solo Combat of a saved Power.log: what its simulations gave next to how it really ended. Each is null when unknown.</summary>
/// <param name="Opponent">Card ID of the opponent's hero.</param>
public sealed record CheckedCombat(int Turn, string? Opponent, CombatEstimate? Estimate, CombatResult? Result)
{
    /// <summary>The Combat odds the Game has of this Combat; null when unknown.</summary>
    public CombatOdds? Odds => Estimate is null ? null : CombatOdds.From(Estimate);
}

/// <summary>
/// Checks the Combat odds of a saved Power.log against how its Solo Combats really ended, for the console.
/// The real results stay here: the Game and the overlay must never have them.
/// </summary>
public sealed class OddsCheck
{
    readonly Tracker tracker;
    readonly List<CheckedCombat> combats = [];
    Combat? combat; // the one the last of them is about
    Recorder? engine;

    public OddsCheck(Func<int, Cards> loadCards, Func<int, CinderEngine> newEngine) =>
        tracker = new(loadCards, newOddsEngine: build => engine = new(newEngine(build)));

    /// <summary>The log's Solo Combats so far.</summary>
    public IReadOnlyList<CheckedCombat> Combats => combats;

    /// <summary>Takes the next log line, and waits for the Combat odds it brings.</summary>
    public void Feed(string line)
    {
        tracker.Feed(line);
        tracker.CombatOddsEstimate.Wait();
        if (tracker.Game is not { HasCombatOdds: true, Combat: { } latest }) return;
        if (!ReferenceEquals(latest, combat))
        {
            combat = latest;
            combats.Add(new(latest.Turn, latest.Opponent, null, null));
            engine?.Latest = null;
        }
        var current = combats[^1];
        // Until this Combat's first attack, the engine's latest one is the Combat before.
        var result = current.Result ?? (ObservedResult() is { } observed && observed.Turn == latest.Turn ? observed : null);
        combats[^1] = current with { Estimate = engine?.Latest, Result = result };
    }

    // An engine that a line broke fails every call: it is dropped, and the Combats are unknown until the next Game brings a new one.
    CombatResult? ObservedResult()
    {
        try { return engine?.ObservedResult(); }
        catch (InvalidOperationException) { engine = null; return null; }
    }

    // Keeps the latest estimate, which tells why the Combat odds are unsupported, and gives the real results, which the tracker must not have.
    sealed class Recorder(CinderEngine engine) : ICombatOddsEngine
    {
        public CombatEstimate? Latest { get; set; }
        public CombatResult? ObservedResult() => engine.ObservedResult();
        public bool Feed(string line) => engine.Feed(line);
        public CombatEstimate Estimate() => Latest = engine.Estimate();
    }
}
