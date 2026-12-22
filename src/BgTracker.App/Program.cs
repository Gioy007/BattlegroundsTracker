using System.IO;
using System.Net.Http;
using System.Windows;

namespace BgTracker;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args is ["--render", .. var renderArgs]) { Environment.ExitCode = Render.Run(renderArgs); return; }

        string logsDir;
        try { logsDir = PowerLog.LogsDir(); }
        catch (InvalidOperationException e) { MessageBox.Show(e.Message, "Battlegrounds Tracker"); return; }

        var app = new Application();
        var overlay = new OverlayWindow();
        // The overlay has no window to close, so the tray icon is the way out.
        using var tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application, Text = "Battlegrounds Tracker", Visible = true, ContextMenuStrip = new(),
        };
        tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) => app.Shutdown());

        using var http = new HttpClient();
        Cards LoadCards(int build) => Cards.Load(build, Cards.CacheDir, http);
        // shortcut: reads run on the log follower, so at a Game's end the Rating after holds it up to 15 s while the game receives it,
        // move that read off the follower if the overlay visibly lags after Games.
        var memory = new MemoryReader();
        Tracker NewTracker(string logPath) => new(LoadCards, History.Dir, PowerLog.LaunchStart(logPath), memory, liveFrom: DateTime.Now,
            newOddsEngine: CinderEngine.FromCache);

        new Thread(() =>
        {
            var tracker = new Tracker(); // replaced by the log's own tracker before its first line
            var show = Wire(overlay, LoadCards, memory);
            // Shown at once: the next line may be a long way off, and what the overlay has up belongs to a launch that is over.
            void Replace(Tracker next) => show(tracker = next);
            PowerLog.Follow(logsDir, path => Replace(NewTracker(path)), line =>
            {
                tracker.Feed(line);
                show(tracker);
            }, launchOver: () => Replace(new()));
        }) { IsBackground = true, Name = "Power.log follower" }.Start();

        app.Run(overlay);
    }

    /// <summary>
    /// Shows the Session panel, and returns what brings the overlay up to date with the tracker, after a line or when it is replaced:
    /// the Tier bar, the Combat odds, the Last-seen boards, the status line, and the Session panel between Games.
    /// </summary>
    internal static Action<Tracker> Wire(OverlayWindow overlay, Func<int, Cards> loadCards, IMemoryReader? memory)
    {
        // Between Games: the saved Games, read again whenever a Game ends. Hero names come from the log's card data,
        // or, before the log's first Game, from the newest saved Game's build.
        // shortcut: a Game that leaves the 12 hours while the panel is up stays in the Session until the panel shows again,
        // refresh it on a timer if the panel gets left up for hours between Games.
        void ShowSessionPanel(Cards cards)
        {
            var games = History.Load(History.Dir, DateTime.Now);
            var ratings = History.Ratings(games.Session, memory);
            if (cards == Cards.None && games.Session.Concat(games.Older).FirstOrDefault() is { } newest) cards = loadCards(newest.Build);
            overlay.Dispatcher.InvokeAsync(() => overlay.Session.Show(games, ratings, cards));
        }

        (Mode? Mode, int? Turn, int? Apm, bool InAnyGame) shown = default;
        ShowSessionPanel(Cards.None);
        return tracker =>
        {
            overlay.TierBar.Follow(tracker);
            overlay.LastSeenBoards.Follow(tracker);
            overlay.CombatOdds.Follow(tracker);
            var game = tracker.GameOnScreen;
            var now = (Mode: game?.Mode, Turn: game?.Turn, Apm: game?.Apm, tracker.InAnyGame);
            if (now == shown) return;
            shown = now;
            var text = game is null ? "" : $"{now.Mode}, turn {now.Turn}" + (now.Apm is { } apm ? $", {apm} APM" : "");
            overlay.Dispatcher.InvokeAsync(() => overlay.ShowStatus(text));
            // Out of the way during any game, Battlegrounds or not, where it would take clicks meant for the game.
            if (!now.InAnyGame) ShowSessionPanel(tracker.Cards);
            else overlay.Dispatcher.InvokeAsync(() => overlay.Session.Visibility = Visibility.Collapsed);
        };
    }
}
