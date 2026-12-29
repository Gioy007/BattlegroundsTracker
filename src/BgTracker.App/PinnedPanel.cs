using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BgTracker;

/// <summary>A gold frame around the Tier flag of each Pinned card that the shop offers; a dashed one for a Comp's Support cards and those that only interact with a Keyword.</summary>
sealed class PinnedPanel : Canvas
{
    // The edge of the game's Tier flag, 331 long: the dashes go round it twelve times.
    static readonly Geometry Edge = Geometry.Parse("M5.5 5.5H91.5V19.5L87.5 25.5V69.5L91.5 75.5 48.5 101.5 5.5 75.5 9.5 69.5V25.5L5.5 19.5Z");
    const double Thickness = 6.5, Dash = 331.3 / 12 / Thickness;

    (Game?, IReadOnlyList<string>?, bool?, bool?) shown; // what Follow last sent, on the follower's thread
    (Game? Game, Cards Cards) followed = (null, Cards.None);
    readonly Pins pins;

    public PinnedPanel(Pins pins)
    {
        this.pins = pins;
        IsHitTestVisible = false;
        pins.Changed += Update;
        SizeChanged += (_, _) => Update();
    }

    /// <summary>Called on the log follower's thread after each line: takes the shop of the Game on screen when it changes, comes on screen or leaves it.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var now = (game, game?.Shop, game?.Choosing, game?.TeammateOnScreen);
        if (now == shown) return;
        shown = now;
        var cards = tracker.Cards;
        Dispatcher.InvokeAsync(() => { followed = (game, cards); Update(); });
    }

    void Update()
    {
        Children.Clear();
        foreach (var (place, whole) in pins.Marked(followed.Game, followed.Cards))
        {
            var (left, top, width, height) = ShopLayout.Frame(place, followed.Game!.Shop.Count, ActualWidth, ActualHeight);
            var line = new Path { Data = Edge, Stroke = Look.Gold, StrokeThickness = Thickness, StrokeLineJoin = PenLineJoin.Round };
            if (!whole) (line.StrokeDashArray, line.StrokeDashOffset, line.StrokeDashCap) = ([Dash * 2 / 3, Dash / 3], Dash / 3, PenLineCap.Flat);
            var frame = new Viewbox
            {
                Width = width, Height = height,
                Child = new Grid { Width = 97, Height = 108, Children = { new Path { Data = Edge, Stroke = Look.Deep, StrokeThickness = 11, StrokeLineJoin = PenLineJoin.Round }, line } },
            };
            SetLeft(frame, left);
            SetTop(frame, top);
            Children.Add(frame);
        }
    }
}
