using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace BgTracker;

// The Comps, which open in the place of the Tier list's cards: the list of those you can go for, or one with its cards and how to play it.
sealed partial class TierListPanel
{
    const double CompHeight = 34;

    (Comps? Comps, Cards Cards, DateTime Asked)? loaded;
    bool showingComps;
    int? openComp;

    /// <summary>Loads the Comps, with a card data. Called off the UI thread, the first time that you open them.</summary>
    public Func<Cards, Comps?> LoadComps { get; set; } = _ => null;

    /// <summary>The loading of the Comps under way.</summary>
    public Task LoadingComps { get; private set; } = Task.CompletedTask;

    /// <summary>The Comp whose cards are listed; null for none.</summary>
    public Comp? OpenedComp => showingComps ? loaded?.Comps?.For(game).FirstOrDefault(c => c.Id == openComp) : null;

    /// <summary>Opens the Comps, as clicking their button does, and one of them by its place in the list if there is one there.</summary>
    public void OpenComps(int place)
    {
        showingComps = true;
        openComp = loaded?.Comps?.For(game).ElementAtOrDefault(place)?.Id;
        Fill();
    }

    void AskForComps()
    {
        // Without an answer they are left alone for the day, like when there is one.
        if (!LoadingComps.IsCompleted || loaded is var (comps, with, asked) && DateTime.UtcNow - asked < TimeSpan.FromDays(1) && (comps is null || with == cards)) return;
        var from = cards;
        LoadingComps = Task.Run(() => LoadComps(from)).ContinueWith(read =>
        {
            Dispatcher.InvokeAsync(() => { loaded = (read.IsCompletedSuccessfully ? read.Result : null, from, DateTime.UtcNow); Fill(); });
        }, TaskScheduler.Default);
    }

    void FillComps()
    {
        AskForComps();
        var comps = loaded?.Comps;
        var source = new StackPanel { Children = { Look.SideBySide(6, Look.Text("Open on HSReplay", 14.5, weight: FontWeights.SemiBold), Look.Symbol(Look.Outside, 11, Look.Gold)) } };
        if (comps is not null) source.Children.Add(Look.Text($"By {comps.Authors}, {comps.Updated.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}", 13, Look.Muted));
        main.Children.Add(Button(new Border { Margin = new Thickness(0, 3, 0, 1), Padding = new Thickness(7, 3, 7, 4), Background = Look.Night, Child = source },
            () => Process.Start(new ProcessStartInfo(Comps.Page) { UseShellExecute = true })));
        if (comps is null)
        {
            main.Children.Add(Note(loaded is null ? "Loading the Comps" : "The Comps can't be loaded today"));
            return;
        }

        if (OpenedComp is { } open) { FillComp(open); return; }
        var list = comps.For(game);
        main.Measure(new Size(ColumnWidth, double.PositiveInfinity));
        var height = OverlayWindow.BaselineHeight - Top - Bottom;
        var first = (int)((height - main.DesiredSize.Height) / (CompHeight + Gap));
        foreach (var comp in list.Take(first)) main.Children.Add(CompRow(comp));
        foreach (var more in list.Skip(first).Chunk((int)(height / (CompHeight + Gap))))
        {
            var column = AddColumn();
            foreach (var comp in more) column.Children.Add(CompRow(comp));
        }
    }

    FrameworkElement CompRow(Comp comp)
    {
        var grade = new Cut(0, 7) { Width = 28, Background = Look.Gold, Child = Look.Figure(comp.Grade, 20, Look.OnBright).Centered() };
        var picture = Art.Slice(comp.CoreCards.FirstOrDefault()?.Id, 42, CompHeight, 7, 7);
        picture.Margin = new Thickness(-4.5, 0, 0, 0);
        var texts = new StackPanel
        {
            Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center,
            Children = { Look.Text(ShortName(comp), 14, weight: FontWeights.SemiBold), Look.Text(About(comp), 12.5, Look.Muted) },
        };
        var pin = Pins.Contains(comp) ? Look.Symbol(Look.Pin, 12, Look.Gold) : new();
        pin.Margin = new Thickness(0, 0, Pins.Contains(comp) ? 7 : 0, 0);
        DockPanel.SetDock(pin, Dock.Right);
        return Button(new Border { Height = CompHeight, Margin = new Thickness(0, Gap, 0, 0), Background = Look.Deep, Child = new DockPanel { Children = { grade, picture, pin, texts } } },
            () => openComp = comp.Id);
    }

    void FillComp(Comp comp)
    {
        var name = Look.Text(comp.Name, 14.5, weight: FontWeights.Bold);
        (name.TextWrapping, name.TextTrimming) = (TextWrapping.Wrap, TextTrimming.None);
        var back = new DockPanel { Children = { Look.Symbol(Look.Back, 12, Look.Gold), new StackPanel { Margin = new Thickness(7, 4, 18, 4), Children = { name, Look.Text($"Grade {comp.Grade}, {About(comp)}", 13) } } } };
        back.Margin = new Thickness(7, 0, 7, 0);
        main.Children.Add(Button(new Grid
        {
            Margin = new Thickness(0, 2, 0, 0), Background = Look.Raised, Children = { back, PinButton(Pins.Contains(comp), () => Pins.Toggle(comp)) },
        }, () => openComp = null));
        AddRows(main, new[] { new TierGroup("Core cards", comp.CoreCards), new TierGroup("Support cards", comp.SupportCards) }.Where(g => g.Cards.Count > 0));

        var column = AddColumn();
        foreach (var (heading, text) in new[] { ("How to play", comp.HowToPlay), ("When to commit", comp.WhenToCommit) })
        {
            if (text.Length == 0) continue;
            column.Children.Add(Heading(Look.Text(heading, 15.5, Look.OnBright, FontWeights.Bold), Look.Muted));
            column.Children.Add(Note(text));
        }
    }

    // Names often begin with the Tribe, as in "Mechs - Divine Shield", and the list has it on the line below.
    static string ShortName(Comp comp) =>
        comp.Tribe is { } tribe && comp.Name.StartsWith(tribe) && comp.Name.IndexOf(" - ") is > 0 and var dash ? comp.Name[(dash + 3)..] : comp.Name;

    // Such as "Pirate, easy".
    static string About(Comp comp) => $"{comp.Tribe ?? "No Tribe"}, {(comp.Difficulty <= 1 ? "easy" : comp.Difficulty == 2 ? "medium" : "hard")}";
}
