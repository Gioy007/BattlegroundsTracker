using System.Text.Json;
using BgTracker;

public class CinderEngineTests
{
    [Fact]
    public void CindersCatalogHoldsTheBattlegroundsCardsOfTheCardData()
    {
        var json = File.ReadAllBytes("cards.json");
        var fixtureCards = JsonDocument.Parse(json).RootElement.GetArrayLength(); // every card in the fixture is a Battlegrounds card

        using var engine = new CinderEngine(json);

        Assert.Equal(fixtureCards, engine.BattlegroundsCardCount);
    }

    [Fact]
    public void APanicInTheBridgeReachesCSharpAsAnError()
    {
        var engine = new CinderEngine(File.ReadAllBytes("cards.json"));
        engine.Dispose();

        // The bridge panics on the freed engine's null handle and must turn that into an error, not a crash.
        var error = Assert.Throws<InvalidOperationException>(() => engine.BattlegroundsCardCount);
        Assert.Contains("panic: engine is null", error.Message);
    }
}
