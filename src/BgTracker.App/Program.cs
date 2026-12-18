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

        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker");
        var gamesDir = Path.Combine(dataDir, "games");
        using var http = new HttpClient();
        // The card data of the latest build asked for; only the follower thread asks.
        var (cards, cardsBuild) = (Cards.None, 0);
        Cards CardsOf(int build)
        {
            if (build != cardsBuild) (cards, cardsBuild) = (Cards.Load(build, Path.Combine(dataDir, "cards"), http), build);
            return cards;
        }

        // Between Games: the saved Games, read again whenever a Game ends.
        // shortcut: a Game that leaves the 12 hours while the panel is up stays in the Session until the next Game ends; refresh on a timer if that matters.
        void ShowSessionPanel()
        {
            var games = History.Load(gamesDir, DateTime.Now);
            // Hero names from the log's card data; before this session's first Game, from the newest saved Game's build.
            var names = cardsBuild == 0 && games.Session.Concat(games.Older).FirstOrDefault() is { } newest ? CardsOf(newest.Build) : cards;
            overlay.Dispatcher.InvokeAsync(() => overlay.Session.Show(games, names));
        }

        new Thread(() =>
        {
            var tracker = new Tracker();
            (Mode?, int?) shown = default;
            ShowSessionPanel();
            PowerLog.Follow(logsDir, path => tracker = new Tracker(CardsOf, gamesDir, PowerLog.SessionStart(path)), line =>
            {
                tracker.Feed(line);
                // Only a Game in progress: a finished one already has its Placement.
                var game = tracker.Game is { Placement: null } g ? g : null;
                var now = (game?.Mode, game?.Turn);
                if (now == shown) return;
                shown = now;
                var text = game is null ? "" : $"{now.Item1}, turn {now.Item2}";
                overlay.Dispatcher.InvokeAsync(() => overlay.ShowStatus(text));
                if (game is null) ShowSessionPanel();
                else overlay.Dispatcher.InvokeAsync(() => overlay.Session.Visibility = Visibility.Collapsed);
            });
        }) { IsBackground = true, Name = "Power.log follower" }.Start();

        app.Run(overlay);
    }
}
