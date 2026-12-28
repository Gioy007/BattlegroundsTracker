using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32;

namespace BgTracker;

/// <summary>Reads Power.log, a saved one or the live one the game is writing, and feeds it line by line.</summary>
public static class PowerLog
{
    /// <summary>Hearthstone's Logs folder, under its install location from the registry.</summary>
    [SupportedOSPlatform("windows")]
    public static string LogsDir() => Path.Combine(
        Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone", "InstallLocation", null) as string
            ?? throw new InvalidOperationException("Hearthstone not found in the registry."),
        "Logs");

    /// <summary>When the game launch that wrote a log began: from its launch folder's name (Hearthstone_yyyy_MM_dd_HH_mm_ss), else the folder's creation time.</summary>
    public static DateTime LaunchStart(string logPath)
    {
        var dir = Path.GetDirectoryName(logPath)!;
        return DateTime.TryParseExact(Path.GetFileName(dir), "'Hearthstone_'yyyy_MM_dd_HH_mm_ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            ? start : Directory.GetCreationTime(dir);
    }

    /// <summary>Feeds every line of a saved Power.log.</summary>
    public static void Replay(string path, Action<string> feed)
    {
        var pending = new StringBuilder();
        using var reader = Open(path);
        Pump(reader, pending, feed);
        feed(pending.ToString());
    }

    /// <summary>
    /// Whether the game launch that wrote a log is over: a newer one has its folder. The game makes that folder as it starts,
    /// but the Power.log in it only at its first game.
    /// </summary>
    public static bool LaunchIsOver(string logPath)
    {
        var launch = Path.GetDirectoryName(Path.GetFullPath(logPath))!;
        return Launches(Path.GetDirectoryName(launch)!).FirstOrDefault() is { } newest && !newest.Equals(launch, StringComparison.OrdinalIgnoreCase);
    }

    // The launch folders, newest first.
    static IEnumerable<string> Launches(string logsDir) =>
        (Directory.Exists(logsDir) ? Directory.GetDirectories(logsDir, "Hearthstone_*") : []).OrderByDescending(Directory.GetCreationTimeUtc);

    /// <summary>
    /// Follows the Power.log of the newest game launch as the game writes it, and never returns.
    /// Calls <paramref name="restart"/> with the log's path whenever it starts reading one from the beginning,
    /// so the caller can drop what it built from the previous one.
    /// Calls <paramref name="launchOver"/> once it has read a log whose launch is over: whatever game it was in, the client has left it.
    /// Calls <paramref name="between"/> between lines, about ten times a second.
    /// </summary>
    public static void Follow(string logsDir, Action<string> restart, Action<string> feed, Action? launchOver = null, Action? between = null)
    {
        string? path = null;
        StreamReader? reader = null;
        var pending = new StringBuilder();
        var nextScan = DateTime.MinValue;
        bool over = false, reading = false; // reading: from a log's restart until its launch is over
        while (true)
        {
            if (DateTime.UtcNow >= nextScan)
            {
                nextScan = DateTime.UtcNow.AddSeconds(1);
                var newest = Launches(logsDir).Select(dir => Path.Combine(dir, "Power.log")).FirstOrDefault(File.Exists);
                if (newest != path) { path = newest; reader?.Dispose(); reader = null; }
                // Without a log, Hearthstone Deck Tracker has renamed it, which it does when Hearthstone closes.
                over = path == null || LaunchIsOver(path);
            }
            if (path != null && (reader == null || reader.BaseStream.Length < reader.BaseStream.Position))
            {
                // shortcut: re-reads the whole log to rebuild state, seek back to the last CREATE_GAME like HDT does once catching up takes seconds.
                reader?.Dispose();
                reader = Open(path);
                pending.Clear();
                reading = true;
                restart(path);
            }
            if (reader != null) Pump(reader, pending, feed);
            if (over && reading) { reading = false; launchOver?.Invoke(); }
            between?.Invoke();
            Thread.Sleep(100);
        }
    }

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
}
