using System.Globalization;

namespace BgTracker;

/// <summary>Places in words, such as 1st.</summary>
public static class Ordinal
{
    public static string Of(int place) => place.ToString(CultureInfo.InvariantCulture) + place switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
}

// The shop: the minions and Tavern spells that the client shows under Bob's dummy player in a recruit turn.
public sealed partial class Tracker
{
    readonly HashSet<Entity> shopCards = [];

    // Called as the client changes a card, or its zone, place or controller. The dummy player stands in for the opponents in a Combat, so nothing counts then.
    void SeeShopCard(Entity card)
    {
        if (Game is null or { InCombat: true }) return;
        var offered = card.Tag("CARDTYPE") is "MINION" or "BATTLEGROUND_SPELL" && card.ZoneOnScreen == "PLAY" && card.PositionOnScreen > 0
            && card.ControllerOnScreen == Player(dummy: true)?.Int("PLAYER_ID");
        if (offered) shopCards.Add(card);
        else if (!shopCards.Remove(card)) return;
        Game.Shop = [.. shopCards.OrderBy(c => c.PositionOnScreen).Select(c => c.CardOnScreen)];
    }

    readonly HashSet<Entity> heldCards = [];

    // Called like SeeShopCard. A Combat's copies come and go under our player too, so your cards are taken again as it ends.
    void SeeHeldCard(Entity card)
    {
        var held = card.Tag("CARDTYPE") is "MINION" or "BATTLEGROUND_SPELL" && card.ZoneOnScreen is "PLAY" or "HAND"
            && card.ControllerOnScreen == Player(dummy: false)?.Int("PLAYER_ID");
        if (held) heldCards.Add(card);
        else if (!heldCards.Remove(card)) return;
        UpdateHeld();
    }

    void UpdateHeld()
    {
        if (Game is { InCombat: false }) Game.Held = [.. heldCards.Select(c => c.CardOnScreen)];
    }

    void EmptyShop()
    {
        shopCards.Clear();
        Game?.Shop = [];
    }
}
