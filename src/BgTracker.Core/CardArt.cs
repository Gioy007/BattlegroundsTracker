namespace BgTracker;

/// <summary>Card pictures from HearthstoneJSON, cached.</summary>
public static class CardArt
{
    /// <summary>The picture cache, %LOCALAPPDATA%\BattlegroundsTracker\art.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "art");

    // By the name on screen: the Tier list's groups, then the Counters.
    // shortcut: a Tribe or Counter new to a patch shows without a picture until it is here, add it when one has only its name.
    static readonly Dictionary<string, string> Icons = new()
    {
        ["Aberration"] = "BG36_098", ["Beast"] = "BG34_322", ["Demon"] = "BG32_821", ["Dragon"] = "BG24_500", ["Elemental"] = "BG31_815", ["Mech"] = "BG33_809",
        ["Murloc"] = "BG26_354", ["Naga"] = "BG31_330", ["Pirate"] = "BG25_034", ["Quilboar"] = "BG33_885", ["Undead"] = "BG25_022",
        ["All"] = "TB_BaconShop_HP_033t", ["Neutral"] = "BG_LOE_077", ["Tavern spells"] = "BG28_827",
        ["Blood Gem"] = "BG20_GEM", ["Blood Gem Barrage"] = "BG34_689", ["Elemental extra stats"] = "BG31_815", ["Shop minions"] = "TB_BaconShopBob",
        ["Shop up to Tier 3"] = "BG35_152", ["Random shop minion"] = "TB_BaconShopBob", ["Whelps"] = "BG34_402", ["Beetles"] = "BG28_603t", ["Volumizers"] = "BG34_170",
        ["Automatons summoned"] = "BG_TTN_401", ["Eternal Knights died"] = "BG25_008", ["Fodder in next Refresh"] = "BG35_150", ["Deity"] = "BGFYM_000",
        ["Free Refreshes"] = "TB_BaconShop_8p_Reroll_Button", ["Gold next turn"] = "BG28_810",
    };

    /// <summary>The card whose picture stands for a Tier list group or a Counter, by its name on screen; null when none does.</summary>
    public static string? Icon(string name) =>
        // "Shop Beasts" and "Beasts" are the Beast's.
        Icons.GetValueOrDefault(name) ?? Icons.GetValueOrDefault(name.Replace("Shop ", "").TrimEnd('s'));

    /// <summary>The picture of a card or hero, without its frame.</summary>
    public static string Portrait(string cardId) => $"256x/{cardId}.jpg";

    /// <summary>The whole card as the Battlegrounds shop shows it.</summary>
    public static string Whole(Card card, bool golden) => $"bgs/latest/enUS/256x/{card.Id}{(golden ? "_triple" : "")}.png";

    /// <summary>The file of a picture, from the cache or downloaded now; null when it can't be had.</summary>
    /// <param name="picture">What <see cref="Portrait"/> or <see cref="Whole"/> gives.</param>
    public static string? Load(string picture, string cacheDir, HttpClient http) =>
        // A whole card shows stats and text, which Blizzard changes; a portrait stays as it is.
        CachedFile.Get($"https://art.hearthstonejson.com/v1/{picture}", Path.Combine(cacheDir, picture.Replace('/', '_')),
            picture.StartsWith("bgs/") ? TimeSpan.FromDays(1) : TimeSpan.MaxValue, http);
}
