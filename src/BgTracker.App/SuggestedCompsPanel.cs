using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// The Suggested Comps, in the bottom right corner during a Game: each what it is about and a line of small cards under its tab, those you have in colour and the others dimmed.
/// They lie on top of each other and take turns in front, but not while the mouse is over them; clicking a tab brings its Comp to the front.
/// Clicking the text or the cards pins the Comp, or takes its pin off. A pinned one stays in front.
/// </summary>
sealed class SuggestedCompsPanel : Grid
{
    // Just above the client's two buttons, and clear of your Gold.
    const double PanelWidth = 492, Bottom = 50, TabWidth = 166, TabHeight = 22, TextHeight = 20, CardWidth = 74, CardHeight = 70, Edge = 3, Slant = 9;

    /// <summary>How far above the bottom of the screen it ends.</summary>
    public const double Above = Bottom + TabHeight + TextHeight + CardHeight + 2 * Edge;

    static readonly TimeSpan Tick = TimeSpan.FromSeconds(0.25);

    readonly TierListPanel comps;
    readonly CompsInTurn turns = new();
    readonly DispatcherTimer timer = new() { Interval = Tick };
    (Game?, IReadOnlyList<string>?, IReadOnlyList<string>?, bool) shown; // what Follow last sent, on the follower's thread
    Game? game; // the Game on screen, unless you are looking at your teammate's board
    IReadOnlyList<SuggestedComp> suggested = [];
    int? drawn; // the Comp in front as last drawn

    /// <param name="comps">Has the Comps and the pins.</param>
    public SuggestedCompsPanel(TierListPanel comps)
    {
        this.comps = comps;
        (Width, HorizontalAlignment, VerticalAlignment, Margin, ClipToBounds) = (PanelWidth, HorizontalAlignment.Right, VerticalAlignment.Bottom, new Thickness(0, 0, 0, Bottom), true);
        comps.GuidesLoaded += Update;
        comps.Pins.Changed += Update;
        timer.Tick += (_, _) => { if (!IsMouseOver && turns.Wait(Tick)) Fill(slide: true); };
    }

    /// <summary>Called on the log follower's thread after each line: takes your cards, which a Combat leaves as they were before it, and the Lobby tribes.</summary>
    public void Follow(Tracker tracker)
    {
        var yours = tracker.GameOnScreen is { LookingAtTeammate: false } onScreen ? onScreen : null;
        var now = (yours, yours?.Held, yours?.LobbyTribes, yours is not null);
        if (now == shown) return;
        shown = now;
        Dispatcher.InvokeAsync(() => { game = yours; Update(); });
    }

    void Update()
    {
        var next = game is null ? [] : comps.Comps?.Suggested(game, comps.Pins) ?? [];
        if (next.Count == suggested.Count && next.Zip(suggested).All(p => p.First.Comp == p.Second.Comp && p.First.Pinned == p.Second.Pinned && p.First.Line.SequenceEqual(p.Second.Line))) return;
        suggested = next;
        turns.Follow([.. suggested.Select(s => s.Comp.Id)], suggested.FirstOrDefault(s => s.Pinned)?.Comp.Id);
        timer.IsEnabled = suggested.Count > 1;
        Fill(slide: false);
    }

    // The one in front goes in last, over the others: all that shows of those is their tabs, and the one it slides over until it covers it.
    void Fill(bool slide)
    {
        Children.Clear();
        foreach (var (index, one) in suggested.Index().OrderBy(s => s.Item.Comp.Id == turns.Front ? 2 : s.Item.Comp.Id == drawn ? 1 : 0)) Children.Add(Sheet(one, index));
        drawn = turns.Front;
        if (!slide) return;
        var front = new TranslateTransform();
        Children[^1].RenderTransform = front;
        front.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(PanelWidth, 0, TimeSpan.FromSeconds(0.45)) { EasingFunction = new CubicEase() });
    }

    DockPanel Sheet(SuggestedComp one, int index)
    {
        var (comp, pinned, line) = one;
        var (back, ink) = comp.Id == turns.Front ? (Look.Gold, Look.OnBright) : (Look.Raised, Look.Ink);
        var heading = new DockPanel();
        void Add(FrameworkElement part, Dock side) { DockPanel.SetDock(part, side); part.Margin = new Thickness(side == Dock.Right ? 6 : 0, 0, side == Dock.Left ? 6 : 0, 0); heading.Children.Add(part); }
        Add(Look.Figure(comp.Grade, 16, ink), Dock.Left);
        Add(Look.Text($"{line.Count(c => c.Held)}/{line.Count}", 14.5, ink, FontWeights.Bold), Dock.Right);
        if (pinned) Add(Look.Symbol(Look.Pin, 12, ink), Dock.Right);
        heading.Children.Add(Look.Text(comp.ShortName, 14.5, ink, FontWeights.SemiBold)); // in what is left, with an ellipsis when that is too little
        var tab = new Cut(0, 8)
        {
            Width = TabWidth, Height = TabHeight, Margin = new Thickness(index * (TabWidth - 3), 0, 0, 0), Padding = new Thickness(8, 0, 12, 0), HorizontalAlignment = HorizontalAlignment.Left, Background = back, Child = heading,
        };
        tab.MouseLeftButtonDown += (_, _) =>
        {
            var moves = turns.Front != comp.Id;
            turns.Bring(comp.Id);
            if (moves) Fill(slide: true);
        };
        var cards = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (card, held) in line) cards.Children.Add(Tile(card, held, first: cards.Children.Count == 0));
        var body = new StackPanel { Children = { cards } };
        if (comp.Summary.Length > 0)
            body.Children.Insert(0, new Border { Height = TextHeight, Padding = new Thickness(5, 0, 5, 0), Child = Look.Text(comp.Summary, 14) });
        var row = new Border { Background = Look.Night, Padding = new Thickness(Edge), Child = body };
        row.MouseLeftButtonDown += (_, _) => comps.Pins.Toggle(comp);
        DockPanel.SetDock(tab, Dock.Top);
        return new() { Children = { tab, row } }; // the row takes what is left, so that a Comp without a text covers the others too
    }

    static Cut Tile(Card card, bool held, bool first)
    {
        var picture = Art.Slice(card.Id, CardWidth, CardHeight - 16, 0, 0);
        picture.Opacity = held ? 1 : 0.35;
        // A long name shrinks to fit.
        var name = new Viewbox { Height = 14, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(3, 0, 10, 0), Child = Look.Text(card.Name, 11.5, held ? Look.Ink : Look.Muted) };
        return new(Slant, Slant)
        {
            Width = CardWidth, Height = CardHeight, Margin = new Thickness(first ? 0 : 3 - Slant, 0, 0, 0), Background = Look.Deep,
            Child = new StackPanel { Children = { picture, name } },
        };
    }
}
