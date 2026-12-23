using System.Text.Json;
using System.Text.Json.Serialization;

namespace BgTracker;

/// <summary>
/// A completed Game as saved in the games folder; Id is its GAME_SEED, Hero the picked hero's card ID.
/// Apm is null in Games saved before the tracker counted Actions.
/// RatingBefore and RatingAfter are your Rating in its Mode before and after it, null when unknown.
/// Board is your minions as its last Combat began, null in Games saved before the tracker kept it.
/// </summary>
public sealed record GameRecord(string Id, Mode Mode, DateTime Start, DateTime End, int Build, string Hero, int Placement, int Tier, int Triples, int? Apm,
    int? RatingBefore, int? RatingAfter, IReadOnlyList<Minion>? Board = null);

/// <summary>The saved Games, newest first: the Session (Games that ended in the 12 hours up to now), then all older Games.</summary>
public sealed record SavedGames(IReadOnlyList<GameRecord> Session, IReadOnlyList<GameRecord> Older);

/// <summary>The completed Games, one JSON file each, named by GAME_SEED (ADR 0001).</summary>
public static class History
{
    /// <summary>The games folder, %LOCALAPPDATA%\BattlegroundsTracker\games.</summary>
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "games");

    static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>The Session panel's Games.</summary>
    public static SavedGames Load(string dir, DateTime now)
    {
        var games = (Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json") : [])
            .Select(Read).OfType<GameRecord>()
            .OrderByDescending(g => g.End)
            .ToLookup(g => g.End >= now.AddHours(-12));
        return new([.. games[true]], [.. games[false]]);
    }

    /// <summary>
    /// Your Rating per Mode over these Games: before the earliest, and now, as memory reads it or else after the latest;
    /// null when unknown. A Mode is left out when it has neither Games nor a reading.
    /// </summary>
    public static IReadOnlyDictionary<Mode, (int? Start, int? Now)> Ratings(IReadOnlyList<GameRecord> games, IMemoryReader? memory)
    {
        var ratings = new Dictionary<Mode, (int? Start, int? Now)>();
        foreach (var mode in Enum.GetValues<Mode>())
        {
            var played = games.Where(g => g.Mode == mode).OrderBy(g => g.End).ToList();
            var now = IMemoryReader.TryRead(memory, r => r.ReadRating(mode)) ?? played.LastOrDefault()?.RatingAfter;
            // Only Games change your Rating: in a Mode without any, it started where it is now.
            if (played.Count > 0 || now != null) ratings[mode] = (played.Count > 0 ? played[0].RatingBefore : now, now);
        }
        return ratings;
    }

    // A file that is not a Game record (edited by hand, say) is left out rather than taking the panel down.
    static GameRecord? Read(string path)
    {
        try { return JsonSerializer.Deserialize<GameRecord>(File.ReadAllText(path), Json); }
        catch (Exception e) when (e is JsonException or IOException) { return null; }
    }

    /// <summary>Saves a Game unless its file already exists: re-reading a log never duplicates or rewrites a Game.</summary>
    internal static void Save(string dir, GameRecord game)
    {
        var path = Path.Combine(dir, $"{game.Id}.json");
        if (File.Exists(path)) return;
        try
        {
            Directory.CreateDirectory(dir);
            // Written aside and moved in place, so a crash never leaves a half-written file that would block the Game for good.
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(game, Json));
            File.Move(path + ".tmp", path);
        }
        // A Game that can't be written (disk full, or another tracker saved it first) is skipped; the next re-read of the log retries it.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
