namespace BgTracker;

/// <summary>The Pinned cards: card IDs, and Tribes as the Tier list names them. Used on one thread only.</summary>
public sealed class Pins
{
    readonly HashSet<string> pinned = [];
    Game? game;

    public event Action? Changed;

    public bool Contains(string what) => pinned.Contains(what);

    /// <summary>Pins a card or a Tribe, or takes its pin off.</summary>
    public void Toggle(string what)
    {
        if (!pinned.Remove(what)) pinned.Add(what);
        Changed?.Invoke();
    }

    /// <summary>Takes the Game on screen; the pins last until it ends or another one starts.</summary>
    public void Follow(Game? game)
    {
        if (this.game == game) return;
        this.game = game;
        pinned.Clear();
        Changed?.Invoke();
    }

    /// <summary>The places in the shop, 0 being the leftmost, of the cards to frame; none while a choice covers the shop or your teammate's is on screen.</summary>
    public IReadOnlyList<int> Framed(Game? game, Cards cards) => game is null or { Choosing: true } or { TeammateOnScreen: true } ? [] :
        [.. game.Shop.Index().Where(c => IsPinned(c.Item, cards)).Select(c => c.Index)];

    bool IsPinned(string id, Cards cards) => pinned.Any(p => p == id || cards[p]?.Golden?.Id == id)
        || cards[id]?.Tribes.Any(t => pinned.Contains(Tribes.DisplayName(t))) == true;
}
