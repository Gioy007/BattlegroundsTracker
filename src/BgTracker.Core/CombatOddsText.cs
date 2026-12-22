namespace BgTracker;

/// <summary>What the overlay says about a Combat's odds.</summary>
public static class CombatOddsText
{
    public static string Of(CombatOdds odds) => odds switch
    {
        CombatOdds.Odds o => $"Win {o.Win:0}%   Tie {o.Tie:0}%   Loss {o.Loss:0}%\nKnocks you out {o.KnockedOut:0}%   Knocks opponent out {o.KnocksOut:0}%",
        CombatOdds.Unsupported u => $"Unsupported: {string.Join(", ", u.Cards)}",
        CombatOdds.TooFewSimulations => "Too few simulations",
        _ => throw new ArgumentOutOfRangeException(nameof(odds)),
    };
}
