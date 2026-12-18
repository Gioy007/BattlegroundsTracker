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
        using var http = new HttpClient();
        Tracker NewTracker() => new(build => Cards.Load(build, cardsDir, http));

        new Thread(() =>
        {
            var tracker = NewTracker();
            (Mode?, int?) shown = default;
            PowerLog.Follow(logsDir, _ => tracker = NewTracker(), line =>
            {
                tracker.Feed(line);
                overlay.TierBar.Follow(tracker);
                overlay.LastSeenBoards.Follow(tracker);
                // Only a Game in progress: a finished one already has its Placement.
                var game = tracker.Game is { Placement: null } g ? g : null;
                var now = (game?.Mode, game?.Turn);
                if (now == shown) return;
                shown = now;
                var text = game is null ? "" : $"{now.Item1}, turn {now.Item2}";
                overlay.Dispatcher.InvokeAsync(() => overlay.ShowStatus(text));
            });
        }) { IsBackground = true, Name = "Power.log follower" }.Start();

        app.Run(overlay);
    }
}
