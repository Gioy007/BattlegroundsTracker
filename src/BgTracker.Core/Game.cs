namespace BgTracker;

public enum Mode { Solo, Duos }

/// <summary>A Combat on a Battlegrounds turn; Opponent is the card ID of the opponent's hero, null if unknown.</summary>
public sealed record Combat(int Turn, string? Opponent);

public sealed record Minion(string CardId, int Attack, int Health, bool Golden);

/// <summary>An opponent's minions, in board order, as the Combat on Turn began.</summary>
public sealed record LastSeenBoard(string Hero, int Turn, IReadOnlyList<Minion> Minions);

/// <summary>The current Battlegrounds Game, as far as the log has shown it.</summary>
public sealed class Game(Mode mode)
{
    public Mode Mode { get; } = mode;

    /// <summary>Card IDs of the heroes offered at hero pick, the picked one included.</summary>
    public IReadOnlyList<string> HeroesOffered { get; internal set; } = [];

    /// <summary>Card ID of the picked hero; null until the pick.</summary>
    public string? Hero { get; internal set; }

    /// <summary>The Battlegrounds turn: a recruit phase and the Combat after it; 0 before the first.</summary>
    public int Turn { get; internal set; }

    public int Tier { get; internal set; }

    public int Triples { get; internal set; }

    /// <summary>The five Lobby tribes, named as in cards.json's races and sorted; null until the log has shown them.</summary>
    public IReadOnlyList<string>? LobbyTribes { get; internal set; }

    /// <summary>The latest Combat; null before the first one.</summary>
    public Combat? Combat { get; internal set; }

    /// <summary>Where we finished, read when the Game completes; null until then.</summary>
    public int? Placement { get; internal set; }

    internal readonly Dictionary<int, LastSeenBoard> lastSeenBoards = [];

    /// <summary>Each opponent's Last-seen board by PlayerID; an opponent not fought yet has none.</summary>
    public IReadOnlyDictionary<int, LastSeenBoard> LastSeenBoards => lastSeenBoards;
}
