using BgTracker;

using var http = new HttpClient();
var replaying = args.Length > 0;
Tracker NewTracker(string logPath) => new(build =>
{
    var cards = Cards.Load(build, Cards.CacheDir, http);
    Console.WriteLine(cards == Cards.None ? $"# No card data for build {build}: showing card IDs"
        : cards.Build == build ? $"# Card data for build {build}" : $"# No card data for build {build} yet: using build {cards.Build}'s");
    return cards;
}, launchStart: PowerLog.LaunchStart(logPath),
    liveFrom: replaying ? default : DateTime.Now, // a replayed log has no past: every Combat gets its odds
    newOddsEngine: build => new CinderEngine(File.ReadAllBytes(Cards.CachePath(build, Cards.CacheDir))));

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

/// <summary>Prints, in English, what changed in the tracker's Game since the previous line.</summary>
sealed class Report
{
    Game? game;
    string? hero;
    int tier, triples;
    Combat? combat;
    int? placement;
    IReadOnlyList<string>? lobbyTribes;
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
        if (combat != null && odds == null && now.Mode == Mode.Solo && (now.Combat != combat || now.Placement != placement))
            Console.WriteLine($"  Combat odds of turn {combat.Turn}: unknown");
        if (now.Combat != combat)
        {
            (combat, odds) = (now.Combat!, null);
            Console.WriteLine($"Turn {combat.Turn}: Combat against {cards.Name(combat.Opponent ?? "?")}");
        }
        foreach (var board in now.LastSeenBoards.Values.Where(boards.Add))
        {
            var minions = board.Minions.Select(m => $"{cards.Name(m.CardId)} {m.Attack}/{m.Health}{(m.Golden ? " golden" : "")}");
            Console.WriteLine($"  Last-seen board of {cards.Name(board.Hero)} (turn {board.Turn}): {(board.Minions.Count == 0 ? "empty" : string.Join(", ", minions))}");
        }
        // Printed again when a better-known snapshot of the Combat changes them.
        if (now.CombatOdds is { } latest && Describe(latest) is var text && text != odds) Console.WriteLine($"  Combat odds: {odds = text}");
        if (now.Placement != placement) Console.WriteLine($"Game over: Placement {placement = now.Placement}" + (now.Apm is { } apm ? $", {apm} APM" : ""));
    }

    static string Describe(CombatOdds odds) => odds switch
    {
        CombatOdds.Odds o => $"win {o.Win:0}%, tie {o.Tie:0}%, loss {o.Loss:0}%, knocks out {o.KnocksOut:0}%, knocked out {o.KnockedOut:0}%",
        CombatOdds.Unsupported u => $"unsupported ({string.Join(", ", u.Cards)})",
        CombatOdds.TooFewSimulations t => $"too few simulations ({t.Completed})",
        _ => throw new ArgumentOutOfRangeException(nameof(odds)),
    };
}
