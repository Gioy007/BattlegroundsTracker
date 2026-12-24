using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

/// <summary>Says when the shop offers a card you pinned in the Tier list, and where it is, at the top centre.</summary>
sealed class PinnedPanel : StackPanel
{
    IReadOnlyList<string>? shown; // what Follow last sent, on the follower's thread
    (Game? Game, Cards Cards) followed = (null, Cards.None);
    readonly TierListPanel tierList;

    public PinnedPanel(TierListPanel tierList)
    {
        this.tierList = tierList;
        (Orientation, HorizontalAlignment, Margin) = (Orientation.Horizontal, HorizontalAlignment.Center, new Thickness(0, 6, 0, 0));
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
        Children.Clear();
        var offered = ShopPins.Offered(followed.Game, followed.Cards, tierList.Pinned);
        Visibility = offered.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (offered.Count == 0) return;
        foreach (var (id, _) in offered)
        {
            var picture = Art.Slice(id, 66, 44, Children.Count == 0 ? 0 : 12, 12);
            picture.Height = double.NaN; // as high as the text next to it, which may take two lines
            if (Children.Count > 0) picture.Margin = new Thickness(-9, 0, 0, 0);
            Children.Add(picture);
        }
        var text = Look.Text($"In the shop: {string.Join(", ", offered.Select(o => o.Text))}", 21, Look.OnBright, FontWeights.Bold);
        (text.TextWrapping, text.MaxWidth) = (TextWrapping.Wrap, 420);
        Children.Add(new Cut(12, 12)
        {
            Margin = new Thickness(-9, 0, 0, 0), MinHeight = 44, Padding = new Thickness(22, 4, 24, 5), Background = Look.Gold,
            Child = Look.SideBySide(9, Look.Symbol(Look.Pin, 17, Look.OnBright), text),
        });
    }
}
