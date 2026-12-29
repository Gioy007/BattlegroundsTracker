using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// The Tier list, in the right margin: buttons for the Tiers, and tabs with the Tribes, the Comps, the Keywords and, once you have picked one, your hero. An entry of a tab opens its cards under it,
/// and the others stay where they are; cards that don't fit go on in more columns towards the board. Resting on a card shows it whole with its Golden version;
/// clicking it pins it, and clicking the pin of a Tribe, a Comp or a Keyword, or a Tribe's heading, pins that. It shows in a Game and between Games, never in
/// Hearthstone's other modes. What is open folds away during a Combat, and the buttons stay.
/// </summary>
sealed partial class TierListPanel : StackPanel
{
    const double ColumnWidth = 190, RowHeight = 21, Gap = 2, Top = 12;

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
    Opened open = Opened.Nothing, folded = Opened.Nothing; // now, and when the Combat on screen started
    StackPanel list = new(); // the cards, under the entry they belong to
    bool spellsOpen;
    int? spells; // how many Tavern spells the list has, when they fold under their heading
    readonly List<(Card Card, FrameworkElement Row)> listed = [];
    (Card Card, FrameworkElement Row)? hovered;
    (Game?, IReadOnlyList<string>?, Cards, bool, bool, string?) shown; // what Follow last sent, on the follower's thread

    // How high a column can be: in a Game it ends above the Suggested Comps.
    double Room => OverlayWindow.BaselineHeight - Top - (game is null ? 12 : SuggestedCompsPanel.Above + 6);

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

    /// <summary>Called on the log follower's thread after each line: takes the Game on screen, its Lobby tribes, your hero and the card data when they change.</summary>
    /// <param name="cards">The card data to list: the log's, or before its first Game the latest.</param>
    public void Follow(Tracker tracker, Cards cards)
    {
        var game = tracker.GameOnScreen;
        var visible = (game is not null || !tracker.InAnyGame) && cards != Cards.None;
        var inCombat = game is { InCombat: true };
        var now = (game, game?.LobbyTribes, cards, visible, inCombat, game?.Hero);
        if (now == shown) return;
        var turned = inCombat != shown.Item5;
        shown = now;
        Dispatcher.InvokeAsync(() =>
        {
            if (this.game != game) (open, folded, spellsOpen) = (Opened.Nothing, Opened.Nothing, false);
            if (turned && inCombat) (folded, open) = (open, Opened.Nothing);
            else if (turned && open == Opened.Nothing) open = folded; // unless you have opened something else during the Combat
            (this.game, this.cards) = (game, cards);
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            Pins.Follow(game);
            if (game is not null) AskForGuides(); // for the Hero tips and the Suggested Comps
            Fill();
        });
    }

    /// <summary>Opens a tab and one of its entries, by its place from the top if there is one there, or a Tier, as clicking them does.</summary>
    public void Open(int? tier, Tab tab = Tab.None, int place = -1)
    {
        var entry = tab switch
        {
            Tab.Tribes => cards.TierListGroups(game).ElementAtOrDefault(place),
            Tab.Comps => Comps?.For(game).ElementAtOrDefault(place) is { } comp ? $"{comp.Id}" : null,
            _ => Keywords.All.ElementAtOrDefault(place),
        };
        open = new(tier, tab, entry);
        Fill();
    }

    void Fill()
    {
        hovered = null;
        listed.Clear();
        // A Tribe opened before the Lobby tribes were known may not be one of them.
        if (open.Group is not null && !cards.TierListGroups(game).Contains(open.Group)) open = open with { Entry = null };
        ShowPreview();
        FillButtons();
        columns.Children.Clear();
        while (main.Children.Count > 1) main.Children.RemoveAt(1);
        list = new();
        switch (open.Tab)
        {
            case Tab.None: main.Children.Add(list); break;
            case Tab.Tribes:
                foreach (var name in cards.TierListGroups(game))
                    AddEntry(name, Short(name), 24, Hues.GetValueOrDefault(name, Look.Muted), CardArt.Icon(name), 62, Cards.IsTribe(name) ? (Pins.Contains(name), () => Pins.Toggle(name)) : null);
                break;
            case Tab.Keywords:
                foreach (var name in Keywords.All) AddEntry(name, name, 22, Look.Gold, pin: (Pins.Contains(name), () => Pins.Toggle(name)));
                break;
            case Tab.Comps: FillComps(); return;
            case Tab.Hero:
                if (game?.Hero is { } hero) FillHero(hero);
                return;
        }
        var (tier, group, keyword) = (open.Tier, open.Group, open.Keyword);
        if (group is null && keyword is null && (tier is null || open.Tab != Tab.None)) return;

        var groups = cards.TierList(game, tier, group, keyword);
        // A whole Tier has as many Tavern spells as three Tribes have minions: they wait under their heading.
        spells = group is null && keyword is null ? groups.FirstOrDefault(g => g.Name == Cards.TavernSpells)?.Cards.Count : null;
        if (spells is not null && !spellsOpen) groups = [.. groups.Select(g => g.Name == Cards.TavernSpells ? g with { Cards = [] } : g)];
        if (groups.Count == 0) list.Children.Add(Note("No cards here"));
        else if (game is { LobbyTribes: null }) list.Children.Add(Note("Every Tribe is listed until the lobby's are known"));
        AddCards(groups);
    }

