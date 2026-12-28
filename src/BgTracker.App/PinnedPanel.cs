using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>A gold frame around each Pinned card that the shop offers, drawn over the game's own cards.</summary>
// shortcut: in Duos the frames stay up while you look at your teammate's shop, hide them once the tracker can tell whose board is on screen.
sealed class PinnedPanel : Canvas
{
    (Game?, IReadOnlyList<string>?, bool?) shown; // what Follow last sent, on the follower's thread
    (Game? Game, Cards Cards) followed = (null, Cards.None);
    readonly Pins pins;

    public PinnedPanel(Pins pins)
    {
        this.pins = pins;
        IsHitTestVisible = false;
        pins.Changed += Update;
        SizeChanged += (_, _) => Update();
    }

    /// <summary>Called on the log follower's thread after each line: takes the shop of the Game on screen when it changes, or a choice covers it.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var now = (game, game?.Shop, game?.Choosing);
        if (now == shown) return;
        shown = now;
        var cards = tracker.Cards;
        Dispatcher.InvokeAsync(() => { followed = (game, cards); Update(); });
    }

    void Update()
    {
        Children.Clear();
        foreach (var place in pins.Framed(followed.Game, followed.Cards))
        {
            var (left, top, width, height) = ShopLayout.Card(place, followed.Game!.Shop.Count, ActualWidth, ActualHeight);
            // Gold on a dark edge, to stand out from the light wood of the tavern.
            var frame = new Border
            {
                Width = width, Height = height, BorderBrush = Look.Deep, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(20),
                Child = new Border { BorderBrush = Look.Gold, BorderThickness = new Thickness(5), CornerRadius = new CornerRadius(18) },
            };
            SetLeft(frame, left);
            SetTop(frame, top);
            Children.Add(frame);
        }
    }
}
