using System.Text;
using System.Text.Json;
using BgTracker;
using static CombatOddsLog;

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

    [Fact]
    public async Task ABoardAgainstAnEmptyBoardWinsForCertain()
    {
        // With nothing in the way, our hero (83) attacks at once.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1, Minion(21, ours: true, "BG27_000", attack: 2, health: 2)), FirstAttack(attacker: 83));

        Assert.Equal(new CombatOdds.Odds(Win: 100, Tie: 0, Loss: 0, KnocksOut: 0, KnockedOut: 0, Simulations: 1), odds);
    }

    [Fact]
    public async Task AKnownFightGivesItsExactOdds()
    {
        // Our 4/4 attacks first. If it hits the 4/1, both die and the 1/1 wins the Combat: 5 damage (their Tier 2 + its Tier 3)
        // knocks us out at 5 Health. If it hits the 1/1, that dies, then the 4/1 attacks and both die: a tie.
        // Worked by hand, that is 50% and 50%; with its fixed seed the engine always gets these numbers.
        var odds = await OddsOf(health: 5, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4),
            Minion(31, ours: false, "BG27_000", attack: 4, health: 1, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 1, health: 1, position: 2)), FirstAttack());

        Assert.Equal(new CombatOdds.Odds(Win: 0, Tie: 49.47, Loss: 50.53, KnocksOut: 0, KnockedOut: 50.53, Simulations: 10_000), odds);
    }

    [Theory]
    [InlineData("tag=TECH_LEVEL value=4")]
    [InlineData("tag=COST value=3")] // the log doesn't give its Tier either
    public async Task ACardMissingFromTheCardDataMakesTheOddsUnsupportedAndIsNamed(string tag)
    {
        // Patch day: BG99_001 isn't in the card data, so its card ID is the only name there is. BG19_010 isn't either, but cinder knows it.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4),
            Minion(31, ours: false, "BG99_001", attack: 4, health: 1, position: 1),
            $"D 22:18:46.2 GameState.DebugPrintPower() -         {tag}",
            Minion(32, ours: false, "BG19_010", attack: 2, health: 2, position: 2),
            $"D 22:18:46.2 GameState.DebugPrintPower() -         {tag}"), FirstAttack());

        Assert.Equal(["BG99_001", "Sewer Rat"], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    [Fact]
    public async Task ACardNewerThanTheEngineIsNamedFromTheCardData()
    {
        // A trinket of ours that cinder's own table of cards doesn't have yet, after a patch.
        var cards = File.ReadAllText("cards.json").TrimEnd().TrimEnd(']')
            + """,{"dbfId":999001,"id":"BG99_MagicItem_001","name":"New Trinket","set":"BATTLEGROUNDS","type":"BATTLEGROUND_TRINKET"}]""";

        var odds = await OddsOf(cards, health: 30, CombatStart(turn: 1, Minion(21, ours: true, "BG27_000", attack: 2, health: 2), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG99_MagicItem_001
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=BATTLEGROUND_TRINKET
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """), FirstAttack(attacker: 83));

        Assert.Equal(["New Trinket"], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    /// <summary>The Combat odds of the Combat on turn 1, from the real engine with the test card data.</summary>
    static Task<CombatOdds?> OddsOf(int health, params string[] combat) => OddsOf(File.ReadAllText("cards.json"), health, combat);

    static async Task<CombatOdds?> OddsOf(string cards, int health, params string[] combat)
    {
        var tracker = new Tracker(newOddsEngine: _ => new CinderEngine(Encoding.UTF8.GetBytes(cards)));
        await tracker.ReplayWithOdds([Lobby(health: health), .. combat]);
        return tracker.Game!.CombatOdds;
    }
}
