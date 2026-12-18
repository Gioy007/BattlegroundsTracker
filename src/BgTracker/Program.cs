using BgTracker;

var tracker = new Tracker();
var report = new Report();
Action<string> feed = line => { tracker.Feed(line); report.Print(tracker.Game); };

if (args.Length > 0)
{
    // Replay a saved Power.log and exit.
    PowerLog.Replay(args[0], feed);
    return;
}

var logsDir = PowerLog.LogsDir();
Console.WriteLine($"Watching {logsDir} (Ctrl+C to quit)");
PowerLog.Follow(logsDir, path => { tracker = new Tracker(); Console.WriteLine($"# {path}"); }, feed);

/// <summary>Prints, in English, what changed in the tracker's Game since the previous line.</summary>
sealed class Report
{
    Game? game;
    string? hero;
    int tier, triples;
    Combat? combat;
    int? placement;
    readonly HashSet<LastSeenBoard> boards = [];

    public void Print(Game? now)
    {
        if (now is null) return;
        if (now != game)
        {
            (game, hero, tier, triples, combat, placement) = (now, null, 0, 0, null, null);
            boards.Clear();
            Console.WriteLine($"Game started: {now.Mode}");
        }
        if (now.Hero != hero)
        {
            hero = now.Hero;
            Console.WriteLine($"Heroes offered: {string.Join(", ", now.HeroesOffered)}");
            Console.WriteLine($"Hero picked: {hero}");
        }
        if (now.Tier != tier) Console.WriteLine($"Tier {tier = now.Tier}");
        if (now.Triples != triples) Console.WriteLine($"Triples: {triples = now.Triples}");
        if (now.Combat != combat)
        {
            combat = now.Combat!;
            Console.WriteLine($"Turn {combat.Turn}: Combat against {combat.Opponent ?? "?"}");
        }
        foreach (var board in now.LastSeenBoards.Values.Where(boards.Add))
        {
            var minions = board.Minions.Select(m => $"{m.CardId} {m.Attack}/{m.Health}{(m.Golden ? " golden" : "")}");
            Console.WriteLine($"  Last-seen board of {board.Hero} (turn {board.Turn}): {(board.Minions.Count == 0 ? "empty" : string.Join(", ", minions))}");
        }
        if (now.Placement != placement) Console.WriteLine($"Game over: Placement {placement = now.Placement}");
    }
}
