using System.IO;
using System.Net.Http;
using System.Windows;

namespace BgTracker;

static class Program
{
    [STAThread]
    static void Main()
    {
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

        var cardsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "cards");
        var gamesDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "games");
        using var http = new HttpClient();
        // shortcut: reads run on the log follower, so at a Game's end the Rating after holds it up to 15 s while the game receives it,
        // move that read off the follower if the overlay visibly lags after Games.
        var memory = new MemoryReader();
        Tracker NewTracker(string logPath) =>
            new(build => Cards.Load(build, cardsDir, http), gamesDir, PowerLog.LaunchStart(logPath), memory, liveFrom: DateTime.Now);

        // Between Games: the saved Games, read again whenever a Game ends. Hero names come from the log's card data,
        // or, before the log's first Game, from the newest saved Game's build.
        // shortcut: a Game that leaves the 12 hours while the panel is up stays in the Session until the panel shows again,
        // refresh it on a timer if the panel gets left up for hours between Games.
        void ShowSessionPanel(Cards cards)
        {
            var games = History.Load(gamesDir, DateTime.Now);
            var ratings = History.Ratings(games.Session, memory);
            if (cards == Cards.None && games.Session.Concat(games.Older).FirstOrDefault() is { } newest) cards = Cards.Load(newest.Build, cardsDir, http);
            overlay.Dispatcher.InvokeAsync(() => overlay.Session.Show(games, ratings, cards));
        }

        new Thread(() =>
        {
            var tracker = new Tracker(); // replaced by the log's own tracker before its first line
            (Mode? Mode, int? Turn, int? Apm, bool InAnyGame) shown = default;
            ShowSessionPanel(Cards.None);
            PowerLog.Follow(logsDir, path => tracker = NewTracker(path), line =>
            {
                tracker.Feed(line);
                overlay.TierBar.Follow(tracker);
                overlay.LastSeenBoards.Follow(tracker);
                // Only a Game in progress: a finished one already has its Placement.
                var game = tracker.Game is { Placement: null } g ? g : null;
                var now = (Mode: game?.Mode, Turn: game?.Turn, Apm: game?.Apm, tracker.InAnyGame);
                if (now == shown) return;
                shown = now;
                var text = game is null ? "" : $"{now.Mode}, turn {now.Turn}" + (now.Apm is { } apm ? $", {apm} APM" : "");
                overlay.Dispatcher.InvokeAsync(() => overlay.ShowStatus(text));
                // Out of the way during any game, Battlegrounds or not, where it would take clicks meant for the game.
                if (!now.InAnyGame) ShowSessionPanel(tracker.Cards);
                else overlay.Dispatcher.InvokeAsync(() => overlay.Session.Visibility = Visibility.Collapsed);
            });
        }) { IsBackground = true, Name = "Power.log follower" }.Start();

        app.Run(overlay);
    }
}
