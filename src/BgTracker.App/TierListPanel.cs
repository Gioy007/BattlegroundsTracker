using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// The Tier list, in the right margin: buttons pick a Tier, a Tribe and a Keyword, or the Comps, and the cards the shop can offer open under them,
/// in more columns towards the board when one is not enough. Resting on a card shows it whole with its Golden version; clicking it pins it,
/// and clicking the pin of a Tribe or of an open Comp, or a Tribe's heading, pins that. It shows in a Game and between Games, never in Hearthstone's other modes.
/// </summary>
sealed partial class TierListPanel : StackPanel
{
    const double ColumnWidth = 240, RowHeight = 26, Gap = 2, Top = 12, Bottom = 12;

    // A group's heading has its own colour, so that you find it in a long list. All light enough for dark letters.
    // shortcut: a Tribe new to a patch has the colour of the groups without one, add it when two headings look alike.
    static readonly Dictionary<string, Brush> Hues = new()
    {
        ["Aberration"] = Look.Of(0xFFA9DB6B), ["Beast"] = Look.Of(0xFFFFB25E), ["Demon"] = Look.Of(0xFFFF9BC0), ["Dragon"] = Look.Of(0xFFFF9D8A), ["Elemental"] = Look.Of(0xFF8FD6FF),
        ["Mech"] = Look.Of(0xFFFFE07A), ["Murloc"] = Look.Of(0xFF7FE0C3), ["Naga"] = Look.Of(0xFF7FB8FF), ["Pirate"] = Look.Of(0xFFE8C08A), ["Quilboar"] = Look.Of(0xFFF0A9A0), ["Undead"] = Look.Of(0xFFE59BFF),
    };

    readonly StackPanel buttons = new(), main;
    readonly StackPanel columns = new() { Orientation = Orientation.Horizontal };
    readonly StackPanel preview = new() { Orientation = Orientation.Horizontal, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top };
    readonly DispatcherTimer previewDelay = new() { Interval = TimeSpan.FromSeconds(0.25) };
    Game? game;
    Cards cards = Cards.None;
    int? tier;
    string? group, keyword;
    bool pickingKeyword;
    readonly List<(Card Card, FrameworkElement Row)> listed = [];
    (Card Card, FrameworkElement Row)? hovered;
    (Game?, IReadOnlyList<string>?, Cards, bool) shown; // what Follow last sent, on the follower's thread

    /// <summary>The Pinned cards, which you pin here.</summary>
    public Pins Pins { get; } = new();

