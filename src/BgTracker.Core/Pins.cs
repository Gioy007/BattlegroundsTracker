namespace BgTracker;

/// <summary>The Pinned cards: card IDs, Tribes as the Tier list names them, Keywords, and Comps. Used on one thread only.</summary>
public sealed class Pins
{
    readonly HashSet<string> pinned = [];
    readonly List<Comp> comps = []; // told apart by their own number: a Comp is made anew each time the Comps are loaded
    Game? game;

    public event Action? Changed;

    public bool Contains(string what) => pinned.Contains(what);
    public bool Contains(Comp comp) => comps.Any(c => c.Id == comp.Id);

    /// <summary>The pinned Comps, the last one pinned first.</summary>
    public IReadOnlyList<Comp> Comps => [.. Enumerable.Reverse(comps)];

    /// <summary>Pins a card, a Tribe or a Keyword, or takes its pin off.</summary>
    public void Toggle(string what)
    {
        if (!pinned.Remove(what)) pinned.Add(what);
        Changed?.Invoke();
    }

    /// <summary>Pins a Comp, or takes its pin off.</summary>
    public void Toggle(Comp comp)
    {
        if (comps.RemoveAll(c => c.Id == comp.Id) == 0) comps.Add(comp);
        Changed?.Invoke();
    }

    /// <summary>Takes the Game on screen; the pins last until it ends or another one starts.</summary>
    public void Follow(Game? game)
    {
        if (this.game == game) return;
        this.game = game;
        pinned.Clear();
        comps.Clear();
        Changed?.Invoke();
    }

    /// <summary>
    /// The places in the shop, 0 being the leftmost, of the cards to mark; none while a choice covers the shop or your teammate's is on screen.
    /// The mark is a whole one but for a card that is there only as a Support card or because it interacts with a Keyword.
    /// </summary>
    public IReadOnlyList<(int Place, bool Whole)> Marked(Game? game, Cards cards)
    {
        if (game is null or { Choosing: true } or { TeammateOnScreen: true }) return [];
        var (core, support) = (CardIds(c => c.CoreCards), CardIds(c => c.SupportCards));
        bool? Whole(string id)
        {
            var keywords = cards[id]?.Keywords.Where(k => pinned.Contains(k.Key)).Select(k => k.Value).ToList() ?? [];
            return core.Contains(id) || IsPinned(id, cards) || keywords.Contains(true) ? true : support.Contains(id) || keywords.Count > 0 ? false : null;
        }
        return [.. game.Shop.Index().Select(c => (c.Index, Whole: Whole(c.Item))).Where(c => c.Whole is not null).Select(c => (c.Index, c.Whole!.Value))];
    }

    // Those of the pinned Comps' cards, with their Golden versions.
    HashSet<string> CardIds(Func<Comp, IReadOnlyList<Card>> which) =>
        [.. comps.SelectMany(which).SelectMany(c => c.Golden is { } golden ? [c.Id, golden.Id] : new[] { c.Id })];

    bool IsPinned(string id, Cards cards) => pinned.Any(p => p == id || cards[p]?.Golden?.Id == id)
        || cards[id]?.Tribes.Any(t => pinned.Contains(Tribes.DisplayName(t))) == true;
}
