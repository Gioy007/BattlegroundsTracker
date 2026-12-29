using System.Text.Json;
using System.Text.RegularExpressions;

namespace BgTracker;

/// <summary>A Comp, with those of its cards that the card data knows.</summary>
/// <param name="Grade">S, the best, then A, B and so on.</param>
/// <param name="Difficulty">How hard it is to play: from 1, easy, to 3, hard.</param>
/// <param name="Tribe">The Tribe it is built around, as the Tier list names it; null for none.</param>
/// <param name="Summary">What it is about, in a few words; empty when the guide doesn't say.</param>
public sealed record Comp(int Id, string Name, string Grade, int Difficulty, string? Tribe, IReadOnlyList<Card> CoreCards, IReadOnlyList<Card> SupportCards,
    string HowToPlay, string WhenToCommit, string Summary)
{
    /// <summary>The name without the Tribe it often begins with, as in "Mechs - Divine Shield".</summary>
    public string ShortName => Tribe is { } tribe && Name.StartsWith(tribe) && Name.LastIndexOf(" - ") is > 0 and var dash ? Name[(dash + 3)..] : Name;
}

/// <summary>The Comps of HSReplay's comp guides.</summary>
public sealed partial class Comps
{
    /// <summary>The page where you can read them in a browser.</summary>
    public const string Page = "https://hsreplay.net/battlegrounds/comps/";

    /// <summary>Where they are cached, %LOCALAPPDATA%\BattlegroundsTracker\comps.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "comps");

    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>All of them, the best Grade first.</summary>
    public IReadOnlyList<Comp> All { get; }

    /// <summary>Who wrote them, such as "Ann, Bob".</summary>
    public string Authors { get; }

    /// <summary>When the latest of them last changed.</summary>
    public DateTime Updated { get; }

    Comps(IReadOnlyList<Guide> guides, Cards cards)
    {
        IReadOnlyList<Card> Known(int[]? dbfIds) => [.. (dbfIds ?? []).Select(cards.ByDbfId).OfType<Card>()];
        All = [.. guides.OrderBy(g => g.Tier).ThenBy(g => g.TierRank).Select(g => new Comp(g.Id, g.Name, Grade(g.Tier), g.Difficulty,
            Tribes.ByRaceId.TryGetValue(g.PrimaryTribe ?? 0, out var tribe) ? Tribes.DisplayName(tribe) : null,
            Known(g.CoreCards), Known(g.AddonCards), Plain(g.HowToPlay), Plain(g.WhenToCommit), Plain(g.Summary).TrimEnd('.')))];
        Authors = string.Join(", ", guides.Select(g => g.AuthorName).Where(a => !string.IsNullOrEmpty(a)).Distinct());
        Updated = guides.Max(g => g.LastUpdated);
    }

    /// <summary>The Comps, or a <see cref="JsonException"/> when there are none in it.</summary>
    public static Comps Parse(Stream json, Cards cards) =>
        JsonSerializer.Deserialize<Guide[]>(json, Json)?.Where(g => !g.Hidden).ToList() is { Count: > 0 } guides ? new(guides, cards) : throw new JsonException("No Comps.");

    /// <summary>The Comps, asked for at most once a day and else from the cache; null when there are none, not even old ones.</summary>
    public static Comps? Load(string cacheDir, Cards cards, HttpClient http)
    {
        Comps Read(byte[] json) => Parse(new MemoryStream(json), cards);
        if (CachedFile.Get("https://hsreplay.net/api/v1/battlegrounds/comp_guides/?language=en", Path.Combine(cacheDir, "comps.json"), TimeSpan.FromDays(1), http, json => Read(json)) is not { } path)
            return null;
        try { return Read(File.ReadAllBytes(path)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>Those you can go for in a Game: of the Lobby tribes or without a Tribe. All of them until the Lobby tribes are known, and without a Game.</summary>
    public IReadOnlyList<Comp> For(Game? game) => game?.LobbyTribes is { } lobby
        ? [.. All.Where(c => c.Tribe is null || lobby.Any(t => Tribes.DisplayName(t) == c.Tribe))] : All;

    // HSReplay counts from 1, the best.
    static string Grade(int tier) => tier <= 1 ? "S" : $"{(char)('A' + tier - 2)}";

    // Card names stand in the texts as [[Name||number]].
    static string Plain(string? text) => CardNameRx().Replace(text ?? "", "$1").Trim();

    [GeneratedRegex(@"\[\[(.+?)(?:\|\|.*?)?\]\]")] private static partial Regex CardNameRx();

    // A guide as HSReplay gives it. The cards and the Tribe are the game's own numbers.
    sealed record Guide(int Id, string Name, int Tier, int TierRank, int Difficulty, int? PrimaryTribe, int[]? CoreCards, int[]? AddonCards,
        string? HowToPlay, string? WhenToCommit, string? Summary, DateTime LastUpdated, bool Hidden, string? AuthorName);
}
