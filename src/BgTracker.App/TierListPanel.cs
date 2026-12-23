using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// The Tier list, in the right margin: buttons pick a Tier, a Tribe and a Keyword, and the cards the shop can offer open under them,
/// in more columns towards the board when one is not enough. Resting on a card shows it whole with its Golden version; clicking it pins it,
/// and clicking a Tribe's name pins the Tribe. It shows in a Game and between Games, never in Hearthstone's other modes.
/// </summary>
sealed class TierListPanel : StackPanel
{
    const double ColumnWidth = 214, RowHeight = 24, Top = 12, Bottom = 12;

    readonly StackPanel buttons = new(), main;
    readonly StackPanel columns = new() { Orientation = Orientation.Horizontal };
    readonly StackPanel preview = new() { Orientation = Orientation.Horizontal, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top };
    readonly DispatcherTimer previewDelay = new() { Interval = TimeSpan.FromSeconds(0.25) };
    readonly HashSet<string> pinned = [];
    Game? game;
    Cards cards = Cards.None;
    int? tier;
    string? group, keyword;
    bool pickingKeyword;
    readonly List<(Card Card, FrameworkElement Row)> listed = [];
    (Card Card, FrameworkElement Row)? hovered;
    (Game?, IReadOnlyList<string>?, Cards, bool) shown; // what Follow last sent, on the follower's thread

    /// <summary>The Pinned cards: card IDs, and Tribes as the Tier list names them. They last until the app closes.</summary>
    public IReadOnlySet<string> Pinned => pinned;

    public event Action? PinsChanged;

