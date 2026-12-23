namespace BgTracker;

/// <summary>Card pictures from HearthstoneJSON, cached.</summary>
public static class CardArt
{
    /// <summary>The picture cache, %LOCALAPPDATA%\BattlegroundsTracker\art.</summary>
    public static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "art");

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
