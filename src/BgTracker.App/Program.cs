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
        // Once Run is over nothing of the tracker is left, not even the name Setup looks for.
        var updater = new Updater();
        if (Run(updater)) updater.Install();
    }

    /// <returns>True when the tracker closed for an update.</returns>
    static bool Run(Updater updater)
    {
        // Two trackers would draw their overlays over each other. The installer looks for this name too, before it replaces the files.
        using var running = new Mutex(false, "BattlegroundsTracker", out var first);
        if (!first) { MessageBox.Show("The tracker is already running: its star is next to the clock.", "Battlegrounds Tracker"); return false; }

        string logsDir;
        try { logsDir = PowerLog.LogsDir(); }
        catch (InvalidOperationException e) { MessageBox.Show(e.Message, "Battlegrounds Tracker"); return false; }

        var app = new Application();
        var overlay = new OverlayWindow();
        // The overlay has no window to close, so the tray icon is the way out.
        using var tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "Battlegrounds Tracker", Visible = true, ContextMenuStrip = new(),
        };
        var settings = Settings.Load(Settings.DefaultPath);
        foreach (var (name, _) in overlay.Panels)
        {
            var item = new System.Windows.Forms.ToolStripMenuItem(name) { CheckOnClick = true, Checked = !settings.Hidden.Contains(name) };
            overlay.Show(name, item.Checked);
            item.CheckedChanged += (_, _) =>
            {
                overlay.Show(name, item.Checked);
                (settings = settings.With(name, item.Checked)).Save(Settings.DefaultPath);
            };
            tray.ContextMenuStrip.Items.Add(item);
        }
        tray.ContextMenuStrip.Items.Add("-");
        var start = new System.Windows.Forms.ToolStripMenuItem("Start with Windows") { CheckOnClick = true, Checked = settings.StartWithWindows, Enabled = Updater.Installed };
        WindowsStart.Set(start.Checked);
        start.CheckedChanged += (_, _) =>
        {
            WindowsStart.Set(start.Checked);
            (settings = settings with { StartWithWindows = start.Checked }).Save(Settings.DefaultPath);
        };
        tray.ContextMenuStrip.Items.Add(start);
        // What a game update keeps the tracker from reading: only the menu says it, until a read works again, also after Hearthstone restarts.
        var unreadable = tray.ContextMenuStrip.Items.Add("");
        (unreadable.Enabled, unreadable.Available) = (false, false);
        var (ratingWorks, lobbyTribesWork) = (true, true);
        void SeeMemory(Tracker tracker)
        {
            var before = (ratingWorks, lobbyTribesWork);
            (ratingWorks, lobbyTribesWork) = (tracker.RatingWorks ?? ratingWorks, tracker.LobbyTribesWork ?? lobbyTribesWork);
            if ((ratingWorks, lobbyTribesWork) == before) return;
            var what = string.Join(" and ", new[] { ratingWorks ? null : "your Rating", lobbyTribesWork ? null : "the Lobby tribes" }.OfType<string>());
            app.Dispatcher.InvokeAsync(() => (unreadable.Text, unreadable.Available) = ($"Can't read {what} from the game", what.Length > 0));
        }
        tray.ContextMenuStrip.Items.Add($"Version {Updater.Running.ToString(3)}").Enabled = false;
        tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) => app.Shutdown());

        updater.Start();
        var updating = false;
        using var http = new HttpClient();
        Cards LoadCards() => Cards.Load(Cards.CacheDir, http);
        overlay.TierList.LoadGuides = cards => (Comps.Load(Comps.CacheDir, cards, http), HeroTips.Load(HeroTips.CacheDir, cards, http));
        // shortcut: reads run on the log follower, so at a Game's end the Rating after holds it up to 15 s while the game receives it,
        // move that read off the follower if the overlay visibly lags after Games.
        var memory = new MemoryReader();
        Tracker NewTracker(string logPath) => new(LoadCards, History.Dir, PowerLog.LaunchStart(logPath), memory, liveFrom: DateTime.Now,
            newOddsEngine: CinderEngine.FromCache);

        new Thread(() =>
        {
            var tracker = new Tracker(); // replaced by the log's own tracker before its first line
            var show = Wire(overlay, LoadCards, memory);
            var nextLook = 0L;
            // Shown at once: the next line may be a long way off, and what the overlay has up belongs to a launch that is over.
            void Replace(Tracker next) => show(tracker = next);
            PowerLog.Follow(logsDir, path => Replace(NewTracker(path)), line =>
            {
                tracker.Feed(line);
                show(tracker);
                SeeMemory(tracker);
            }, launchOver: () => Replace(new()), between: () =>
            {
                // Here the log has been read to its end, so the tracker knows whether a game is on.
                if (updater.Ready && !tracker.InAnyGame && !updating) { updating = true; app.Dispatcher.InvokeAsync(app.Shutdown); }
                tracker.SeeHoveredHero(overlay.LastSeenBoards.CursorOnPortrait);
                if (Environment.TickCount64 >= nextLook)
                {
                    nextLook = Environment.TickCount64 + 300;
                    tracker.SeeBoardOnScreen();
                }
                show(tracker);
            });
        }) { IsBackground = true, Name = "Power.log follower" }.Start();

        app.Run(overlay);
        return updating;
    }

    /// <summary>
    /// Shows the Session panel, and returns what brings the overlay up to date with the tracker, after a line or when it is replaced.
    /// </summary>
    internal static Action<Tracker> Wire(OverlayWindow overlay, Func<Cards> loadCards, IMemoryReader? memory)
    {
        // Between Games: the saved Games, read again whenever a Game ends. Hero names come from the log's card data,
        // or, before the log's first Game, from the latest.
        // shortcut: a Game that leaves the 12 hours while the panel is up stays in the Session until the panel shows again,
        // refresh it on a timer if the panel gets left up for hours between Games.
        SavedGames games = new([], []);
        IReadOnlyDictionary<Mode, (int? Start, int? Now)> ratings = new Dictionary<Mode, (int? Start, int? Now)>();
        var cards = Cards.None;
        void ShowSessionPanel(Cards logCards)
        {
            games = History.Load(History.Dir, DateTime.Now);
            ratings = History.Ratings(games.Session, memory);
            if (logCards != Cards.None) cards = logCards;
            else if (cards == Cards.None) cards = loadCards();
            var (shownGames, shownRatings, shownCards) = (games, ratings, cards);
            overlay.Dispatcher.InvokeAsync(() => overlay.Session.Show(shownGames, shownRatings, shownCards));
        }

        var inAnyGame = false;
        ShowSessionPanel(Cards.None);
        return tracker =>
        {
            overlay.TierList.Follow(tracker, tracker.Cards != Cards.None ? tracker.Cards : cards);
            overlay.LastSeenBoards.Follow(tracker);
            overlay.CombatOdds.Follow(tracker);
            overlay.HeroTips.Follow(tracker);
            overlay.Pinned.Follow(tracker);
            overlay.SuggestedComps.Follow(tracker);
            overlay.Counters.Follow(tracker);
            overlay.Turn.Follow(tracker, games, ratings);
            if (tracker.InAnyGame == inAnyGame) return;
            inAnyGame = tracker.InAnyGame;
            // Out of the way during any game, Battlegrounds or not, where it would take clicks meant for the game.
            if (!tracker.InAnyGame) ShowSessionPanel(tracker.Cards);
            else overlay.Dispatcher.InvokeAsync(() => overlay.Session.Visibility = Visibility.Collapsed);
        };
    }
}
