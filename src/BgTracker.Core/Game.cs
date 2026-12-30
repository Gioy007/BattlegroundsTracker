namespace BgTracker;

public enum Mode { Solo, Duos }

/// <summary>
/// A Combat on a Battlegrounds turn; Opponent is the card ID of the opponent's hero, null if unknown. In Duos Teammate is your
/// teammate's, and OpponentTeammate that of the opponent's; null in Solo.
/// </summary>
public sealed record Combat(int Turn, string? Opponent, string? Teammate = null, string? OpponentTeammate = null);

/// <summary>What a minion has on the board and can lose in a Combat, by the name on its card.</summary>
[Flags]
public enum MinionKeywords { None = 0, Taunt = 1, DivineShield = 2, Reborn = 4, Windfury = 8, Venomous = 16, Stealth = 32 }

public sealed record Minion(string CardId, int Attack, int Health, bool Golden, MinionKeywords Keywords = MinionKeywords.None);

/// <summary>An opponent's minions, in board order, and their Deity unless it is still 1/1, as the Combat on Turn began.</summary>
public sealed record LastSeenBoard(string Hero, int Turn, IReadOnlyList<Minion> Minions, string? Deity);

/// <summary>
/// A hero on the in-game leaderboard. IsOpponent is false for us and our Duos teammate;
/// Board is an opponent's Last-seen board, null until a Combat against them.
/// </summary>
public sealed record LeaderboardHero(string Hero, bool IsOpponent, LastSeenBoard? Board);

/// <summary>The current Battlegrounds Game, as far as the log has shown it.</summary>
public sealed class Game(Mode mode)
{
    public Mode Mode { get; } = mode;

    /// <summary>Card IDs of the heroes offered at hero pick, the picked one included.</summary>
    public IReadOnlyList<string> HeroesOffered { get; internal set; } = [];

    /// <summary>The heroes on screen while you pick one, left to right; empty before and after. Replaced as a whole, so another thread can read it.</summary>
    public IReadOnlyList<HeroToPick> HeroesToPick { get; internal set; } = [];

    /// <summary>Card ID of the picked hero; null until the pick.</summary>
    public string? Hero { get; internal set; }

    /// <summary>The Battlegrounds turn the client is showing: a recruit turn and the Combat after it; 0 before the first.</summary>
    public int Turn { get; internal set; }

    public int Tier { get; internal set; }

    public int Triples { get; internal set; }

    /// <summary>Your Rating in its Mode before it, read from memory at its first live line; null until then and when it can't be read.</summary>
    public int? RatingBefore { get; internal set; }

    /// <summary>
    /// The five Lobby tribes, named as in cards.json's races and sorted: read from memory from hero pick on, or else
    /// from the log once it has shown them; null until then.
    /// </summary>
    public IReadOnlyList<string>? LobbyTribes { get; internal set; }

    /// <summary>The latest Combat; null before the first one.</summary>
    public Combat? Combat { get; internal set; }

    /// <summary>The Combat odds of the latest Combat; null until its first estimate. Replaced as a whole, so another thread can read them.</summary>
    public CombatOdds? CombatOdds => estimated is (var combat, var odds) && combat == Combat ? odds : null;

    // Kept with their Combat: an estimate that ends after the next Combat has started never shows as that one's.
    internal Tuple<Combat, CombatOdds>? estimated;

    /// <summary>Your minions in board order, as the latest Combat began; empty before the first.</summary>
    public IReadOnlyList<Minion> Board { get; internal set; } = [];

    /// <summary>Card IDs of what the shop offers, left to right, as the client shows it; empty in Combat. Replaced as a whole, so another thread can read it.</summary>
    public IReadOnlyList<string> Shop { get; internal set; } = [];

    /// <summary>
    /// Card IDs of the minions and Tavern spells you have, on your board and in your hand, as the client shows them; as they were before it during a Combat.
    /// Replaced as a whole, so another thread can read it.
    /// </summary>
    public IReadOnlyList<string> Held { get; internal set; } = [];

    /// <summary>Whether the client is showing a Combat.</summary>
    public bool InCombat { get; internal set; }

    /// <summary>Whether the game offers you a choice between cards, such as a Discover's, which it puts over the shop.</summary>
    public bool Choosing { get; internal set; }

    /// <summary>The Counters that have something to tell, growing during a Combat by what lasts. Replaced as a whole, so another thread can read them.</summary>
    public IReadOnlyList<Counter> Counters { get; internal set; } = [];

    /// <summary>
    /// Your Duos teammate's Counters, without what their next turn gives: live while their board fights, then as it left; null until it has fought.
    /// Replaced as a whole, so another thread can read them.
    /// </summary>
    public IReadOnlyList<Counter>? TeammateCounters { get; internal set; }

    /// <summary>The turn of the Combat that <see cref="TeammateCounters"/> are from.</summary>
    public int TeammateCountersTurn { get; internal set; }

    /// <summary>Whether the client shows your Duos teammate's board instead of yours: it fights, or you are looking at it in a recruit turn.</summary>
    public bool TeammateOnScreen => TeammateFights || LookingAtTeammate;

    internal bool TeammateFights { get; set; }

    /// <summary>Whether you are looking at your Duos teammate's board in a recruit turn.</summary>
    public bool LookingAtTeammate { get; internal set; }

    /// <summary>Where we finished, read when the Game completes; null until then.</summary>
    public int? Placement { get; internal set; }

    /// <summary>Actions per minute of recruit time so far, updated as each Combat begins and when the Game ends; null until then.</summary>
    public int? Apm { get; internal set; }

    internal readonly Dictionary<int, LastSeenBoard> lastSeenBoards = [];

    /// <summary>Each opponent's Last-seen board by PlayerID; an opponent not met in Combat yet has none.</summary>
    public IReadOnlyDictionary<int, LastSeenBoard> LastSeenBoards => lastSeenBoards;

    /// <summary>
    /// The heroes on the in-game leaderboard, top to bottom, as the client is showing it; in Duos teammates sit next to each other.
    /// Replaced as a whole on every change, so another thread can read it.
    /// </summary>
    public IReadOnlyList<LeaderboardHero> Leaderboard { get; internal set; } = [];

    /// <summary>Card ID of the hero whose portrait on the leaderboard the game has under the cursor, empty for none; null when only the cursor's place tells.</summary>
    public string? HoveredHero { get; internal set; }
}
