using BgTracker;

public class CombatOddsTextTests
{
    [Fact]
    public void OddsShowAsWholePercentages()
    {
        Assert.Equal("Win 60%   Tie 10%   Loss 30%\nKnocks you out 8%   Knocks opponent out 12%",
            CombatOddsText.Of(new CombatOdds.Odds(Win: 60.33, Tie: 9.87, Loss: 29.8, KnocksOut: 12.4, KnockedOut: 7.6, Simulations: 10_000)));
    }

    [Fact]
    public void UnsupportedOddsNameTheCardsToBlame()
    {
        Assert.Equal("Unsupported: Card A, a secret", CombatOddsText.Of(new CombatOdds.Unsupported(["Card A", "a secret"])));
    }

    [Fact]
    public void TooFewSimulationsShowNoOdds()
    {
        Assert.Equal("Too few simulations", CombatOddsText.Of(new CombatOdds.TooFewSimulations(499)));
    }
}
