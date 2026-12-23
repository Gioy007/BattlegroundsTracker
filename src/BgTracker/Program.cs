using System.Globalization;
using BgTracker;

using var http = new HttpClient();
Cards LoadCards(int build)
{
    var cards = Cards.Load(build, Cards.CacheDir, http);
    Console.WriteLine(cards == Cards.None ? $"# No card data for build {build}: showing card IDs"
        : cards.Build == build ? $"# Card data for build {build}" : $"# No card data for build {build} yet: using build {cards.Build}'s");
    return cards;
}

if (args is ["--check-odds", .. var logs])
{
    CheckOdds(logs);
    return;
}

var replaying = args.Length > 0;
Tracker NewTracker(string logPath) => new(LoadCards, launchStart: PowerLog.LaunchStart(logPath),
    liveFrom: replaying ? default : DateTime.Now, // a replayed log has no past: every Combat gets its odds
    newOddsEngine: CinderEngine.FromCache);

var tracker = new Tracker(); // replaced by the log's own tracker before its first line
var report = new Report();
Action<string> feed = line =>
{
    tracker.Feed(line);
    if (replaying) tracker.CombatOddsEstimate.Wait(); // a replay outruns the estimates: wait, so that each prints at its own Combat
    report.Print(tracker);
};

if (replaying)
{
    // Replay a saved Power.log and exit. Only the app saves Games: importing old logs is out of scope.
    tracker = NewTracker(args[0]);
    PowerLog.Replay(args[0], feed);
    return;
}

var logsDir = PowerLog.LogsDir();
Console.WriteLine($"Watching {logsDir} (Ctrl+C to quit)");
PowerLog.Follow(logsDir, path => { tracker = NewTracker(path); Console.WriteLine($"# {path}"); }, feed);

// Replays saved Power.logs and compares the Combat odds of their Solo Combats with how these really ended. It never saves Games.
void CheckOdds(string[] logs)
{
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    var combats = new List<CheckedCombat>();
    foreach (var log in logs)
    {
        Console.WriteLine($"# {log}");
        var cards = Cards.None;
        var check = new OddsCheck(build => cards = LoadCards(build), CinderEngine.FromCache);
        PowerLog.Replay(log, check.Feed);
        foreach (var c in check.Combats)
            Console.WriteLine($"Turn {c.Turn}: Combat against {cards.Name(c.Opponent ?? "?")}: {(c.Odds is null ? "unknown" : Report.Describe(c.Odds))} -> {Describe(c.Result)}");
        combats.AddRange(check.Combats);
    }

    var summary = OddsSummary.Of(combats);
    Console.WriteLine();
    Console.WriteLine($"{summary.Combats} Solo Combats: {summary.WithOdds} with odds, {summary.Unsupported} unsupported, {summary.TooFewSimulations} with too few simulations, {summary.Unknown} unknown");
    if (summary.Unsupported > 0)
    {
        Console.WriteLine($"Unsupported because of effects the engine can't model: {summary.UnmodelledEffects}, of cards missing from the card data: {summary.AbsentCards}");
        Console.WriteLine("Cards to blame, by Combats:");
        foreach (var (card, count) in summary.ToBlame) Console.WriteLine($"{count,5}  {card}");
    }
    PrintScore("Win", summary.Win);
    PrintScore("Loss", summary.Loss);

    static string Describe(CombatResult? result) => result switch
    {
        null => "unknown",
        { Damage: 0 } => "tie",
        { Damage: > 0 } => "win" + (result.LoserKnockedOut ? ", opponent knocked out" : ""),
        _ => "loss" + (result.LoserKnockedOut ? ", you are knocked out" : ""),
    };

    static void PrintScore(string outcome, OddsScore score)
    {
        if (score.Combats == 0) return;
        Console.WriteLine($"{outcome} odds: Brier score {score.Brier:0.000} over {score.Combats} Combats");
        Console.WriteLine("     odds  Combats  mean odds  happened");
        foreach (var b in score.Buckets) Console.WriteLine($"{$"{b.From}-{b.To}%",9}{b.Combats,9}{b.MeanOdds,10:0}%{b.Happened,9:0}%");
    }
}

/// <summary>Prints, in English, what changed in the tracker's Game since the previous line.</summary>
sealed class Report
{
    Game? game;
    string? hero;
    int tier, triples;
    Combat? combat;
    int? placement;
    IReadOnlyList<string>? lobbyTribes;
    IReadOnlyList<Counter> counters = [];
    string? odds; // of the latest Combat, as printed
    readonly HashSet<LastSeenBoard> boards = [];

    public void Print(Tracker tracker)
    {
        if (tracker.Game is not { } now) return;
        var cards = tracker.Cards;
        if (now != game)
        {
            (game, hero, tier, triples, combat, odds, placement, lobbyTribes) = (now, null, 0, 0, null, null, null, null);
            boards.Clear();
            counters = [];
            Console.WriteLine($"Game started: {now.Mode}");
        }
        if (now.Hero != hero)
        {
            hero = now.Hero;
            Console.WriteLine($"Heroes offered: {string.Join(", ", now.HeroesOffered.Select(cards.Name))}");
            Console.WriteLine($"Hero picked: {cards.Name(hero!)}");
        }
        if (now.Tier != tier) Console.WriteLine($"Tier {tier = now.Tier}");
        if (now.Triples != triples) Console.WriteLine($"Triples: {triples = now.Triples}");
        if (now.LobbyTribes != lobbyTribes) Console.WriteLine($"Lobby tribes: {string.Join(", ", lobbyTribes = now.LobbyTribes!)}");
        if (combat != null && odds == null && now.HasCombatOdds && (now.Combat != combat || now.Placement != placement))
            Console.WriteLine($"  Combat odds of turn {combat.Turn}: unknown");
        if (now.Combat != combat)
        {
            (combat, odds) = (now.Combat!, null);
            Console.WriteLine($"Turn {combat.Turn}: Combat against {cards.Name(combat.Opponent ?? "?")}");
            Console.WriteLine($"  Your board: {Describe(now.Board, cards)}");
        }
        if (now.Counters != counters) Console.WriteLine($"Counters: {string.Join(", ", (counters = now.Counters).Select(c => $"{c.Name} {c.Value}"))}");
        foreach (var board in now.LastSeenBoards.Values.Where(boards.Add))
            Console.WriteLine($"  Last-seen board of {cards.Name(board.Hero)} (turn {board.Turn}): {Describe(board.Minions, cards)}");
        // Printed again when a better-known snapshot of the Combat changes them.
        if (now.CombatOdds is { } latest && Describe(latest) is var text && text != odds) Console.WriteLine($"  Combat odds: {odds = text}");
        if (now.Placement != placement) Console.WriteLine($"Game over: Placement {placement = now.Placement}" + (now.Apm is { } apm ? $", {apm} APM" : ""));
    }

    static string Describe(IReadOnlyList<Minion> board, Cards cards) => board.Count == 0 ? "empty"
        : string.Join(", ", board.Select(m => $"{cards.Name(m.CardId)} {m.Attack}/{m.Health}{(m.Golden ? " golden" : "")}"));

    /// <summary>What the overlay says about the odds, on one line.</summary>
    public static string Describe(CombatOdds odds) => CombatOddsText.Of(odds).Replace("\n", "   ");
}
