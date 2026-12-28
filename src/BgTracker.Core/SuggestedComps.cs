namespace BgTracker;

/// <summary>A Suggested Comp, or a pinned one, as one line of its cards, and whether you have each of them on your board or in your hand.</summary>
public sealed record SuggestedComp(Comp Comp, bool Pinned, IReadOnlyList<(Card Card, bool Held)> Line);

partial class Comps
{
    /// <summary>
    /// The Suggested Comps of a Game, the closest to your cards first, each with two of your cards or more, one of them a Core card.
    /// The pinned Comps come before them, whatever cards you have, and there are at most three in all.
    /// Their lines have room for seven cards: the Core cards, then the Support cards, those you have before the others.
    /// </summary>
    public IReadOnlyList<SuggestedComp> Suggested(Game game, Pins pins)
    {
        bool Held(Card card) => game.Held.Contains(card.Id) || card.Golden is { } golden && game.Held.Contains(golden.Id);
        var close = For(game).Select(c => (Comp: c, Core: c.CoreCards.Count(Held), Support: c.SupportCards.Count(Held)))
            .Where(c => c.Core > 0 && c.Core + c.Support > 1)
            .OrderByDescending(c => 2 * c.Core + c.Support) // those as close stay in order, the best Grade first
            .Select(c => c.Comp).Where(c => !pins.Contains(c));
        return [.. pins.Comps.Concat(close).Take(3)
            .Select(c => new SuggestedComp(c, pins.Contains(c), [.. c.CoreCards.Concat(c.SupportCards.OrderByDescending(Held)).Take(7).Select(card => (card, Held(card)))]))];
    }
}

/// <summary>Which of the Suggested Comps lies in front of the others: they take turns, unless one is pinned. Used on one thread only.</summary>
public sealed class CompsInTurn
{
    static readonly TimeSpan Turn = TimeSpan.FromSeconds(6);

    IReadOnlyList<int> comps = []; // by their own numbers, the closest to your cards first
    int? pinned;
    TimeSpan waited;

    /// <summary>The number of the Comp in front; null without any.</summary>
    public int? Front { get; private set; }

    /// <summary>Takes the Comps when they change: the one in front stays if it is still among them, and else the first comes to the front.</summary>
    /// <param name="pinned">The last one pinned, which comes to the front when it is new.</param>
    public void Follow(IReadOnlyList<int> comps, int? pinned = null)
    {
        this.comps = comps;
        if (pinned is not null && pinned != this.pinned) Bring(pinned);
        else if (Front is not { } front || !comps.Contains(front)) Bring(comps.Count > 0 ? comps[0] : null);
        this.pinned = pinned;
    }

    /// <summary>Brings a Comp to the front, for a whole turn.</summary>
    public void Bring(int? comp) => (Front, waited) = (comp, TimeSpan.Zero);

    /// <summary>Lets time pass; true when that brought the next Comp to the front.</summary>
    public bool Wait(TimeSpan time)
    {
        if (comps.Count < 2 || pinned is not null || (waited += time) < Turn) return false;
        Bring(comps[(comps.Index().First(c => c.Item == Front).Index + 1) % comps.Count]);
        return true;
    }
}
