namespace BgTracker;

/// <summary>What the overlay and the console say about a Combat's odds.</summary>
public static class CombatOddsText
{
    public static string Of(CombatOdds odds, Mode mode = Mode.Solo) => odds switch
    {
        CombatOdds.Odds o => $"Win {o.Win:0}%   Tie {o.Tie:0}%   Loss {o.Loss:0}%{(o.WorstLoss > 0 ? $", {DamageOf(o)}" : "")}\n"
            + (mode == Mode.Duos ? $"Knocks your team out {o.KnockedOut:0}%   Knocks opponents out {o.KnocksOut:0}%" : $"Knocks you out {o.KnockedOut:0}%   Knocks opponent out {o.KnocksOut:0}%"),
        CombatOdds.Unsupported u => $"Unsupported: {string.Join(", ", u.Cards)}",
        CombatOdds.TooFewSimulations => "Too few simulations",
        _ => throw new ArgumentOutOfRangeException(nameof(odds)),
    };

    /// <summary>What a loss costs, from the least to the most, such as "9–15 damage".</summary>
    public static string DamageOf(CombatOdds.Odds odds) => (odds.LeastLoss < odds.WorstLoss ? $"{odds.LeastLoss}–" : "") + $"{odds.WorstLoss} damage";
}
