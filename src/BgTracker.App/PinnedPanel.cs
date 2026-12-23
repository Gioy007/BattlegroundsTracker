using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>Says when the shop offers a card you pinned in the Tier list, and where it is, at the top centre.</summary>
sealed class PinnedPanel : Border
{
    readonly TextBlock text = new() { FontSize = 17, FontWeight = FontWeights.Bold, Foreground = Look.OnBright, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
    IReadOnlyList<string>? shown; // what Follow last sent, on the follower's thread
    (Game? Game, Cards Cards) followed = (null, Cards.None);
    readonly TierListPanel tierList;

    public PinnedPanel(TierListPanel tierList)
    {
        this.tierList = tierList;
        (Child, Background, CornerRadius, Padding, MaxWidth) = (text, Look.Gold, new CornerRadius(6), new Thickness(14, 6, 14, 7), 480);
        HorizontalAlignment = HorizontalAlignment.Center;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
        tierList.PinsChanged += Update;
    }

    /// <summary>Called on the log follower's thread after each line: takes the shop of the Game on screen when it changes.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        if (game?.Shop == shown) return;
        shown = game?.Shop;
        var cards = tracker.Cards;
        Dispatcher.InvokeAsync(() => { followed = (game, cards); Update(); });
    }

    void Update()
    {
        var offered = ShopPins.Offered(followed.Game, followed.Cards, tierList.Pinned);
        text.Text = $"In the shop: {offered}";
        Visibility = offered == "" ? Visibility.Collapsed : Visibility.Visible;
    }
}
