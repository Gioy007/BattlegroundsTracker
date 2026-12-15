using System.Text;
using BgTracker;
using Microsoft.Win32;

if (args.Length > 0)
{
    // Replay a saved Power.log and exit.
    var parser = new PowerParser(Console.WriteLine);
    var pending = new StringBuilder();
    using var reader = Open(args[0]);
    Pump(reader, pending, parser);
    parser.Feed(pending.ToString());
    return;
}

var installDir = Registry.GetValue(
    @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone", "InstallLocation", null) as string
    ?? throw new InvalidOperationException("Hearthstone non trovato nel registro.");
Tail(Path.Combine(installDir, "Logs"));

static StreamReader Open(string path) =>
    new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);

// Feeds every complete line; a trailing partial line waits in `pending` until the game finishes writing it.
static void Pump(StreamReader reader, StringBuilder pending, PowerParser parser)
{
    var buffer = new char[1 << 16];
    for (int n; (n = reader.Read(buffer)) > 0;)
    {
        var span = buffer.AsSpan(0, n);
        for (int nl; (nl = span.IndexOf('\n')) >= 0; span = span[(nl + 1)..])
        {
            pending.Append(span[..nl]);
            parser.Feed(pending.ToString().TrimEnd('\r'));
            pending.Clear();
        }
        pending.Append(span);
    }
}

static void Tail(string logsDir)
{
    Console.WriteLine($"In ascolto su {logsDir} (Ctrl+C per uscire)");
    string? path = null;
    StreamReader? reader = null;
    var parser = new PowerParser(Console.WriteLine);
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
            parser = new PowerParser(Console.WriteLine);
            pending.Clear();
            Console.WriteLine($"# {path}");
        }
        if (reader != null) Pump(reader, pending, parser);
        Thread.Sleep(100);
    }
}
