using BgTracker;

var cardsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "cards");
using var http = new HttpClient();
Tracker NewTracker(string logPath) => new(build =>
{
    var cards = Cards.Load(build, cardsDir, http);
    Console.WriteLine(cards == Cards.None ? $"# No card data for build {build}: showing card IDs"
        : cards.Build == build ? $"# Card data for build {build}" : $"# No card data for build {build} yet: using build {cards.Build}'s");
    return cards;
}, launchStart: PowerLog.LaunchStart(logPath));

var tracker = new Tracker(); // replaced by the log's own tracker before its first line
var report = new Report();
Action<string> feed = line => { tracker.Feed(line); report.Print(tracker); };

if (args.Length > 0)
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
    readonly HashSet<LastSeenBoard> boards = [];

    public void Print(Tracker tracker)
    {
        if (tracker.Game is not { } now) return;
        var cards = tracker.Cards;
        if (now != game)
        {
            (game, hero, tier, triples, combat, placement, lobbyTribes) = (now, null, 0, 0, null, null, null);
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
        if (now.Combat != combat)
        {
            combat = now.Combat!;
            Console.WriteLine($"Turn {combat.Turn}: Combat against {cards.Name(combat.Opponent ?? "?")}");
        }
        foreach (var board in now.LastSeenBoards.Values.Where(boards.Add))
        {
            var minions = board.Minions.Select(m => $"{cards.Name(m.CardId)} {m.Attack}/{m.Health}{(m.Golden ? " golden" : "")}");
            Console.WriteLine($"  Last-seen board of {cards.Name(board.Hero)} (turn {board.Turn}): {(board.Minions.Count == 0 ? "empty" : string.Join(", ", minions))}");
        }
        if (now.Placement != placement) Console.WriteLine($"Game over: Placement {placement = now.Placement}" + (now.Apm is { } apm ? $", {apm} APM" : ""));
    }
}
