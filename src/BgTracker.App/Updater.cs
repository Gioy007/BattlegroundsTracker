using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;

namespace BgTracker;

/// <summary>
/// Keeps the installed tracker up to date by itself (ADR 0005): looks for a newer release at start and every hour, and downloads its installer.
/// The tracker closes to have it run once no game is on, and Setup starts it again.
/// </summary>
sealed class Updater
{
    public static readonly Version Running = typeof(Updater).Assembly.GetName().Version!;

    /// <summary>Whether this is the installed tracker: Setup leaves its uninstaller next to it. One run from the source folder has none.</summary>
    public static readonly bool Installed = File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    // Its own, and never disposed: closing the tracker during a download must not look like a download that failed.
    readonly HttpClient http = new();
    volatile Tuple<Update, string>? ready;

    /// <summary>Whether an installer waits to be run.</summary>
    public bool Ready => ready is not null;

    public void Start()
    {
        if (!Installed) return;
        new Thread(() =>
        {
            Update.CleanUp(Update.Dir, Running);
            for (; ready is null; Thread.Sleep(TimeSpan.FromHours(1)))
                if (Update.Find(Running, http) is { } update && update.Download(Update.Dir, http) is { } installer) ready = new(update, installer);
        }) { IsBackground = true, Name = "Updater" }.Start();
    }

    /// <summary>Runs the installer that waits, as the last thing the tracker does; when it can't run, starts this version again.</summary>
    public void Install()
    {
        var (update, installer) = ready!;
        update.MarkTried(Update.Dir);
        try
        {
            if (!update.IsIntact(installer)) throw new InvalidDataException("The installer has changed since it was downloaded.");
            Process.Start(installer, ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", $"/UPDATE={Environment.ProcessPath}"]);
        }
        catch (Exception e) when (e is Win32Exception or InvalidDataException) { Process.Start(Environment.ProcessPath!); } // an antivirus may hold it back
    }
}
