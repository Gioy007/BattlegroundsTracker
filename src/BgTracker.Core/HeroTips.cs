using System.Text.Json;

namespace BgTracker;

/// <summary>The Hero tip of one hero.</summary>
/// <param name="Text">What it says, in pieces: a card's name, or what stands between two.</param>
/// <param name="Cards">The cards it names, those that the card data knows.</param>
public sealed record HeroTip(IReadOnlyList<(string Text, bool IsCard)> Text, IReadOnlyList<Card> Cards, string Author, DateTime Updated);

/// <summary>The Hero tips of HSReplay's hero guides.</summary>
public sealed class HeroTips
{
    /// <summary>Where they are cached, %LOCALAPPDATA%\BattlegroundsTracker\heroes.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "heroes");

    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    readonly Dictionary<int, HeroTip> byHero = [];
    readonly Cards cards;

    HeroTips(IEnumerable<Guide> guides, Cards cards)
    {
        this.cards = cards;
        foreach (var guide in guides) byHero[guide.Hero] = Tip(guide);
    }

    /// <summary>The Hero tips, or a <see cref="JsonException"/> when there are none in it.</summary>
    public static HeroTips Parse(Stream json, Cards cards) =>
        JsonSerializer.Deserialize<Guide[]>(json, Json)?.Where(g => !g.Hidden && !string.IsNullOrWhiteSpace(g.PublishedGuide)).ToList() is { Count: > 0 } guides
            ? new(guides, cards) : throw new JsonException("No Hero tips.");

    /// <summary>The Hero tips, asked for at most once a day and else from the cache; null when there are none, not even old ones.</summary>
    public static HeroTips? Load(string cacheDir, Cards cards, HttpClient http) =>
        CachedFile.Read("https://hsreplay.net/api/v1/battlegrounds/hero_guides/?game_language=en", Path.Combine(cacheDir, "heroes.json"), TimeSpan.FromDays(1), http, json => Parse(json, cards));

    /// <summary>The tip for a hero, also when it wears a skin; null when there is none.</summary>
    public HeroTip? For(string? hero) =>
        hero is not null && cards[hero] is { } card ? byHero.GetValueOrDefault(card.SkinOfDbfId is not 0 and var plain ? plain : card.DbfId) : null;

    HeroTip Tip(Guide guide)
    {
        List<(string, bool)> pieces = [];
        List<Card> named = [];
        var (text, end) = (guide.PublishedGuide!.Trim(), 0);
        foreach (System.Text.RegularExpressions.Match card in Comps.CardNameRx().Matches(text))
        {
            if (card.Index > end) pieces.Add((text[end..card.Index], false));
            pieces.Add((card.Groups[1].Value, true));
            if (int.TryParse(card.Groups[2].Value, out var dbfId) && cards.ByDbfId(dbfId) is { } known && !named.Contains(known)) named.Add(known);
            end = card.Index + card.Length;
        }
        if (end < text.Length) pieces.Add((text[end..], false));
        return new(pieces, named, guide.AuthorName ?? "", guide.LastUpdated);
    }

    // A guide as HSReplay gives it. The hero is the game's own number.
    sealed record Guide(int Hero, string? PublishedGuide, DateTime LastUpdated, bool Hidden, string? AuthorName);
}
