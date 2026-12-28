namespace BgTracker;

/// <summary>A value that your cards build up over a Game, such as the bonus of your Tavern spells, as the overlay writes it.</summary>
public sealed record Counter(string Name, string Value);

// Counters: the values the game keeps in tags on our player and on the Refresh button, and in enchantments on our player, as the client shows them.
public sealed partial class Tracker
{
    const string RefreshButton = "TB_BaconShop_8p_Reroll_Button", FirstNumber = "TAG_SCRIPT_DATA_NUM_1", SecondNumber = "TAG_SCRIPT_DATA_NUM_2";

    // The enchantments, in the order they show. A bonus is an Attack and a Health, the others count something.
    // shortcut: no saved log has the shop bonus of a Tribe other than Elemental, nor the Blood Gem Barrage, Whelps, Beetles, Volumizers and Eternal Knights,
    // whose numbers are read like the others'; compare them with the game when one of these Counters shows.
    static readonly (string CardId, string Name, bool IsBonus)[] CounterEnchantments =
    [
        ("BG_ShopBuff", "Shop minions", true),
        ("BG35_152pe", "Shop up to Tier 3", true),
        ("BG34_854pe", "Random shop minion", true),
        ("BG34_689e2", "Blood Gem Barrage", true),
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
        ("BG31_808pe", "Beetles", true),
        ("BG34_170pe", "Volumizers", true),
        ("BG_TTN_401pe", "Automatons summoned", false),
        ("BG25_008pe", "Eternal Knights died", false),
        ("BG35_150pe", "Fodder in next Refresh", false),
    ];

    // What gives Gold at the start of your next turn: minions, by how much each gives, and Overconfidence if you win the Combat.
    // shortcut: in Duos your teammate's Plunder Pal gives you Gold too, but the log has their board only in a Combat; add it if memory is read for it.
    static readonly Dictionary<string, int> GoldMinions = new() { ["BG26_147"] = 1, ["BG26_147_G"] = 2, ["BGDUO_118"] = 1, ["BGDUO_118_G"] = 2 };
    const string MagnetizedAccordotron = "BG26_147e", Overconfidence = "BG28_884e";

    static readonly HashSet<string> CounterCards = [.. CounterEnchantments.Select(e => e.CardId), .. GoldMinions.Keys, MagnetizedAccordotron, Overconfidence];

    readonly Dictionary<string, int> counterTags = [];
    bool combatOnScreen;

    // The values behind our Counters, by tag, or by card ID and tag. In a Combat they only grow: see Grow.
    readonly Dictionary<string, int> lasting = [];

    // Our Duos teammate's, as the client gives them to our Player while their board fights, and as they were before their latest change.
    Dictionary<string, int> teammates = [], teammatesBefore = [];
    DateTime teammatesChanged;

    // The Counters of what your next turn gives, which stay as they stood in the recruit turn: the Combat can still change it.
    readonly List<Counter> nextTurn = [];

    static bool IsCounterTag(string tag) => tag is "BACON_BLOODGEMBUFFATKVALUE" or "BACON_BLOODGEMBUFFHEALTHVALUE"
        or "TAVERN_SPELL_ATTACK_INCREASE" or "TAVERN_SPELL_HEALTH_INCREASE" or "BACON_ELEMENTAL_BUFFATKVALUE" or "BACON_ELEMENTAL_BUFFHEALTHVALUE"
        or "BACON_OLD_GOD_ATTACK" or "BACON_OLD_GOD_HEALTH" or "BACON_FREE_REFRESH_COUNT" or "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN";

    void SeeCounterTag(int id, string tag, string value)
    {
        var us = Player(dummy: false);
        if (us is null || Get(id) != us && !(Get(id).CardId == RefreshButton && Get(id).Int("CONTROLLER") == us.Int("PLAYER_ID"))) return;
        counterTags[tag] = int.TryParse(value, out var number) ? number : 0;
        if (Game is { TeammateOnScreen: true }) SetTeammates(tag, number);
        else if (combatOnScreen) Grow(tag, number, us.Int(tag));
        else UpdateCounters();
    }

    // A card that comes into play or leaves it can change a Counter too, also one that others are attached to.
    void SeeCounterCard(int id, string tag, string value)
    {
        if (tag is not (FirstNumber or SecondNumber or "ZONE") || !entities.TryGetValue(id, out var card)) return;
        var number = int.TryParse(value, out var parsed) ? parsed : 0;
        if (tag == "ZONE") card.ZoneOnScreen = value;
        else if (tag == FirstNumber) card.NumbersOnScreen.First = number;
        else card.NumbersOnScreen.Second = number;
        if (!combatOnScreen && (tag == "ZONE" || CounterCards.Contains(card.CardId))) UpdateCounters();
        if (!combatOnScreen || !CounterCards.Contains(card.CardId) || Player(dummy: false) is not { } us || entities.GetValueOrDefault(card.Int("ATTACHED")) != us) return;
        Entity? InPlay(Func<Entity, string> zone) => entities.Values.LastOrDefault(e => e.CardId == card.CardId && zone(e) == "PLAY" && e.Tag("ATTACHED") == card.Tag("ATTACHED"));
        if (Game is { TeammateOnScreen: true })
        {
            var (first, second) = InPlay(e => e.ZoneOnScreen)?.NumbersOnScreen ?? default;
            SetTeammates(card.CardId + FirstNumber, first);
            SetTeammates(card.CardId + SecondNumber, second);
        }
        else if (tag != "ZONE") Grow(card.CardId + tag, number, InPlay(e => e.Tag("ZONE"))?.Int(tag) ?? 0);
    }

