using System.Text.Json;
using System.Text.Json.Serialization;

namespace BgTracker;

/// <summary>A card from HearthstoneJSON's cards.json.</summary>
public sealed class Card
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";

    /// <summary>The Tier the card belongs to; 0 for cards outside the shop.</summary>
    [JsonPropertyName("techLevel")] public int Tier { get; init; }

    /// <summary>All the card's Tribes; empty for neutral minions.</summary>
    [JsonPropertyName("races")] public IReadOnlyList<string> Tribes { get; init; } = [];

    public int Attack { get; init; }
    public int Health { get; init; }

    /// <summary>What a Tavern spell costs; 0 for minions, which all cost the same.</summary>
    public int Cost { get; init; }

    /// <summary>
    /// The keywords the card is about, of those in <see cref="BgTracker.Keywords.All"/>, and whether it has each one or only interacts with it,
    /// as Brann Bronzebeard does with Battlecry.
    /// </summary>
    [JsonIgnore] public IReadOnlyDictionary<string, bool> Keywords => keywords ??= BgTracker.Keywords.Of(this);
    IReadOnlyDictionary<string, bool>? keywords;

    /// <summary>A minion the shop can offer; Golden versions are not in the pool.</summary>
    [JsonPropertyName("isBattlegroundsPoolMinion")] public bool IsPoolMinion { get; init; }

    /// <summary>A Tavern spell the shop can offer.</summary>
    [JsonPropertyName("isBattlegroundsPoolSpell")] public bool IsPoolSpell { get; init; }

    /// <summary>Only in Duos Games.</summary>
    [JsonPropertyName("isBattlegroundsDuosExclusive")] public bool IsDuosOnly { get; init; }

    /// <summary>The card's Golden version; null if it has none.</summary>
    public Card? Golden { get; internal set; }

    [JsonInclude] internal string Text { get; init; } = "";
    [JsonInclude] internal string[] Mechanics { get; init; } = [];
    [JsonInclude] internal string[] ReferencedTags { get; init; } = [];
    [JsonInclude] internal int DbfId { get; init; }
    [JsonInclude, JsonPropertyName("battlegroundsSkinParentId")] internal int SkinOfDbfId { get; init; } // the hero that a skin is of; 0 for any other card
    [JsonInclude, JsonPropertyName("battlegroundsPremiumDbfId")] internal int GoldenDbfId { get; init; }
}

/// <summary>Card data from HearthstoneJSON's enUS cards.json.</summary>
public sealed partial class Cards
{
    /// <summary>The card data cache, %LOCALAPPDATA%\BattlegroundsTracker\cards.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "cards");

    /// <summary>No card data: every card shows as its card ID.</summary>
    public static readonly Cards None = new([]);

    readonly Dictionary<string, Card> byId;
    readonly Dictionary<int, Card> byDbfId;

    Cards(Card[] cards)
    {
        byId = cards.ToDictionary(c => c.Id);
        byDbfId = cards.ToDictionary(c => c.DbfId);
        foreach (var card in cards) card.Golden = byDbfId.GetValueOrDefault(card.GoldenDbfId);
    }

    public static Cards Parse(Stream json)
    {
        try { return new(JsonSerializer.Deserialize<Card[]>(json, JsonSerializerOptions.Web) ?? []); }
        catch (ArgumentException e) { throw new JsonException("Two cards share an ID.", e); }
    }

    /// <summary>Where the cards.json is cached.</summary>
    public static string CachePath(string cacheDir) => Path.Combine(cacheDir, "latest.json");

    /// <summary>
    /// The latest card data: from the cache when HearthstoneJSON has nothing newer or can't be reached, else downloaded and cached; None when there is none.
    /// Not the data of the log's build: Blizzard changes cards on its servers too, and the client's build stays the same.
    /// </summary>
    public static Cards Load(string cacheDir, HttpClient http)
    {
        // Parsed before it is cached, so a broken download is never kept.
        if (CachedFile.Get("https://api.hearthstonejson.com/v1/latest/enUS/cards.json", CachePath(cacheDir), TimeSpan.Zero, http, json => Parse(new MemoryStream(json))) is not { } path)
            return None;
        try
        {
            using var cached = File.OpenRead(path);
            return Parse(cached);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return None; }
        catch (JsonException)
        {
            // Damaged on disk: gone, so that the next load downloads it whole.
            try { File.Delete(path); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return None;
        }
    }

    public Card? this[string id] => byId.GetValueOrDefault(id);

    // By the game's own number for the card.
    internal Card? ByDbfId(int id) => byDbfId.GetValueOrDefault(id);

    internal IEnumerable<Card> All => byId.Values;

    /// <summary>The card's English name, or its card ID when the card data doesn't know it.</summary>
    public string Name(string id) => this[id]?.Name ?? id;
}
