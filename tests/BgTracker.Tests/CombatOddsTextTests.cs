using BgTracker;

public class CombatOddsTextTests
{
    [Theory]
    [InlineData(Mode.Solo, "Knocks you out 8%   Knocks opponent out 12%")]
    [InlineData(Mode.Duos, "Knocks your team out 8%   Knocks opponents out 12%")]
    public void OddsShowAsWholePercentages(Mode mode, string knockOuts)
    {
        Assert.Equal($"Win 60%   Tie 10%   Loss 30%\n{knockOuts}",
            CombatOddsText.Of(new CombatOdds.Odds(Win: 60.33, Tie: 9.87, Loss: 29.8, KnocksOut: 12.4, KnockedOut: 7.6, Simulations: 10_000), mode));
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