    // The client puts a hero on our side: ours, or our teammate's, whose values it then gives to our Player.
    void SeeBoardOwner(bool teammate)
    {
        if (Game is null || teammate == Game.TeammateOnScreen) return;
        // Their values go in the very instant that their board leaves: they still have them.
        // shortcut: a bonus of theirs that ends with the Combat after their board has left stays until it enters again, read their values from
        // memory when a teammate's Counter is seen to be too high.
        if (teammate) teammates = [];
        else if (teammatesChanged == now) teammates = teammatesBefore;
        Game.TeammateOnScreen = teammate;
        ShowTeammates();
    }

    void SetTeammates(string key, int value)
    {
        if (teammatesChanged != now) (teammatesBefore, teammatesChanged) = (new(teammates), now);
        teammates[key] = value;
        ShowTeammates();
    }

    void ShowTeammates()
    {
        var counters = Bonuses(teammates);
        if (Game?.TeammateCounters?.SequenceEqual(counters) != true) Game!.TeammateCounters = counters;
    }

    /// <summary>A player's Deity as "8/5"; null while it is at its starting size, 1/1, and in a lobby without one.</summary>
    static string? Deity(int attack, int health) => attack > 1 || health > 1 ? $"{attack}/{health}" : null;

    // What the client shows in a recruit turn. A Combat only lets the bonuses grow: in Duos the client puts our teammate's values on us in it.
    void UpdateCounters()
    {
        if (combatOnScreen || Game is null || Player(dummy: false) is not { } us) return;
        lasting.Clear();
        foreach (var (tag, value) in counterTags) lasting[tag] = value;
        var inPlay = entities.Values.Where(e => CounterCards.Contains(e.CardId) && e.ZoneOnScreen == "PLAY").ToLookup(e => e.CardId);
        IEnumerable<Entity> OnUs(string cardId) => inPlay[cardId].Where(e => entities.GetValueOrDefault(e.Int("ATTACHED")) == us);
        foreach (var (cardId, _, _) in CounterEnchantments)
            if (OnUs(cardId).LastOrDefault() is { } enchantment)
                (lasting[cardId + FirstNumber], lasting[cardId + SecondNumber]) = enchantment.NumbersOnScreen;

        nextTurn.Clear();
        if (counterTags.GetValueOrDefault("BACON_FREE_REFRESH_COUNT") is > 0 and var refreshes) nextTurn.Add(new("Free Refreshes", $"{refreshes}"));
        bool OnOurBoard(Entity? minion) => minion?.ZoneOnScreen == "PLAY" && minion.Int("CONTROLLER") == us.Int("PLAYER_ID");
        var gold = counterTags.GetValueOrDefault("BACON_PLAYER_EXTRA_GOLD_NEXT_TURN") + GoldMinions.Sum(minion => minion.Value * inPlay[minion.Key].Count(OnOurBoard))
            + inPlay[MagnetizedAccordotron].Where(e => OnOurBoard(entities.GetValueOrDefault(e.Int("ATTACHED")))).Sum(e => e.NumbersOnScreen.First);
        var goldIfWon = gold + 3 * OnUs(Overconfidence).Count();
        if (goldIfWon > 0) nextTurn.Add(new("Gold next turn", goldIfWon == gold ? $"+{gold}" : $"+{gold} to +{goldIfWon}"));
        ShowCounters();
    }

    // The client shows a value of ours in a Combat. Only what lasts counts, so never more than the log's own latest value: GameState has the
    // whole Combat about a second into it. A value that falls is a minion that died, or our board that gives way to our teammate's.
    void Grow(string key, int onScreen, int inLog)
    {
        var value = Math.Min(onScreen, inLog);
        if (value <= lasting.GetValueOrDefault(key)) return;
        lasting[key] = value;
        ShowCounters();
    }

    void ShowCounters()
    {
        List<Counter> counters = [.. Bonuses(lasting), .. nextTurn];
        if (Game?.Counters.SequenceEqual(counters) == false) Game.Counters = counters;
    }

    // The Counters that a player's values make, by tag, or by card ID and tag.
    static List<Counter> Bonuses(Dictionary<string, int> values)
    {
        int Value(string key) => values.GetValueOrDefault(key);
        var counters = new List<Counter>();
        // The bonus of a buff on top of what its cards give without it.
        void AddBonus(string name, int attack, int health, int basic = 0)
        {
            if (attack != 0 || health != 0) counters.Add(new(name, $"+{basic + attack}/+{basic + health}"));
        }

        AddBonus("Blood Gem", Value("BACON_BLOODGEMBUFFATKVALUE"), Value("BACON_BLOODGEMBUFFHEALTHVALUE"), basic: 1);
        AddBonus("Tavern spells", Value("TAVERN_SPELL_ATTACK_INCREASE"), Value("TAVERN_SPELL_HEALTH_INCREASE"));
        // shortcut: no saved log has these two tags, whose names come from cinder; check them when Elementals that give more show no Counter.
        AddBonus("Elemental extra stats", Value("BACON_ELEMENTAL_BUFFATKVALUE"), Value("BACON_ELEMENTAL_BUFFHEALTHVALUE"));
        foreach (var (cardId, name, isBonus) in CounterEnchantments)
        {
            if (isBonus) AddBonus(name, Value(cardId + FirstNumber), Value(cardId + SecondNumber));
            else if (Value(cardId + FirstNumber) is > 0 and var count) counters.Add(new(name, $"{count}"));
        }
        if (Deity(Value("BACON_OLD_GOD_ATTACK"), Value("BACON_OLD_GOD_HEALTH")) is { } deity) counters.Add(new("Deity", deity));
        return counters;
    }
}
