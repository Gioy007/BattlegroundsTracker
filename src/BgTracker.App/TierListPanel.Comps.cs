using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

// The Comps' tab: those you can go for, and the open one's cards and how to play it. And your hero's, with its Hero tip and the cards that names.
sealed partial class TierListPanel
{
    (Comps? Comps, HeroTips? HeroTips, Cards Cards, DateTime Asked)? loaded;

    /// <summary>Loads HSReplay's guides, with a card data. Called off the UI thread, when a Game starts or you open the Comps.</summary>
    public Func<Cards, (Comps?, HeroTips?)> LoadGuides { get; set; } = _ => default;

    /// <summary>The Comps; null until they are loaded, and when they can't be.</summary>
    public Comps? Comps => loaded?.Comps;

    /// <summary>The Hero tips; null until they are loaded, and when they can't be.</summary>
    public HeroTips? HeroTips => loaded?.HeroTips;

    public event Action? GuidesLoaded;

    /// <summary>The loading of the guides under way.</summary>
    public Task LoadingGuides { get; private set; } = Task.CompletedTask;

    /// <summary>The Comp whose cards are listed; null for none.</summary>
    public Comp? OpenedComp => open.Tab == Tab.Comps ? Comps?.For(game).FirstOrDefault(c => $"{c.Id}" == open.Entry) : null;

    void AskForGuides()
    {
        // Without an answer they are left alone for the day, like when there is one.
        if (!LoadingGuides.IsCompleted || loaded is var (comps, tips, with, asked) && DateTime.UtcNow - asked < TimeSpan.FromDays(1) && (comps is null && tips is null || with == cards)) return;
        var from = cards;
        LoadingGuides = Task.Run(() => LoadGuides(from)).ContinueWith(read =>
        {
            var (comps, tips) = read.IsCompletedSuccessfully ? read.Result : default;
            Dispatcher.InvokeAsync(() => { loaded = (comps, tips, from, DateTime.UtcNow); Fill(); GuidesLoaded?.Invoke(); });
        }, TaskScheduler.Default);
    }

    void FillComps()
    {
        AskForGuides();
        var comps = Comps;
        var source = new StackPanel { Children = { Look.SideBySide(6, Look.Text("Open on HSReplay", 14.5, weight: FontWeights.SemiBold), Look.Symbol(Look.Outside, 11, Look.Gold)) } };
        if (comps is not null) source.Children.Add(Look.Text(By(comps.Authors, comps.Updated), 13, Look.Muted));
        main.Children.Add(Button(new Border { Margin = new Thickness(0, 3, 0, 1), Padding = new Thickness(7, 3, 7, 4), Background = Look.Night, Child = source },
            () => Process.Start(new ProcessStartInfo(BgTracker.Comps.Page) { UseShellExecute = true })));
        if (comps is null)
        {
            main.Children.Add(Note(loaded is null ? "Loading the Comps" : "The Comps can't be loaded today"));
            return;
        }

        // shortcut: more than 34 Comps between Games run off the screen, split them by Tribe when HSReplay has that many.
        foreach (var one in comps.For(game))
            AddEntry($"{one.Id}", one.ShortName, 26, Look.Gold, one.Tribe is null ? null : CardArt.Icon(one.Tribe), 30, (Pins.Contains(one), () => Pins.Toggle(one)), one.Grade);
        if (OpenedComp is not { } comp) return;
        list.Children.Add(Note(comp.Summary, About(comp)));
        AddCards([.. new[] { new TierGroup("Core cards", comp.CoreCards), new TierGroup("Support cards", comp.SupportCards) }.Where(g => g.Cards.Count > 0)]);

        var column = AddColumn();
        foreach (var (heading, text) in new[] { ("How to play", comp.HowToPlay), ("When to commit", comp.WhenToCommit) })
        {
            if (text.Length == 0) continue;
            column.Children.Add(Heading(Look.Text(heading, 15.5, Look.OnBright, FontWeights.Bold), Look.Muted));
            column.Children.Add(Note(text));
        }
    }

    void FillHero(string hero)
    {
        var name = Look.Text(cards.Name(hero), 16, Look.OnBright, FontWeights.Bold);
        name.Margin = new Thickness(9, 0, 6, 0);
        main.Children.Add(new DockPanel { Height = 44, Margin = new Thickness(0, 3, 0, 1), Background = Look.Gold, Children = { Art.Slice(hero, 52, 44, 0, 10), name } });
        if (HeroTips?.For(hero) is not { } tip)
        {
            main.Children.Add(Note(loaded is null ? "Loading the Hero tips" : HeroTips is null ? "The Hero tips can't be loaded today" : "No tip for this hero"));
            return;
        }
        var by = Look.Text(By(tip.Author, tip.Updated), 13, Look.Muted);
        by.Margin = new Thickness(0, 3, 0, 0);
        main.Children.Add(new Border { Margin = new Thickness(0, 1, 0, 1), Padding = new Thickness(7, 3, 7, 4), Background = Look.Night, Child = new StackPanel { Children = { Look.Tip(tip, 14.5), by } } });
        main.Children.Add(list);
        if (tip.Cards.Count > 0) AddCards([new("Cards to look for", tip.Cards)]);
    }

    static string By(string authors, DateTime updated) => $"By {authors}, {updated.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}";

    // Such as "Pirate, easy".
    static string About(Comp comp) => $"{comp.Tribe ?? "No Tribe"}, {(comp.Difficulty <= 1 ? "easy" : comp.Difficulty == 2 ? "medium" : "hard")}";
}
