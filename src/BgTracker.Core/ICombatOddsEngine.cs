namespace BgTracker;

/// <summary>
/// Computes Combat odds by simulating a Combat (ADR 0003). An engine follows one log from its first Game on.
/// A call that fails throws: the odds are then unknown.
/// </summary>
public interface ICombatOddsEngine
{
    /// <summary>
    /// Takes the next log line, without its line ending. True when it brings a new snapshot of a Combat, at its first attack,
    /// or a better-known one of the same Combat, such as when a hidden card is revealed.
    /// </summary>
    bool Feed(string line);

    /// <summary>
    /// Simulates the latest Combat from its latest snapshot, as it stood at the first attack. In Duos it also takes both Reserve boards,
    /// and fails when the log hasn't told all four boards.
    /// Takes up to a few seconds, and may run while another thread feeds lines.
    /// </summary>
    CombatEstimate Estimate();
}

/// <summary>What the simulations of a Combat gave.</summary>
/// <param name="Completed">Simulations that ended in a win, a tie or a loss.</param>
/// <param name="KnocksOut">Wins that knock the opponent, or in Duos the opponents' team, out of the Game.</param>
/// <param name="KnockedOut">Losses that knock you, or in Duos your team, out.</param>
/// <param name="Exact">The Combat involves no randomness: its single simulation is certain.</param>
/// <param name="Unsupported">What the engine can't model in the Combat.</param>
/// <param name="Absent">Cards the engine's card data doesn't have.</param>
/// <param name="LeastLoss">The least damage that one of the losses does, to you or in Duos to your team; 0 without any.</param>
/// <param name="WorstLoss">The most damage that one of the losses does, to you or in Duos to your team; 0 without any.</param>
public sealed record CombatEstimate(int Completed, int Wins, int Ties, int Losses, int KnocksOut, int KnockedOut, bool Exact,
    IReadOnlyList<BlamedCard> Unsupported, IReadOnlyList<BlamedCard> Absent, int LeastLoss = 0, int WorstLoss = 0);

/// <summary>A card that keeps a Combat from being simulated right.</summary>
/// <param name="Name">Its card ID when it has no name; an enchantment without one goes by the minion that carries it or the card that made it.</param>
/// <param name="OnScreen">What the screen calls a card that the game hides, such as a secret of the opponent's: its name must never reach the screen. Null when it isn't hidden.</param>
public sealed record BlamedCard(string Name, string? OnScreen = null);
