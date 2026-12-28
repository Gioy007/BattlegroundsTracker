namespace BgTracker;

/// <summary>What the overlay and the console say about a Combat's odds.</summary>
public static class CombatOddsText
{
    public static string Of(CombatOdds odds, Mode mode = Mode.Solo) => odds switch
    {
        CombatOdds.Odds o => $"Win {o.Win:0}%   Tie {o.Tie:0}%   Loss {o.Loss:0}%\n{KnockedOut(o, mode)}   {KnocksOut(o, mode)}",
        CombatOdds.Unsupported u => $"Unsupported: {string.Join(", ", u.Cards)}",
        CombatOdds.TooFewSimulations => "Too few simulations",
        _ => throw new ArgumentOutOfRangeException(nameof(odds)),
    };

    public static string KnockedOut(CombatOdds.Odds odds, Mode mode) => $"Knocks {(mode == Mode.Duos ? "your team" : "you")} out {odds.KnockedOut:0}%";

    public static string KnocksOut(CombatOdds.Odds odds, Mode mode) => $"Knocks {(mode == Mode.Duos ? "opponents" : "opponent")} out {odds.KnocksOut:0}%";
}
