using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

// The Comps' tab: those you can go for, and the open one's cards and how to play it.
sealed partial class TierListPanel
{
    (Comps? Comps, Cards Cards, DateTime Asked)? loaded;

    /// <summary>Loads the Comps, with a card data. Called off the UI thread, when a Game starts or you open them.</summary>
    public Func<Cards, Comps?> LoadComps { get; set; } = _ => null;

    /// <summary>The Comps; null until they are loaded, and when they can't be.</summary>
    public Comps? Comps => loaded?.Comps;

    public event Action? CompsLoaded;

    /// <summary>The loading of the Comps under way.</summary>
    public Task LoadingComps { get; private set; } = Task.CompletedTask;

    /// <summary>The Comp whose cards are listed; null for none.</summary>
    public Comp? OpenedComp => open.Tab == Tab.Comps ? Comps?.For(game).FirstOrDefault(c => $"{c.Id}" == open.Entry) : null;

    void AskForComps()
    {
        // Without an answer they are left alone for the day, like when there is one.
        if (!LoadingComps.IsCompleted || loaded is var (comps, with, asked) && DateTime.UtcNow - asked < TimeSpan.FromDays(1) && (comps is null || with == cards)) return;
        var from = cards;
        LoadingComps = Task.Run(() => LoadComps(from)).ContinueWith(read =>
        {
            Dispatcher.InvokeAsync(() => { loaded = (read.IsCompletedSuccessfully ? read.Result : null, from, DateTime.UtcNow); Fill(); CompsLoaded?.Invoke(); });
        }, TaskScheduler.Default);
    }

    void FillComps()
    {
        AskForComps();
        var comps = Comps;
        var source = new StackPanel { Children = { Look.SideBySide(6, Look.Text("Open on HSReplay", 14.5, weight: FontWeights.SemiBold), Look.Symbol(Look.Outside, 11, Look.Gold)) } };
        if (comps is not null) source.Children.Add(Look.Text($"By {comps.Authors}, {comps.Updated.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}", 13, Look.Muted));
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

    // Such as "Pirate, easy".
    static string About(Comp comp) => $"{comp.Tribe ?? "No Tribe"}, {(comp.Difficulty <= 1 ? "easy" : comp.Difficulty == 2 ? "medium" : "hard")}";
}
