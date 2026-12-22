using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// The Tier bar at the top of the overlay, shown while a Game is on screen: clicking a button from 1 to 7 opens the list of cards
/// that Tier's shop can offer, clicking it again closes it. Keeping the cursor on a minion shows its Golden version.
/// </summary>
sealed class TierBar : StackPanel
{
    static readonly Brush Dark = new SolidColorBrush(Color.FromArgb(0xE0, 0x14, 0x12, 0x1C));
    static readonly Brush Gold = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x40));

    readonly Border[] buttons = new Border[7];
    readonly Border list = new() { Background = Dark, Padding = new Thickness(8), Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
    readonly DispatcherTimer goldenDelay = new() { Interval = TimeSpan.FromSeconds(0.4) };
    IReadOnlyList<TierGroup>[]? lists;
    bool lobbyTribesUnknown;
    int open; // the Tier whose list is open; 0 for none
    TextBlock? hovered;
    (Game?, IReadOnlyList<string>?, Cards?) shown; // what Follow last sent, on the follower's thread

    public TierBar()
    {
        Visibility = Visibility.Collapsed;
        Canvas.SetTop(this, 4);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var tier in Enumerable.Range(1, 7))
        {
            var button = buttons[tier - 1] = new Border
            {
                Width = 36, Height = 36, Margin = new Thickness(2), Background = Dark, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4),
                Child = new TextBlock { Text = $"{tier}", Foreground = Gold, FontSize = 20, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            button.MouseLeftButtonDown += (_, _) => Open(open == tier ? 0 : tier);
            bar.Children.Add(button);
        }
        Children.Add(bar);
        Children.Add(list);
        goldenDelay.Tick += (_, _) =>
        {
            goldenDelay.Stop();
            if (hovered is { Tag: Card { Golden: { } golden } } row) (row.Text, row.Foreground) = (Line(golden), Gold);
        };
        // Centred on the game: the overlay's canvas is BaselineHeight high and as wide as the game's aspect ratio makes it.
        LayoutUpdated += (_, _) =>
        {
            if (Parent is Canvas { ActualHeight: > 0 } canvas)
                Canvas.SetLeft(this, (canvas.ActualWidth / canvas.ActualHeight * OverlayWindow.BaselineHeight - ActualWidth) / 2);
        };
    }

    /// <summary>Called on the log follower's thread after each line: shows the bar while a Game is on screen and updates its lists when they change.</summary>
    public void Follow(Tracker tracker)
    {
        var game = tracker.GameOnScreen;
        var now = (game, game?.LobbyTribes, tracker.Cards);
        if (now == shown) return;
        shown = now;
        var lists = game is null ? null : Enumerable.Range(1, 7).Select(tier => tracker.Cards.TierList(tier, game)).ToArray();
        var lobbyTribesUnknown = game?.LobbyTribes is null;
        Dispatcher.InvokeAsync(() =>
        {
            (this.lists, this.lobbyTribesUnknown) = (lists, lobbyTribesUnknown);
            Visibility = lists is null ? Visibility.Collapsed : Visibility.Visible;
            Open(lists is null ? 0 : open);
        });
    }

    /// <summary>Opens a Tier's list, as clicking its button does; 0 closes it.</summary>
    public void Open(int tier)
    {
        open = tier;
        for (var i = 0; i < buttons.Length; i++) buttons[i].BorderBrush = i + 1 == tier ? Gold : Brushes.Transparent;
        list.Visibility = tier == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (tier == 0) return;
        var groups = lists![tier - 1];
        var content = new StackPanel();
        if (groups.Count == 0) content.Children.Add(Note("No card data for this game build."));
        else if (lobbyTribesUnknown) content.Children.Add(Note("Lobby tribes not known yet: every Tribe is listed."));
        var columns = new WrapPanel { MaxWidth = 1800 };
        foreach (var group in groups)
        {
            var column = new StackPanel { Width = 210, Margin = new Thickness(6, 2, 6, 6) };
            column.Children.Add(new TextBlock { Text = group.Name, Foreground = Gold, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 2) });
            foreach (var card in group.Cards) column.Children.Add(Row(card));
            columns.Children.Add(column);
        }
        content.Children.Add(columns);
        list.Child = content;
    }

    TextBlock Row(Card card)
    {
        // A background makes the whole row hoverable, not just its glyphs.
        var row = new TextBlock { Text = Line(card), Tag = card, Foreground = Brushes.White, Background = Brushes.Transparent, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis };
        row.MouseEnter += (_, _) => { hovered = row; goldenDelay.Stop(); goldenDelay.Start(); };
        row.MouseLeave += (_, _) => { hovered = null; (row.Text, row.Foreground) = (Line(card), Brushes.White); };
        return row;
    }

    static string Line(Card card) => card.IsPoolSpell ? card.Name : $"{card.Name}  {card.Attack}/{card.Health}";

    static TextBlock Note(string text) => new() { Text = text, Foreground = Brushes.LightGray, FontSize = 14, FontStyle = FontStyles.Italic, Margin = new Thickness(6, 0, 6, 4) };
}
