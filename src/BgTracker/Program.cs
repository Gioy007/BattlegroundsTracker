using System.Text;
using BgTracker;
using Microsoft.Win32;

if (args.Length > 0)
{
    // Replay a saved Power.log and exit.
    var tracker = new Tracker();
    var report = new Report();
    Action<string> feed = line => { tracker.Feed(line); report.Print(tracker.Game); };
    var pending = new StringBuilder();
    using var reader = Open(args[0]);
    Pump(reader, pending, feed);
    feed(pending.ToString());
    return;
}

var installDir = Registry.GetValue(
    @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone", "InstallLocation", null) as string
    ?? throw new InvalidOperationException("Hearthstone not found in the registry.");
Tail(Path.Combine(installDir, "Logs"));

static StreamReader Open(string path) =>
    new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);

// Feeds every complete line; a trailing partial line waits in `pending` until the game finishes writing it.
static void Pump(StreamReader reader, StringBuilder pending, Action<string> feed)
{
    var buffer = new char[1 << 16];
    for (int n; (n = reader.Read(buffer)) > 0;)
    {
        var span = buffer.AsSpan(0, n);
        for (int nl; (nl = span.IndexOf('\n')) >= 0; span = span[(nl + 1)..])
        {
            pending.Append(span[..nl]);
            feed(pending.ToString().TrimEnd('\r'));
            pending.Clear();
        }
        pending.Append(span);
    }
}

static void Tail(string logsDir)
{
    Console.WriteLine($"Watching {logsDir} (Ctrl+C to quit)");
    string? path = null;
    StreamReader? reader = null;
    var tracker = new Tracker();
    var report = new Report();
    var pending = new StringBuilder();
    var nextScan = DateTime.MinValue;
    while (true)
    {
        if (DateTime.UtcNow >= nextScan)
        {
            nextScan = DateTime.UtcNow.AddSeconds(5);
            // Every game launch creates a new session folder: follow the newest one that has a Power.log.
            var newest = Directory.GetDirectories(logsDir)
                .OrderByDescending(Directory.GetCreationTimeUtc)
                .Select(dir => Path.Combine(dir, "Power.log"))
                .FirstOrDefault(File.Exists);
            if (newest != path) { path = newest; reader?.Dispose(); reader = null; }
        }
        if (path != null && (reader == null || reader.BaseStream.Length < reader.BaseStream.Position))
        {
            // shortcut: re-reads the whole session to rebuild state; if startup gets slow, seek back to the last CREATE_GAME like HDT does.
            reader?.Dispose();
            reader = Open(path);
            tracker = new Tracker();
            pending.Clear();
            Console.WriteLine($"# {path}");
        }
        if (reader != null) Pump(reader, pending, line => { tracker.Feed(line); report.Print(tracker.Game); });
        Thread.Sleep(100);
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