    public TierListPanel()
    {
        (Orientation, HorizontalAlignment, VerticalAlignment, Margin) = (Orientation.Horizontal, HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, Top, 8, 0));
        Visibility = Visibility.Collapsed;
        main = new StackPanel { Width = ColumnWidth, Children = { buttons } };
        Children.Add(preview);
        Children.Add(columns);
        Children.Add(Panel(main));
        previewDelay.Tick += (_, _) => { previewDelay.Stop(); ShowPreview(); };
    }

    static Border Panel(UIElement content) => new()
    {
        Child = content, Background = Look.Night, CornerRadius = new CornerRadius(6), Padding = new Thickness(6), VerticalAlignment = VerticalAlignment.Top,
    };

    /// <summary>Called on the log follower's thread after each line: takes the Game on screen, its Lobby tribes and the card data when they change.</summary>
    /// <param name="cards">The card data to list: the log's, or before its first Game the latest.</param>
    public void Follow(Tracker tracker, Cards cards)
    {
        var game = tracker.GameOnScreen;
        var visible = (game is not null || !tracker.InAnyGame) && cards != Cards.None;
        var now = (game, game?.LobbyTribes, cards, visible);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() =>
        {
            if (this.game != game) (tier, group, keyword, pickingKeyword) = (null, null, null, false);
            (this.game, this.cards) = (game, cards);
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            Fill();
        });
    }

    /// <summary>Opens a Tier's list, as clicking its button does; null closes it.</summary>
    public void Open(int? tier)
    {
        this.tier = tier;
        Fill();
    }

    void Fill()
    {
        hovered = null;
        listed.Clear();
        // A Tribe picked before the Lobby tribes were known may not be one of them.
        if (group is not null && !cards.TierListGroups(game).Contains(group)) group = null;
        ShowPreview();
        FillButtons();
        columns.Children.Clear();
        while (main.Children.Count > 1) main.Children.RemoveAt(1);
        if (tier is null && group is null && keyword is null) return;

        var groups = cards.TierList(game, tier, group, keyword);
        if (groups.Count == 0) main.Children.Add(Note("No cards here"));
        else if (game is { LobbyTribes: null }) main.Children.Add(Note("Every Tribe is listed until the lobby's are known"));
        main.Measure(new Size(ColumnWidth, double.PositiveInfinity));
        var height = OverlayWindow.BaselineHeight - Top - Bottom - 12; // 12 is the panel's own padding
        var filled = TierListLayout.Columns(groups, (int)((height - main.DesiredSize.Height) / RowHeight), (int)(height / RowHeight));
        AddRows(main, filled[0]);
        foreach (var more in filled.Skip(1))
        {
            var column = new StackPanel { Width = ColumnWidth };
            AddRows(column, more);
            var panel = Panel(column);
            panel.Margin = new Thickness(0, 0, 8, 0);
            columns.Children.Insert(0, panel); // away from the margin, as the list goes on
        }
    }

    void FillButtons()
    {
        buttons.Children.Clear();
        buttons.Width = ColumnWidth;
        var tiers = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7, Margin = new Thickness(-1.5, 0, -1.5, 5) };
        foreach (var number in Enumerable.Range(1, 7))
        {
            var button = Button($"{number}", 18, FontWeights.Bold, tier == number, () => tier = tier == number ? null : number, Look.Gold);
            (button.Height, button.Margin) = (32, new Thickness(1.5, 0, 1.5, 0));
            tiers.Children.Add(button);
        }
        buttons.Children.Add(tiers);

        var filters = new WrapPanel { Margin = new Thickness(0, 0, -4, 0) };
        foreach (var name in cards.TierListGroups(game))
            filters.Children.Add(Chip(name == Cards.TavernSpells ? "Spells" : name, group == name, () => group = group == name ? null : name));
        filters.Children.Add(Chip(keyword ?? "Any keyword", keyword is not null, () => (keyword, pickingKeyword) = (null, keyword is null && !pickingKeyword)));
        buttons.Children.Add(filters);
        if (!pickingKeyword) return;
        var keywords = new WrapPanel { Margin = new Thickness(0, 6, -4, 0) };
        foreach (var name in Keywords.All) keywords.Children.Add(Chip(name, false, () => (keyword, pickingKeyword) = (name, false)));
        buttons.Children.Add(keywords);
    }

    Border Chip(string text, bool on, Action pick)
    {
        var chip = Button(text, 13, on ? FontWeights.SemiBold : FontWeights.Normal, on, pick, Look.Ink);
        (chip.Padding, chip.Margin) = (new Thickness(8, 4, 8, 4), new Thickness(0, 0, 3, 3));
        return chip;
    }

    Border Button(string text, double size, FontWeight weight, bool on, Action pick, Brush color)
    {
        var label = Look.Text(text, size, on ? Look.OnBright : color, weight);
        (label.HorizontalAlignment, label.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var button = new Border { Child = label, Background = on ? Look.Gold : Look.Raised, CornerRadius = new CornerRadius(4) };
        button.MouseLeftButtonDown += (_, _) => { pick(); Fill(); };
        return button;
    }

    void AddRows(StackPanel column, IEnumerable<TierGroup> groups)
    {
        foreach (var group in groups)
        {
            var name = Look.Text(group.Name, 13, pinned.Contains(group.Name) ? Look.Gold : Look.Muted, FontWeights.SemiBold);
            (name.Margin, name.VerticalAlignment) = (new Thickness(8, 0, 0, 2), VerticalAlignment.Bottom);
            var heading = new Border { Height = RowHeight, Background = Brushes.Transparent, Child = name };
            if (group.IsTribe) heading.MouseLeftButtonDown += (_, _) => Pin(group.Name);
            column.Children.Add(heading);
            foreach (var card in group.Cards) column.Children.Add(Row(card));
        }
    }

    Border Row(Card card)
    {
        var isPinned = pinned.Contains(card.Id);
        var name = Look.Text(card.Name, 14, isPinned ? Look.Gold : Look.Ink);
        (name.Margin, name.VerticalAlignment) = (new Thickness(8, 0, 44, 0), VerticalAlignment.Center);
        // Readable over the card's picture.
        name.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0x10, 0x11, 0x22), ShadowDepth = 0, BlurRadius = 5, Opacity = 1 };
        var stats = new Border
        {
            Background = Look.Deep, CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 1, 5, 2), Margin = new Thickness(0, 0, 3, 0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Child = card.IsPoolSpell ? Look.Text($"{card.Cost}", 13, Look.Gold, FontWeights.SemiBold) : Look.Text($"{card.Attack}/{card.Health}", 13, weight: FontWeights.SemiBold),
        };
        var mark = new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Left, Background = isPinned ? Look.Gold : null };
        var row = new Border
        {
            Height = RowHeight - 1, Margin = new Thickness(0, 1, 0, 0), Background = Look.Row,
            Child = new Grid { Children = { Art.Strip(card.Id, 120, RowHeight - 1), name, stats, mark } },
        };
        row.MouseEnter += (_, _) => { hovered = (card, row); row.Background = Look.Raised; previewDelay.Stop(); previewDelay.Start(); };
        row.MouseLeave += (_, _) => { hovered = null; row.Background = Look.Row; ShowPreview(); };
        row.MouseLeftButtonDown += (_, _) => Pin(card.Id);
        listed.Add((card, row));
        return row;
    }

    void Pin(string what)
    {
        if (!pinned.Remove(what)) pinned.Add(what);
        Fill();
        PinsChanged?.Invoke();
    }

    void ShowPreview()
    {
        previewDelay.Stop();
        preview.Children.Clear();
        if (hovered is not var (card, row)) return;
        preview.Children.Add(Art.Whole(card, golden: false));
        if (card.Golden is { } golden) preview.Children.Add(Art.Whole(golden, golden: true));
        // Beside its row, as far as the screen allows; the pictures are 388 high.
        var y = row.TranslatePoint(new Point(0, 0), this).Y - 150;
        preview.Margin = new Thickness(0, Math.Clamp(y, 0, OverlayWindow.BaselineHeight - Top - 400), 4, 0);
    }

    /// <summary>Shows the listed card at an index whole, as resting on its row does.</summary>
    public void Preview(int index)
    {
        hovered = index < listed.Count ? listed[index] : null;
        ShowPreview();
    }

    static TextBlock Note(string text)
    {
        var note = Look.Text(text, 13, Look.Muted);
        (note.TextWrapping, note.Margin) = (TextWrapping.Wrap, new Thickness(2, 6, 2, 2));
        return note;
    }
}
