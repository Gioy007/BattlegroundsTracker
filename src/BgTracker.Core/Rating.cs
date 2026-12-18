namespace BgTracker;

/// <summary>
/// Reads your Rating from the game's memory, read-only (ADR 0002).
/// A read that fails (game not running, offsets changed by an update) gives null or throws: the Rating is then unknown.
/// </summary>
public interface IRatingReader
{
    /// <summary>Your Rating in a Mode, as the game holds it now.</summary>
    int? Read(Mode mode);

    /// <summary>Your Rating after the Game that just ended, once the game has received it.</summary>
    int? ReadAfterGame();
}
