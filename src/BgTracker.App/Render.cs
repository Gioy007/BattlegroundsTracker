using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// Renders the overlay's content to a PNG offscreen, to see it without a window over the game. It replays a saved Power.log
/// with card data from the cache only, and never reads the game's memory or saves Games.
/// </summary>
static class Render
{
    const string Usage = """
        Usage: BgTracker.App --render <Power.log> <out.png> [--line N] [--tier T] [--tribes T] [--comps C] [--keywords K] [--hero 1] [--card C] [--pin P] [--board S] [--game G]
          --line N   the state after the log's line N, 1 being the first; without it, the end of the log,
                     which is between Games if Hearthstone has been started again since
          --tier T   Tier T's list open, 1 to 7
          --tribes T, --comps C, --keywords K
                     that tab open, and its entry T, C or K from the top; without one there, the entries
          --hero 1   your hero's tab open
          --card C   the whole card of the list's row C, from the top
          --pin P    the shop's card P pinned, from the left; with --comps the open Comp too
          --board S  the Last-seen board of the leaderboard's portrait S, 1 to 8 from the top
          --game G   the Final board of the Session's Game G, 1 being the latest
        Between Games the Session panel shows, from the saved Games. Pictures missing from the cache are downloaded.
        """;

    public static int Run(string[] args)
    {
        var options = new Dictionary<string, int>();
        var valid = args.Length >= 2 && args.Length % 2 == 0;
        for (var i = 2; valid && i < args.Length; i += 2)
            valid = args[i] is "--line" or "--tier" or "--tribes" or "--comps" or "--keywords" or "--hero" or "--card" or "--pin" or "--board" or "--game" && int.TryParse(args[i + 1], out var n) && n > 0 && options.TryAdd(args[i], n);
        if (!valid || options.GetValueOrDefault("--tier") > 7 || options.GetValueOrDefault("--board") > 8)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }
        // An unhandled exception would bring up Windows' crash dialog.
        try
        {
            using var http = new HttpClient(new NoDownloads());
            Cards LoadCards() => Cards.Load(Cards.CacheDir, http);
            // No games folder and no memory reader: nothing is saved and the game's memory is never read.
            var tracker = new Tracker(LoadCards, launchStart: PowerLog.LaunchStart(args[0]), newOddsEngine: CinderEngine.FromCache);
            var (lines, last) = (0, options.GetValueOrDefault("--line", int.MaxValue));
            PowerLog.Replay(args[0], line => { if (++lines <= last) tracker.Feed(line); });
            tracker.CombatOddsEstimate.Wait();
            if (last == int.MaxValue && PowerLog.LaunchIsOver(args[0])) tracker = new();
            if (tracker.GameOnScreen is null && options.ContainsKey("--board"))
            {
                Console.Error.WriteLine("No Game on screen there: --board needs one.");
                return 1;
            }

            var overlay = new OverlayWindow(findGame: false);
            overlay.TierList.LoadGuides = cards => (Comps.Load(Comps.CacheDir, cards, http), HeroTips.Load(HeroTips.CacheDir, cards, http));
            Program.Wire(overlay, LoadCards, memory: null)(tracker);
            // The panels take the tracker's state through the dispatcher: run what that queued, and what the guides bring once they are loaded.
            overlay.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
            overlay.TierList.LoadingGuides.Wait();
            overlay.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
            // The overlay's content, on the 1080p baseline it is laid out for, over a grey that stands in for the game.
            var root = (Grid)overlay.Content;
            root.Background = Brushes.DimGray;
            root.Measure(new Size(1920, 1080));
            root.Arrange(new Rect(0, 0, 1920, 1080));
            if (options.TryGetValue("--pin", out var place) && tracker.GameOnScreen?.Shop.ElementAtOrDefault(place - 1) is { } pinned) overlay.TierList.Pins.Toggle(pinned);
            int? tier = options.TryGetValue("--tier", out var picked) ? picked : null;
            if (tier is not null) overlay.TierList.Open(tier);
            if (options.TryGetValue("--tribes", out var tribe)) overlay.TierList.Open(tier, Tab.Tribes, tribe - 1);
            if (options.TryGetValue("--keywords", out var keyword)) overlay.TierList.Open(tier, Tab.Keywords, keyword - 1);
            if (options.ContainsKey("--hero")) overlay.TierList.Open(null, Tab.Hero);
            if (options.TryGetValue("--comps", out var comp))
            {
                overlay.TierList.Open(null, Tab.Comps); // between Games they load only now
                overlay.TierList.LoadingGuides.Wait();
                overlay.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                overlay.TierList.Open(null, Tab.Comps, comp - 1);
                if (options.ContainsKey("--pin") && overlay.TierList.OpenedComp is { } opened) overlay.TierList.Pins.Toggle(opened);
            }
            root.UpdateLayout();
            if (options.TryGetValue("--card", out var card)) overlay.TierList.Preview(card - 1);
            if (options.TryGetValue("--board", out var portrait)) overlay.LastSeenBoards.Show(portrait - 1, root);
            if (options.TryGetValue("--game", out var saved)) overlay.Session.ShowFinalBoard(saved - 1);
            Art.Wait();
            overlay.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
            root.UpdateLayout();

            var bitmap = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            using var png = File.Create(args[1]);
            new PngBitmapEncoder { Frames = { BitmapFrame.Create(bitmap) } }.Save(png);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
    }

    // Every download fails, so Cards.Load takes the cached card data.
    sealed class NoDownloads : HttpMessageHandler
    {
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Card data comes from the cache only.");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Card data comes from the cache only.");
    }
}
