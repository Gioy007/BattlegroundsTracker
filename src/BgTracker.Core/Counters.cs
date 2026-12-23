namespace BgTracker;

/// <summary>A value that your cards build up over a Game, such as the bonus of your Tavern spells, as the overlay writes it.</summary>
public sealed record Counter(string Name, string Value);

// Counters: the values the game keeps in tags on our player and on the Refresh button, as the client shows them.
public sealed partial class Tracker
{
    const string RefreshButton = "TB_BaconShop_8p_Reroll_Button";

    readonly Dictionary<string, int> counterTags = [];
    bool combatOnScreen;

    static bool IsCounterTag(string tag) => tag is "BACON_BLOODGEMBUFFATKVALUE" or "BACON_BLOODGEMBUFFHEALTHVALUE"
        or "TAVERN_SPELL_ATTACK_INCREASE" or "TAVERN_SPELL_HEALTH_INCREASE" or "BACON_ELEMENTAL_BUFFATKVALUE" or "BACON_ELEMENTAL_BUFFHEALTHVALUE"
        or "BACON_OLD_GOD_ATTACK" or "BACON_OLD_GOD_HEALTH" or "BACON_FREE_REFRESH_COUNT" or "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN";

    void SeeCounterTag(int id, string tag, string value)
    {
        var us = Player(dummy: false);
        if (us is null || Get(id) != us && !(Get(id).CardId == RefreshButton && Get(id).Int("CONTROLLER") == us.Int("PLAYER_ID"))) return;
        counterTags[tag] = int.TryParse(value, out var number) ? number : 0;
        UpdateCounters();
    }

    // Only while the client shows a recruit turn: a Duos Combat swaps in the teammate's values and puts ours back at its end.
    void UpdateCounters()
    {
        if (combatOnScreen || Game is null) return;
        int Tag(string tag) => counterTags.GetValueOrDefault(tag);
        var counters = new List<Counter>();
        // The bonus of a buff on top of what its cards give without it.
        void AddBonus(string name, string attackTag, string healthTag, int basic = 0)
        {
            var (attack, health) = (Tag(attackTag), Tag(healthTag));
            if (attack != 0 || health != 0) counters.Add(new(name, $"+{basic + attack}/+{basic + health}"));
        }

        AddBonus("Blood Gem", "BACON_BLOODGEMBUFFATKVALUE", "BACON_BLOODGEMBUFFHEALTHVALUE", basic: 1);
        AddBonus("Tavern spells", "TAVERN_SPELL_ATTACK_INCREASE", "TAVERN_SPELL_HEALTH_INCREASE");
        // shortcut: no saved log has these two tags, whose names come from cinder; check them when an Elemental buff shows no counter.
        AddBonus("Elementals in the shop", "BACON_ELEMENTAL_BUFFATKVALUE", "BACON_ELEMENTAL_BUFFHEALTHVALUE");
        // Every player's Deity starts at 1/1 in a lobby that has one.
        if ((Tag("BACON_OLD_GOD_ATTACK"), Tag("BACON_OLD_GOD_HEALTH")) is var (attack, health) && (attack > 1 || health > 1)) counters.Add(new("Deity", $"{attack}/{health}"));
        if (Tag("BACON_FREE_REFRESH_COUNT") is > 0 and var refreshes) counters.Add(new("Free Refreshes", $"{refreshes}"));
        if (Tag("BACON_PLAYER_EXTRA_GOLD_NEXT_TURN") is > 0 and var gold) counters.Add(new("Gold next turn", $"+{gold}"));
        if (!counters.SequenceEqual(Game.Counters)) Game.Counters = counters;
    }
}
