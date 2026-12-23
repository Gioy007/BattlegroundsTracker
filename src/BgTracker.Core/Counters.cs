namespace BgTracker;

/// <summary>A value that your cards build up over a Game, such as the bonus of your Tavern spells, as the overlay writes it.</summary>
public sealed record Counter(string Name, string Value);

// Counters: the values the game keeps in tags on our player and on the Refresh button, and in enchantments on our player, as the client shows them.
public sealed partial class Tracker
{
    const string RefreshButton = "TB_BaconShop_8p_Reroll_Button";

    // The enchantments, in the order they show. A bonus is an Attack and a Health, the others count something.
    // shortcut: no saved log has the shop bonus of a Tribe other than Elemental, nor the Whelps, Volumizers and Eternal Knights, whose numbers
    // are read as their card texts say; compare them with the game when one of these Counters shows.
    static readonly (string CardId, string Name, bool IsBonus)[] CounterEnchantments =
    [
        ("BG_ShopBuff", "Shop minions", true),
        ("BG35_152pe", "Shop up to Tier 3", true),
        ("BG34_854pe", "Random shop minion", true),
        ("BG_ShopBuff_Beast", "Shop Beasts", true),
        ("BG_ShopBuff_Demon", "Shop Demons", true),
        ("BG_ShopBuff_Dragon", "Shop Dragons", true),
        ("BG_ShopBuff_Elemental", "Shop Elementals", true),
        ("BG_ShopBuff_Mech", "Shop Mechs", true),
        ("BG_ShopBuff_Murloc", "Shop Murlocs", true),
        ("BG_ShopBuff_Naga", "Shop Naga", true),
        ("BG_ShopBuff_Pirate", "Shop Pirates", true),
        ("BG_ShopBuff_Quilboar", "Shop Quilboar", true),
        ("BG_ShopBuff_Undead", "Shop Undead", true),
        ("BG34_Giant_362pe", "Beasts", true),
        ("BG25_011pe", "Undead", true),
        ("BG34_402pe", "Whelps", true),
        ("BG34_170pe", "Volumizers", true),
        ("BG_TTN_401pe", "Automatons summoned", false),
        ("BG25_008pe", "Eternal Knights died", false),
        ("BG35_150pe", "Fodder in next Refresh", false),
    ];

    readonly Dictionary<string, int> counterTags = [];
    bool combatOnScreen;

    static bool IsCounterTag(string tag) => tag is "BACON_BLOODGEMBUFFATKVALUE" or "BACON_BLOODGEMBUFFHEALTHVALUE"
        or "TAVERN_SPELL_ATTACK_INCREASE" or "TAVERN_SPELL_HEALTH_INCREASE"
        or "BACON_OLD_GOD_ATTACK" or "BACON_OLD_GOD_HEALTH" or "BACON_FREE_REFRESH_COUNT" or "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN";

    void SeeCounterTag(int id, string tag, string value)
    {
        var us = Player(dummy: false);
        if (us is null || Get(id) != us && !(Get(id).CardId == RefreshButton && Get(id).Int("CONTROLLER") == us.Int("PLAYER_ID"))) return;
        counterTags[tag] = int.TryParse(value, out var number) ? number : 0;
        UpdateCounters();
    }

    void SeeCounterEnchantment(int id, string tag, string value)
    {
        if (tag is not ("TAG_SCRIPT_DATA_NUM_1" or "TAG_SCRIPT_DATA_NUM_2") || !entities.TryGetValue(id, out var enchantment)
            || !CounterEnchantments.Any(e => e.CardId == enchantment.CardId)) return;
        var number = int.TryParse(value, out var parsed) ? parsed : 0;
        if (tag == "TAG_SCRIPT_DATA_NUM_1") enchantment.NumbersOnScreen.First = number;
        else enchantment.NumbersOnScreen.Second = number;
        UpdateCounters();
    }

    /// <summary>A player's Deity as "8/5"; null while it is at its starting size, 1/1, and in a lobby without one.</summary>
    static string? Deity(int attack, int health) => attack > 1 || health > 1 ? $"{attack}/{health}" : null;

    // Only while the client shows a recruit turn: a Duos Combat swaps in the teammate's values and puts ours back at its end.
    void UpdateCounters()
    {
        if (combatOnScreen || Game is null) return;
        int Tag(string tag) => counterTags.GetValueOrDefault(tag);
        var counters = new List<Counter>();
        // The bonus of a buff on top of what its cards give without it.
        void AddBonus(string name, int attack, int health, int basic = 0)
        {
            if (attack != 0 || health != 0) counters.Add(new(name, $"+{basic + attack}/+{basic + health}"));
        }

        AddBonus("Blood Gem", Tag("BACON_BLOODGEMBUFFATKVALUE"), Tag("BACON_BLOODGEMBUFFHEALTHVALUE"), basic: 1);
        AddBonus("Tavern spells", Tag("TAVERN_SPELL_ATTACK_INCREASE"), Tag("TAVERN_SPELL_HEALTH_INCREASE"));
        var us = Player(dummy: false);
        var ours = entities.Values.Where(e => e.Tag("CARDTYPE") == "ENCHANTMENT" && e.Tag("ZONE") == "PLAY" && us is not null && entities.GetValueOrDefault(e.Int("ATTACHED")) == us)
            .ToLookup(e => e.CardId, e => e.NumbersOnScreen);
        foreach (var (cardId, name, isBonus) in CounterEnchantments)
        {
            var (first, second) = ours[cardId].LastOrDefault();
            if (isBonus) AddBonus(name, first, second);
            else if (first > 0) counters.Add(new(name, $"{first}"));
        }
        if (Deity(Tag("BACON_OLD_GOD_ATTACK"), Tag("BACON_OLD_GOD_HEALTH")) is { } deity) counters.Add(new("Deity", deity));
        if (Tag("BACON_FREE_REFRESH_COUNT") is > 0 and var refreshes) counters.Add(new("Free Refreshes", $"{refreshes}"));
        if (Tag("BACON_PLAYER_EXTRA_GOLD_NEXT_TURN") is > 0 and var gold) counters.Add(new("Gold next turn", $"+{gold}"));
        if (!counters.SequenceEqual(Game.Counters)) Game.Counters = counters;
    }
}
