using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BgTracker;

/// <summary>A gold flag with a pin on each Pinned card that the shop offers, over the game's own Tier flag; a dark one with a gold edge for a Comp's Support cards.</summary>
sealed class PinnedPanel : Canvas
{
    // The shape of the game's Tier flag, the cloth in it, and a pin in the place of the stars: Windows' own loses its needle at this size.
    static readonly Geometry Outline = Geometry.Parse("M1 1.5H48V5L45.5 8.5V34L47 37 24.5 50.5 2 37 3.5 34V8.5L1 5Z"),
        Cloth = Geometry.Parse("M6.5 5H42.5V34.5L24.5 45.5 6.5 34.5Z"),
        Pin = Geometry.Parse("M18.5 7.5H30.5V10.5L28.8 11.5 29.5 19 33 22.5V26H26.2V33.5L24.5 38 22.8 33.5V26H16V22.5L19.5 19 20.2 11.5 18.5 10.5Z");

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
        foreach (var (place, full) in pins.Flagged(followed.Game, followed.Cards))
        {
            var (left, top, width, height) = ShopLayout.Flag(place, followed.Game!.Shop.Count, ActualWidth, ActualHeight);
            var flag = new Viewbox
            {
                Width = width, Height = height,
                Child = new Grid
                {
                    Width = 49, Height = 51.5,
                    Children =
                    {
                        new Path { Data = Outline, Fill = Look.Gold, Stroke = Look.Deep, StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round },
                        full ? new Path { Data = Cloth, Stroke = Look.Of(0xFFB37A1E) } : new Path { Data = Cloth, Fill = Look.Deep },
                        new Path { Data = Pin, Fill = full ? Look.Deep : Look.Gold },
                    },
                },
            };
            SetLeft(flag, left);
            SetTop(flag, top);
            Children.Add(flag);
        }
    }
}
