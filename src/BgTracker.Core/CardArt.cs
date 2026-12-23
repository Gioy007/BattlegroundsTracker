namespace BgTracker;

/// <summary>Card pictures from HearthstoneJSON, each downloaded once and cached.</summary>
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
    public static string? Load(string picture, string cacheDir, HttpClient http)
    {
        var path = Path.Combine(cacheDir, picture.Replace('/', '_'));
        try
        {
            if (File.Exists(path)) return path;
            using var response = http.Send(new(HttpMethod.Get, $"https://art.hearthstonejson.com/v1/{picture}"));
            var bytes = new MemoryStream();
            response.EnsureSuccessStatusCode().Content.ReadAsStream().CopyTo(bytes);
            Directory.CreateDirectory(cacheDir);
            // Written aside and moved in place, so a crash never leaves half a picture. The name is this download's own: two may want one picture.
            var part = Path.Combine(cacheDir, $"{Guid.NewGuid():N}.tmp");
            File.WriteAllBytes(part, bytes.ToArray());
            File.Move(part, path, overwrite: true);
            return path;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException) { return null; }
    }
}