    // As many as fit under the open entry with the others after it, and the rest in more columns.
    void AddCards(IReadOnlyList<TierGroup> groups)
    {
        main.Measure(new Size(ColumnWidth, double.PositiveInfinity));
        var filled = TierListLayout.Columns(groups, (int)((Room - main.DesiredSize.Height) / RowHeight), (int)(Room / RowHeight));
        AddRows(list, filled[0]);
        foreach (var more in filled.Skip(1)) AddRows(AddColumn(), more);
    }

    // An entry of the open tab, with the cards after it when it is the open one. The pin has its own clicks.
    void AddEntry(string entry, string name, double height, Brush hue, string? picture = null, double pictureWidth = 0, (bool On, Action Toggle)? pin = null, string? grade = null)
    {
        var on = open.Entry == entry;
        var ink = on ? Look.OnBright : Look.Ink;
        var row = new DockPanel { Height = height, Margin = new Thickness(0, Gap, 0, 0), Background = on ? hue : Look.Night };
        void Add(FrameworkElement part, Dock side) { DockPanel.SetDock(part, side); row.Children.Add(part); }
        var arrow = Look.Symbol(on ? Look.Up : Look.Down, 9, on ? Look.OnBright : Look.Muted);
        arrow.Margin = new Thickness(7, 0, 6, 0);
        Add(arrow, Dock.Left);
        if (grade is not null) Add(new Border { Width = 18, Child = Look.Text(grade, 16, ink, FontWeights.Bold) }, Dock.Left);
        if (pin is var (pinned, toggle))
        {
            var button = new Border { Width = 24, Background = Brushes.Transparent, Child = Look.Symbol(pinned ? Look.Pin : Look.PinOff, 12, on ? Look.OnBright : pinned ? Look.Gold : Look.Muted).Centered() };
            button.MouseLeftButtonDown += (_, e) => { e.Handled = true; toggle(); }; // not a click on the entry
            Add(button, Dock.Right);
        }
        if (picture is not null && !on) Add(Art.Slice(picture, pictureWidth, height, 8, pin is null ? 0 : 8), Dock.Right);
        row.Children.Add(Look.Text(name, 14.5, ink, FontWeights.SemiBold));
        main.Children.Add(Button(row, () => open = open.Pick(entry)));
        if (on) main.Children.Add(list);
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
            var on = open.Tier == number;
            tiers.Children.Add(Button(new Cut(6, 6)
            {
                Width = 30.6, Height = 30, Margin = new Thickness(number == 1 ? 0 : -4, 0, 0, 0), Background = on ? Look.Gold : Look.Night,
                Child = Look.Figure($"{number}", 21, on ? Look.OnBright : Look.Ink).Centered(),
            }, () => open = open.Pick(number)));
        }
        buttons.Children.Add(tiers);
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 1) };
        foreach (var (tab, width, size) in game?.Hero is null ? new[] { (Tab.Tribes, 65, 14.5), (Tab.Comps, 60, 14.5), (Tab.Keywords, 71, 14.5) }
            : [(Tab.Tribes, 49, 14), (Tab.Comps, 47, 14), (Tab.Keywords, 62, 14), (Tab.Hero, 41, 14)])
            tabs.Children.Add(Button(new Cut(5, 5)
            {
                Width = width, Height = 23, Margin = new Thickness(tabs.Children.Count == 0 ? 0 : -3, 0, 0, 0), Background = open.Tab == tab ? Look.Gold : Look.Night,
                Child = Look.Text($"{tab}", size, open.Tab == tab ? Look.OnBright : Look.Ink, FontWeights.SemiBold).Centered(),
            }, () => open = open.Pick(tab)));
        buttons.Children.Add(tabs);
    }

    static string Short(string group) => group == Cards.TavernSpells ? "Spells" : group;

    FrameworkElement Button(FrameworkElement button, Action pick)
    {
        button.MouseLeftButtonDown += (_, _) => { pick(); Fill(); };
        return button;
    }

    void AddRows(StackPanel column, IEnumerable<TierGroup> groups)
    {
        foreach (var group in groups)
        {
            var folds = group.Name == Cards.TavernSpells && spells is not null;
            // A group is a Tier when the list has no single one, unless it is a Comp's or a hero's.
            var name = Look.SideBySide(5, open.Tier is null && open.Tab is not (Tab.Comps or Tab.Hero) ? Look.Symbol(Look.Star, 11, Look.OnBright) : null, Look.Text(group.Name, 15.5, Look.OnBright, FontWeights.Bold),
                group.IsTribe ? Look.Symbol(Pins.Contains(group.Name) ? Look.Pin : Look.PinOff, 11.5, Look.OnBright)
                    : folds ? Look.SideBySide(5, Look.Text($"{spells}", 15.5, Look.OnBright), Look.Symbol(spellsOpen ? Look.Up : Look.Down, 9, Look.OnBright)) : null);
            var heading = Heading(name, Hues.GetValueOrDefault(group.Name, Look.Muted));
            if (group.IsTribe) heading.MouseLeftButtonDown += (_, _) => Pins.Toggle(group.Name);
            if (folds) Button(heading, () => spellsOpen = !spellsOpen);
            if (group.Name != open.Group) column.Children.Add(heading); // the open entry's name is already over it
            foreach (var card in group.Cards) column.Children.Add(Row(card));
        }
    }

    static Cut Heading(FrameworkElement name, Brush back) => new(0, 8)
    {
        Height = RowHeight - Gap, Margin = new Thickness(0, Gap, 0, 0), MinWidth = 90, Padding = new Thickness(7, 0, 17, 0), HorizontalAlignment = HorizontalAlignment.Left,
        Background = back, Child = name,
    };

    Grid Row(Card card)
    {
        const double Height = RowHeight - Gap;
        var isPinned = Pins.Contains(card.Id);
        var (back, front) = isPinned ? (Look.Gold, Look.OnBright) : (Look.Deep, Look.Ink);
        var picture = Art.Slice(card.Id, 112, Height, 8, 0);
        picture.HorizontalAlignment = HorizontalAlignment.Right;
        var pin = isPinned ? Look.Symbol(Look.Pin, 11, front) : new();
        pin.Margin = new Thickness(0, 0, isPinned ? 4 : 0, 0);
        var name = new Cut(0, 8)
        {
            Background = back, Padding = new Thickness(7, 0, 14, 0), MaxWidth = ColumnWidth - 32, HorizontalAlignment = HorizontalAlignment.Left,
            Child = new DockPanel { Children = { pin, Look.Text(card.Name, 14.5, front) } }, // a panel that lets a long name end in an ellipsis
        };
        var stats = new Cut(7, 0)
        {
            Width = 43, Background = Look.Deep, Padding = new Thickness(6, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Right,
            Child = (card.IsPoolSpell ? Look.SideBySide(3, Look.Text($"{card.Cost}", 15.5, Look.Gold, FontWeights.Bold), Look.Coin())
                : (FrameworkElement)Look.Text($"{card.Attack}/{card.Health}", 15.5, weight: FontWeights.Bold)).Centered(),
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
        preview.Margin = new Thickness(0, Math.Clamp(y, 0, Room - 388), 4, 0);
    }

    /// <summary>Shows the listed card at an index whole, as resting on its row does.</summary>
    public void Preview(int index)
    {
        hovered = index < listed.Count ? listed[index] : null;
        ShowPreview();
    }

    static Border Note(string text, string below = "")
    {
        var note = Look.Text(text, 14.5);
        if (below.Length > 0) note.Inlines.Add(new System.Windows.Documents.Run(text.Length > 0 ? $"\n{below}" : below) { FontSize = 13, Foreground = Look.Muted });
        (note.TextWrapping, note.TextTrimming) = (TextWrapping.Wrap, TextTrimming.None);
        return new() { Margin = new Thickness(0, 3, 0, 1), Padding = new Thickness(7, 3, 7, 4), Background = Look.Night, Child = note };
    }
}
