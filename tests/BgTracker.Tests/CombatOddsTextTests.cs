using BgTracker;

public class CombatOddsTextTests
{
    [Theory]
    [InlineData(Mode.Solo, "Knocks you out 8%   Knocks opponent out 12%")]
    [InlineData(Mode.Duos, "Knocks your team out 8%   Knocks opponents out 12%")]
    public void OddsShowAsWholePercentages(Mode mode, string knockOuts)
    {
        Assert.Equal($"Win 60%   Tie 10%   Loss 30%, 9–15 damage\n{knockOuts}",
            CombatOddsText.Of(new CombatOdds.Odds(Win: 60.33, Tie: 9.87, Loss: 29.8, KnocksOut: 12.4, KnockedOut: 7.6, Simulations: 10_000, LeastLoss: 9, WorstLoss: 15), mode));
    }

    [Fact]
    public void ALossThatAlwaysCostsTheSameHasNoRange()
    {
        Assert.StartsWith("Win 0%   Tie 0%   Loss 100%, 15 damage\n", CombatOddsText.Of(new CombatOdds.Odds(Win: 0, Tie: 0, Loss: 100, KnocksOut: 0, KnockedOut: 0, Simulations: 10_000, LeastLoss: 15, WorstLoss: 15)));
    }

    [Fact]
    public void WithoutALossThereIsNoDamage()
    {
        Assert.StartsWith("Win 100%   Tie 0%   Loss 0%\n", CombatOddsText.Of(new CombatOdds.Odds(Win: 100, Tie: 0, Loss: 0, KnocksOut: 0, KnockedOut: 0, Simulations: 1)));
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
