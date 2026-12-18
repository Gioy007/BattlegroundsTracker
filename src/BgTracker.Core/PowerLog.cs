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
    /// Follows the Power.log of the newest game launch as the game writes it, and never returns.
    /// Calls <paramref name="restart"/> with the log's path whenever it starts reading one from the beginning,
    /// so the caller can drop what it built from the previous one.
    /// </summary>
    public static void Follow(string logsDir, Action<string> restart, Action<string> feed)
    {
        string? path = null;
        StreamReader? reader = null;
        var pending = new StringBuilder();
        var nextScan = DateTime.MinValue;
        while (true)
        {
            if (DateTime.UtcNow >= nextScan)
            {
                nextScan = DateTime.UtcNow.AddSeconds(5);
                // Every game launch creates a new launch folder: follow the newest one that has a Power.log.
                var newest = (Directory.Exists(logsDir) ? Directory.GetDirectories(logsDir) : [])
                    .OrderByDescending(Directory.GetCreationTimeUtc)
                    .Select(dir => Path.Combine(dir, "Power.log"))
                    .FirstOrDefault(File.Exists);
                if (newest != path) { path = newest; reader?.Dispose(); reader = null; }
            }
            if (path != null && (reader == null || reader.BaseStream.Length < reader.BaseStream.Position))
            {
                // shortcut: re-reads the whole log to rebuild state, seek back to the last CREATE_GAME like HDT does once catching up takes seconds.
                reader?.Dispose();
                reader = Open(path);
                pending.Clear();
                restart(path);
            }
            if (reader != null) Pump(reader, pending, feed);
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
