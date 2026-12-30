namespace BgTracker;

/// <summary>
/// Reads your Rating, the Lobby tribes, whose board is on screen and which portrait the cursor is on from the game's memory, read-only (ADR 0002).
/// A read that fails (game not running, offsets changed by an update) gives null or throws: the value is then unknown.
/// </summary>
public interface IMemoryReader
{
    /// <summary>Your Rating in a Mode, as the game holds it now.</summary>
    int? ReadRating(Mode mode);

    /// <summary>Your Rating after the Game that just ended, once the game has received it.</summary>
    int? ReadRatingAfterGame();

    /// <summary>The current Game's Lobby tribes, as the game's race IDs (TAG_RACE).</summary>
    IReadOnlyList<int>? ReadLobbyTribes();

    /// <summary>Whether you are looking at your Duos teammate's board; null when the game doesn't tell.</summary>
    bool? ReadTeammateOnScreen();

    /// <summary>Card ID of the hero whose portrait on the leaderboard the game has under the cursor, empty for none; null when the game doesn't tell.</summary>
    string? ReadHoveredHero();

    // A memory reader breaks with game updates: its failure leaves the value unknown and never takes the tracker down.
    internal static T? TryRead<T>(IMemoryReader? memory, Func<IMemoryReader, T> read)
    {
        try { return memory is null ? default : read(memory); }
        catch (Exception) { return default; }
    }
}
