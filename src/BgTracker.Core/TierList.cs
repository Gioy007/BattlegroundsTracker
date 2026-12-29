namespace BgTracker;

/// <summary>Cards of one Tier list group: those of a Tribe, the neutral minions or the Tavern spells, or those of a Tier.</summary>
public sealed record TierGroup(string Name, IReadOnlyList<Card> Cards)
{
    /// <summary>Whether it is a Tribe's, which can be pinned.</summary>
    public bool IsTribe => Cards.Any(c => c.Tribes.Any(t => Tribes.DisplayName(t) == Name));
}

public sealed partial class Cards
{
    /// <summary>The Tier list's group of Tavern spells.</summary>
    public const string TavernSpells = "Tavern spells";

    /// <summary>
    /// What the shop can offer in a Game, with the picked filters; null for any. A Tier alone is grouped by Tribe, a dual-tribe minion under each,
    /// then neutral minions, then Tavern spells. Without a Tier the cards are grouped by Tier. Only the Lobby tribes once known,
    /// every Tribe until then and without a Game; Duos-only cards everywhere but in Solo.
    /// </summary>
    /// <param name="group">One of <see cref="TierListGroups"/>.</param>
    /// <param name="keyword">One of <see cref="Keywords.All"/>.</param>
    public IReadOnlyList<TierGroup> TierList(Game? game, int? tier = null, string? group = null, string? keyword = null)
    {
        var cards = Offered(game).Where(m => (tier is null || m.Card.Tier == tier) && (group is null || m.Group == group)
            && (keyword is null || m.Card.Keywords.ContainsKey(keyword))).ToList();
        return tier is null
            ? [.. cards.Select(m => m.Card).Distinct().GroupBy(c => c.Tier).OrderBy(g => g.Key).Select(g => new TierGroup($"Tier {g.Key}", [.. g]))]
            : [.. cards.GroupBy(m => m.Group, m => m.Card).OrderBy(g => Order(g.Key)).Select(g => new TierGroup(g.Key, [.. g]))];
    }

    /// <summary>The Tribes a Game's shop can offer, then Neutral and Tavern spells, as the Tier list names them.</summary>
    public IReadOnlyList<string> TierListGroups(Game? game) => [.. Offered(game).Select(m => m.Group).Distinct().OrderBy(Order)];

    /// <summary>Whether one of <see cref="TierListGroups"/> is a Tribe, which can be pinned.</summary>
    public static bool IsTribe(string group) => group is not (TavernSpells or Tribes.Neutral);

    // Every card the shop can offer, by name, once for each group it belongs to.
    IEnumerable<(Card Card, string Group)> Offered(Game? game)
    {
        bool InLobby(string tribe) => tribe == Tribes.All || game?.LobbyTribes is not { } lobby || lobby.Contains(tribe);
        return All.Where(c => (c.IsPoolMinion || c.IsPoolSpell) && (!c.IsDuosOnly || game?.Mode != Mode.Solo)).OrderBy(c => c.Name)
            .SelectMany(c => c.IsPoolSpell ? [TavernSpells] : c.Tribes.Count == 0 ? [Tribes.Neutral] : c.Tribes.Where(InLobby).Select(Tribes.DisplayName),
                (card, group) => (card, group));
    }

    static (int, string) Order(string group) => (group switch { TavernSpells => 2, Tribes.Neutral => 1, _ => 0 }, group);
}