    public TierListPanel()
    {
        (Orientation, HorizontalAlignment, VerticalAlignment, Margin) = (Orientation.Horizontal, HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, Top, 0, 0));
        Visibility = Visibility.Collapsed;
        main = new StackPanel { Width = ColumnWidth, VerticalAlignment = VerticalAlignment.Top, Children = { buttons } };
        Children.Add(preview);
        Children.Add(columns);
        Children.Add(main);
        Pins.Changed += Fill;
        previewDelay.Tick += (_, _) => { previewDelay.Stop(); ShowPreview(); };
    }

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
            if (this.game != game) (tier, group, keyword, pickingKeyword, showingComps, openComp) = (null, null, null, false, false, null);
            (this.game, this.cards) = (game, cards);
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            Pins.Follow(game);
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
        if (tier is not null || group is not null || keyword is not null) showingComps = false;
        ShowPreview();
        FillButtons();
        columns.Children.Clear();
        while (main.Children.Count > 1) main.Children.RemoveAt(1);
        if (showingComps) { FillComps(); return; }
        if (tier is null && group is null && keyword is null) return;

        var groups = cards.TierList(game, tier, group, keyword);
        if (groups.Count == 0) main.Children.Add(Note("No cards here"));
        else if (game is { LobbyTribes: null }) main.Children.Add(Note("Every Tribe is listed until the lobby's are known"));
        main.Measure(new Size(ColumnWidth, double.PositiveInfinity));
        var height = OverlayWindow.BaselineHeight - Top - Bottom;
        var filled = TierListLayout.Columns(groups, (int)((height - main.DesiredSize.Height) / RowHeight), (int)(height / RowHeight));
        AddRows(main, filled[0]);
        foreach (var more in filled.Skip(1)) AddRows(AddColumn(), more);
    }

    // Each further from the margin, as the list goes on. Two are clear of a shop of seven.
    StackPanel AddColumn()
    {
        var column = new StackPanel { Width = ColumnWidth, Margin = new Thickness(0, 0, 6, 0) };
        columns.Children.Insert(0, column);
        return column;
    }

    void FillButtons()
    {
        buttons.Children.Clear();
        var tiers = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var number in Enumerable.Range(1, 7))
        {
            var on = tier == number;
            tiers.Children.Add(Button(new Cut(8, 8)
            {
                Width = 39, Height = 44, Margin = new Thickness(number == 1 ? 0 : -5.5, 0, 0, 0), Background = on ? Look.Gold : Look.Night,
                Child = Look.Figure($"{number}", 31, on ? Look.OnBright : Look.Ink).Centered(),
            }, () => tier = on ? null : number));
        }
        buttons.Children.Add(tiers);
        buttons.Children.Add(Button(new Border
        {
            Height = 27, Margin = new Thickness(0, 4, 0, 0), Background = showingComps ? Look.Gold : Look.Night,
            Child = Look.SideBySide(7, Look.Symbol(Look.Trophy, 15, showingComps ? Look.OnBright : Look.Gold), Look.Text("Comps", 17, showingComps ? Look.OnBright : Look.Ink, FontWeights.SemiBold)).Centered(),
        }, () => (showingComps, openComp, tier, group, keyword, pickingKeyword) = (!showingComps, null, null, null, null, false)));

        var tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new Thickness(0, 4, -3, 0) };
        foreach (var name in cards.TierListGroups(game))
        {
            var on = group == name;
            var label = new Border
            {
                Height = 18, VerticalAlignment = VerticalAlignment.Bottom, Background = on ? Look.Gold : Look.Deep,
                Child = Look.Text(name == Cards.TavernSpells ? "Spells" : name, 15, on ? Look.OnBright : Look.Ink, FontWeights.SemiBold).Centered(),
            };
            var tile = new Grid { Height = 44, Margin = new Thickness(0, 0, 3, 3), Background = Look.Night, Children = { Art.Slice(CardArt.Icon(name), 57, 44, 0, 0), label } };
            if (Cards.IsTribe(name)) tile.Children.Add(PinButton(Pins.Contains(name), () => Pins.Toggle(name)));
            tiles.Children.Add(Button(tile, () => group = on ? null : name));
        }
        buttons.Children.Add(tiles);

        buttons.Children.Add(Button(new Border
        {
            Height = 27, Background = keyword is null ? Look.Night : Look.Gold,
            Child = Look.SideBySide(7, Look.Symbol(Look.Filter, 15, keyword is null ? Look.Gold : Look.OnBright),
                Look.Text(keyword ?? "Keyword", 17, keyword is null ? Look.Ink : Look.OnBright, FontWeights.SemiBold)).Centered(),
        }, () => (keyword, pickingKeyword) = (null, keyword is null && !pickingKeyword)));
        if (!pickingKeyword) return;
        var keywords = new WrapPanel { Margin = new Thickness(0, 3, -3, 0) };
        foreach (var name in Keywords.All)
            keywords.Children.Add(Button(new Border
            {
                Height = 27, Margin = new Thickness(0, 0, 3, 3), Padding = new Thickness(9, 0, 9, 0), Background = Look.Raised, Child = Look.Text(name, 17),
            }, () => (keyword, pickingKeyword) = (name, false)));
        buttons.Children.Add(keywords);
    }

    FrameworkElement Button(FrameworkElement button, Action pick)
    {
        button.MouseLeftButtonDown += (_, _) => { pick(); Fill(); };
        return button;
    }

    // The pin in the corner of a Tribe's button or of a Comp.
    static Border PinButton(bool on, Action toggle)
    {
        var pin = new Border
        {
            Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Background = on ? Look.Gold : Look.Deep, Child = Look.Symbol(on ? Look.Pin : Look.PinOff, 14, on ? Look.OnBright : Look.Ink).Centered(),
        };
        pin.MouseLeftButtonDown += (_, e) => { e.Handled = true; toggle(); }; // not a click on the button under it
        return pin;
    }

    void AddRows(StackPanel column, IEnumerable<TierGroup> groups)
    {
        foreach (var group in groups)
        {
            // A group is a Tier when the list has no single one, unless it is a Comp's.
            var name = Look.SideBySide(6, tier is null && !showingComps ? Look.Symbol(Look.Star, 13, Look.OnBright) : null, Look.Text(group.Name, 20, Look.OnBright, FontWeights.Bold),
                group.IsTribe ? Look.Symbol(Pins.Contains(group.Name) ? Look.Pin : Look.PinOff, 14, Look.OnBright) : null);
            var heading = Heading(name, Hues.GetValueOrDefault(group.Name, Look.Muted));
            if (group.IsTribe) heading.MouseLeftButtonDown += (_, _) => Pins.Toggle(group.Name);
            column.Children.Add(heading);
            foreach (var card in group.Cards) column.Children.Add(Row(card));
        }
    }

    static Cut Heading(FrameworkElement name, Brush back) => new(0, 11)
    {
        Height = RowHeight - Gap, Margin = new Thickness(0, Gap, 0, 0), MinWidth = 124, Padding = new Thickness(9, 0, 22, 0), HorizontalAlignment = HorizontalAlignment.Left,
        Background = back, Child = name,
    };

    Grid Row(Card card)
    {
        const double Height = RowHeight - Gap;
        var isPinned = Pins.Contains(card.Id);
        var (back, front) = isPinned ? (Look.Gold, Look.OnBright) : (Look.Deep, Look.Ink);
        var picture = Art.Slice(card.Id, 150, Height, 11, 0);
        picture.HorizontalAlignment = HorizontalAlignment.Right;
        var pin = isPinned ? Look.Symbol(Look.Pin, 13, front) : new();
        pin.Margin = new Thickness(0, 0, isPinned ? 5 : 0, 0);
        var name = new Cut(0, 11)
        {
            Background = back, Padding = new Thickness(9, 0, 19, 0), MaxWidth = ColumnWidth - 40, HorizontalAlignment = HorizontalAlignment.Left,
            Child = new DockPanel { Children = { pin, Look.Text(card.Name, 18, front) } }, // a panel that lets a long name end in an ellipsis
        };
        var stats = new Cut(9, 0)
        {
            Width = 54, Background = Look.Deep, Padding = new Thickness(8, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Right,
            Child = (card.IsPoolSpell ? Look.SideBySide(4, Look.Text($"{card.Cost}", 20, Look.Gold, FontWeights.Bold), Look.Coin())
                : (FrameworkElement)Look.Text($"{card.Attack}/{card.Health}", 20, weight: FontWeights.Bold)).Centered(),
        };
        var row = new Grid { Height = Height, Margin = new Thickness(0, Gap, 0, 0), Background = Look.Deep, Children = { picture, name, stats } };
        row.MouseEnter += (_, _) => { hovered = (card, row); if (!isPinned) name.Background = Look.Raised; previewDelay.Stop(); previewDelay.Start(); };
        row.MouseLeave += (_, _) => { hovered = null; name.Background = back; ShowPreview(); };
        row.MouseLeftButtonDown += (_, _) => Pins.Toggle(card.Id);
        listed.Add((card, row));
        return row;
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

    static Border Note(string text)
    {
        var note = Look.Text(text, 17);
        (note.TextWrapping, note.TextTrimming) = (TextWrapping.Wrap, TextTrimming.None);
        return new() { Margin = new Thickness(0, 3, 0, 1), Padding = new Thickness(9, 4, 9, 5), Background = Look.Night, Child = note };
    }
}
