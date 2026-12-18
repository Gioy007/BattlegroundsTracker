namespace BgTracker;

/// <summary>Cards of one Tier list group: the minions of a Tribe, the neutral minions, or the Tavern spells.</summary>
public sealed record TierGroup(string Name, IReadOnlyList<Card> Cards);

public sealed partial class Tracker
{
    /// <summary>
    /// What the shop can offer at a Tier in the current Game: pool minions grouped by Tribe, a dual-tribe minion under each,
    /// then neutral minions, then Tavern spells. Only the Lobby tribes once known, every Tribe until then;
    /// Duos-only cards only in Duos. Empty outside a Game.
    /// </summary>
    public IReadOnlyList<TierGroup> TierList(int tier)
    {
        if (Game is not { } game) return [];
        // Minions of every Tribe ("ALL") are in every lobby.
        bool InLobby(string tribe) => tribe == "ALL" || game.LobbyTribes is null || game.LobbyTribes.Contains(tribe);
        var cards = Cards.All.Where(c => c.Tier == tier && (!c.IsDuosOnly || game.Mode == Mode.Duos)).OrderBy(c => c.Name).ToList();
        return [.. cards.Where(c => c.IsPoolMinion)
            .SelectMany(c => c.Tribes.Count == 0 ? new[] { "Neutral" } : c.Tribes.Where(InLobby).Select(TribeName), (card, group) => (card, group))
            .GroupBy(m => m.group, m => m.card)
            .OrderBy(g => g.Key == "Neutral").ThenBy(g => g.Key)
            .Select(g => new TierGroup(g.Key, [.. g]))
            .Append(new TierGroup("Tavern spells", [.. cards.Where(c => c.IsPoolSpell)]))
            .Where(g => g.Cards.Count > 0)];
    }

    static string TribeName(string tribe) => tribe == "MECHANICAL" ? "Mech" : tribe[..1] + tribe[1..].ToLowerInvariant();
}
