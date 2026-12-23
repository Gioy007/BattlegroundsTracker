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

    /// <summary>The keywords the card carries or its text is about, of those in <see cref="BgTracker.Keywords.All"/>.</summary>
    public IEnumerable<string> Keywords => Mechanics.Concat(ReferencedTags).Select(t => BgTracker.Keywords.ByTag.GetValueOrDefault(t)).OfType<string>();

    /// <summary>A minion the shop can offer; Golden versions are not in the pool.</summary>
    [JsonPropertyName("isBattlegroundsPoolMinion")] public bool IsPoolMinion { get; init; }

    /// <summary>A Tavern spell the shop can offer.</summary>
    [JsonPropertyName("isBattlegroundsPoolSpell")] public bool IsPoolSpell { get; init; }

    /// <summary>Only in Duos Games.</summary>
    [JsonPropertyName("isBattlegroundsDuosExclusive")] public bool IsDuosOnly { get; init; }

    /// <summary>The card's Golden version; null if it has none.</summary>
    public Card? Golden { get; internal set; }

    [JsonInclude] internal string[] Mechanics { get; init; } = [];
    [JsonInclude] internal string[] ReferencedTags { get; init; } = [];
    [JsonInclude] internal int DbfId { get; init; }
    [JsonInclude, JsonPropertyName("battlegroundsPremiumDbfId")] internal int GoldenDbfId { get; init; }
}

/// <summary>Card data for one game build, from HearthstoneJSON's enUS cards.json.</summary>
public sealed partial class Cards
{
    /// <summary>The card data cache, one file per game build in %LOCALAPPDATA%\BattlegroundsTracker\cards.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "cards");

    /// <summary>No card data: every card shows as its card ID.</summary>
    public static readonly Cards None = new([]);

    readonly Dictionary<string, Card> byId;

    /// <summary>The game build this card data comes from; 0 when unknown.</summary>
    public int Build { get; private set; }

    Cards(Card[] cards)
    {
        byId = cards.ToDictionary(c => c.Id);
        var byDbfId = cards.ToDictionary(c => c.DbfId);
        foreach (var card in cards) card.Golden = byDbfId.GetValueOrDefault(card.GoldenDbfId);
    }

    public static Cards Parse(Stream json) => new(JsonSerializer.Deserialize<Card[]>(json, JsonSerializerOptions.Web)!);

    static Cards Parse(Stream json, int build)
    {
        var cards = Parse(json);
        cards.Build = build;
        return cards;
    }

    /// <summary>Where a build's cards.json is cached.</summary>
    public static string CachePath(int build, string cacheDir) => Path.Combine(cacheDir, $"{build}.json");

    /// <summary>
    /// The card data of a game build: from the cache, else downloaded once and cached. Failing that, the newest cached build's,
    /// which stands in on patch day until HearthstoneJSON has the new build; None when there is none.
    /// </summary>
    public static Cards Load(int build, string cacheDir, HttpClient http)
    {
        var path = CachePath(build, cacheDir);
        try
        {
            if (File.Exists(path))
            {
                using var cached = File.OpenRead(path);
                return Parse(cached, build);
            }
            using var response = http.Send(new(HttpMethod.Get, $"https://api.hearthstonejson.com/v1/{build}/enUS/cards.json"));
            var json = new MemoryStream();
            response.EnsureSuccessStatusCode().Content.ReadAsStream().CopyTo(json);
            json.Position = 0;
            // Parse before caching, so a broken download is never cached.
            var cards = Parse(json, build);
            Directory.CreateDirectory(cacheDir);
            File.WriteAllBytes(path + ".tmp", json.ToArray());
            File.Move(path + ".tmp", path, overwrite: true);
            return cards;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or JsonException)
        {
            // Not cached under the new build, so the tracker tries the download again at the next Game.
            var newest = NewestCached(cacheDir);
            return newest == 0 || newest == build ? None : Load(newest, cacheDir, http);
        }
    }

    // The newest build in the cache; 0 when there is none.
    static int NewestCached(string cacheDir)
    {
        try { return Directory.GetFiles(cacheDir, "*.json").Select(f => int.TryParse(Path.GetFileNameWithoutExtension(f), out var b) ? b : 0).DefaultIfEmpty().Max(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }
    }

    public Card? this[string id] => byId.GetValueOrDefault(id);

    internal IEnumerable<Card> All => byId.Values;

    /// <summary>The card's English name, or its card ID when the card data doesn't know it.</summary>
    public string Name(string id) => this[id]?.Name ?? id;
}
