using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>While you pick a hero, the Hero tip of each one you can pick, under its Reroll button, and who wrote them. It goes away as soon as you pick.</summary>
sealed class HeroTipsPanel : Canvas
{
    const double TextSize = 17, Smallest = 12;

    readonly TierListPanel guides;
    (IReadOnlyList<HeroToPick>?, bool?) shown; // what Follow last sent, on the follower's thread
    IReadOnlyList<HeroToPick> heroes = [];

    /// <param name="guides">Has the Hero tips.</param>
    public HeroTipsPanel(TierListPanel guides)
    {
        this.guides = guides;
        IsHitTestVisible = false;
        guides.GuidesLoaded += Update;
        SizeChanged += (_, _) => Update();
    }

    /// <summary>Called on the log follower's thread after each line: takes the heroes to pick, while yours are on screen and not your teammate's.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var now = (game?.HeroesToPick, game?.TeammateOnScreen);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() => { heroes = now is ({ } offered, false) ? offered : []; Update(); });
    }

    void Update()
    {
        Children.Clear();
        List<string> authors = [];
        foreach (var (index, hero) in heroes.Index())
        {
            if (hero.Locked || guides.HeroTips?.For(hero.Hero) is not { } tip) continue;
            var (left, top, width) = HeroPickLayout.Tip(index, heroes.Count, ActualWidth, ActualHeight);
            var text = Look.Tip(tip, TextSize);
            var box = new Border { Background = Look.Night, BorderBrush = Look.Gold, BorderThickness = new Thickness(0, 2, 0, 0), Padding = new Thickness(9, 5, 9, 7), Child = text };
            Put(box, left, top, width);
            // A long one gets smaller letters rather than run off the screen.
            for (; Overflows(box, top) && text.FontSize > Smallest; text.FontSize--) { }
            authors.Add(tip.Author);
        }
        if (Children.Count == 0) return;
        var credit = Look.Text($"Tips by {string.Join(", ", authors.Distinct())} on HSReplay", 13, Look.Muted);
        (credit.TextWrapping, credit.TextAlignment) = (TextWrapping.Wrap, TextAlignment.Center);
        var (middle, under, room) = HeroPickLayout.UnderConfirm(ActualWidth, ActualHeight);
        Put(credit, middle, under, room);
    }

    void Put(FrameworkElement element, double left, double top, double width)
    {
        element.Width = width;
        SetLeft(element, left);
        SetTop(element, top);
        Children.Add(element);
    }

    // Only once it is on the panel, which gives it its font.
    bool Overflows(Border box, double top)
    {
        box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return top + box.DesiredSize.Height > ActualHeight;
    }
}
