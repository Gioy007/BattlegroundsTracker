using System.Globalization;

namespace BgTracker;

/// <summary>What the overlay says when the shop offers cards you pinned.</summary>
public static class ShopPins
{
    /// <summary>The pinned cards the shop offers now: their card IDs, and what they are and where, such as "Great Direwolf (2nd)".</summary>
    /// <param name="pinned">Card IDs, and Tribes as the Tier list names them.</param>
    public static IReadOnlyList<(string Id, string Text)> Offered(Game? game, Cards cards, IReadOnlySet<string> pinned) => [.. (game?.Shop ?? [])
        .Select((id, i) => (Id: id, Place: i + 1))
        .Where(c => pinned.Any(p => p == c.Id || cards[p]?.Golden?.Id == c.Id) || cards[c.Id]?.Tribes.Any(t => pinned.Contains(Tribes.DisplayName(t))) == true)
        .Select(c => (c.Id, $"{cards.Name(c.Id)} ({Ordinal.Of(c.Place)})"))];
}

/// <summary>Places in words, such as 1st.</summary>
public static class Ordinal
{
    public static string Of(int place) => place.ToString(CultureInfo.InvariantCulture) + place switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
}

// The shop: the minions and Tavern spells Bob's dummy player holds in play during a recruit turn.
public sealed partial class Tracker
{
    readonly HashSet<int> shopCards = [];

    // Called as a card's place, controller or type changes. Bob's dummy player stands in for the opponents in Combat, so nothing counts then.
    void SeeShopCard(int id)
    {
        if (!inGame || InCombat()) return;
        var card = Get(id);
        var offered = card.Tag("CARDTYPE") is "MINION" or "BATTLEGROUND_SPELL" && card.Tag("ZONE") == "PLAY" && card.Int("ZONE_POSITION") > 0
            && card.Int("CONTROLLER") == Player(dummy: true)?.Int("PLAYER_ID");
        if (offered) shopCards.Add(id);
        else if (!shopCards.Remove(id)) return;
        UpdateShop();
    }

    void EmptyShop()
    {
        shopCards.Clear();
        UpdateShop();
    }

    // Between Combats only: GameState has the next shop up to a minute before the client has shown the Combat.
    void UpdateShop()
    {
        if (recruitStart != null || shopCards.Count == 0) Game!.Shop = [.. shopCards.Select(Get).OrderBy(c => c.Int("ZONE_POSITION")).Select(c => c.CardId)];
    }
}
