using System.Net;
using System.Text;
using BgTracker;
using static TestHelpers;

public class CompsTests : IDisposable
{
    // Made-up Comps in HSReplay's format: of Pirates, of Mechs, without a Tribe, and one that HSReplay hides.
    const string Guides = """
        [
          {"id":1,"name":"Pirates of old","tier":3,"tier_rank":1,"difficulty":1,"primary_tribe":23,"core_cards":[103676,999999],"addon_cards":[132987,109230],
           "how_to_play":"Play [[Timecap'n Hooktail||103676]] with [[Shiny Ring||109230]].","when_to_commit":"With a [[Treasure Parrot||132987]].","summary":"Buy [[Shiny Ring||109230]]s to scale Pirates. ",
           "last_updated":"2026-12-02T10:00:00Z","hidden":false,"author_name":"Ann"},
          {"id":2,"name":"Mechs at last","tier":1,"tier_rank":2,"difficulty":3,"primary_tribe":17,"core_cards":[135699],"addon_cards":[],
           "how_to_play":null,"when_to_commit":null,"last_updated":"2026-12-20T10:00:00Z","hidden":false,"author_name":"Bob"},
          {"id":3,"name":"A bit of all","tier":1,"tier_rank":1,"difficulty":2,"primary_tribe":0,"core_cards":[103666],"addon_cards":[],
           "how_to_play":"","when_to_commit":"","last_updated":"2026-12-10T10:00:00Z","hidden":false,"author_name":"Ann"},
          {"id":4,"name":"Not ready","tier":1,"tier_rank":0,"difficulty":2,"primary_tribe":0,"core_cards":[],"addon_cards":[],
           "how_to_play":"","when_to_commit":"","last_updated":"2026-12-25T10:00:00Z","hidden":true,"author_name":"Eve"}
        ]
        """;

    readonly string cacheDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(cacheDir, recursive: true);

    Comps? Load(string? answer, HttpStatusCode status = HttpStatusCode.OK) =>
        Comps.Load(cacheDir, CardsFixture(), new HttpClient(new FakeHttp(answer is null ? null : Encoding.UTF8.GetBytes(answer)) { Status = status }));

    [Fact]
    public void ACompHasItsCardsAndItsTextsWithoutTheCardsWeDontKnow()
    {
        var comps = Load(Guides)!;

        var pirates = comps.All.Single(c => c.Tribe == "Pirate");
        Assert.Equal(("Pirates of old", "B", 1), (pirates.Name, pirates.Grade, pirates.Difficulty));
        Assert.Equal(["Timecap'n Hooktail"], pirates.CoreCards.Select(c => c.Name));
        Assert.Equal(["Treasure Parrot", "Shiny Ring"], pirates.SupportCards.Select(c => c.Name));
        Assert.Equal(("Play Timecap'n Hooktail with Shiny Ring.", "With a Treasure Parrot."), (pirates.HowToPlay, pirates.WhenToCommit));
        Assert.Equal(("Buy Shiny Rings to scale Pirates", ""), (pirates.Summary, comps.All.Single(c => c.Tribe == "Mech").Summary));
        Assert.Equal(("Ann, Bob", new DateTime(2026, 12, 20)), (comps.Authors, comps.Updated.Date));
    }

    [Fact]
    public void AGameHasTheCompsOfItsLobbyAndThoseWithoutATribeTheBestFirst()
    {
        var comps = Load(Guides)!;
        // Murloc, Demon, Beast, Undead and Pirate, which memory gives once a hero is picked.
        var inGame = new Tracker(CardsFixture, memory: new ScriptedMemory(lobbyTribes: () => [14, 15, 20, 11, 23])).Replay("""
            D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
            D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
            D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
            D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
            D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
            D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
            D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
            D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=83 tag=PLAYER_ID value=3
            """).Game!;
        Assert.Contains("PIRATE", inGame.LobbyTribes!);

        Assert.Equal(["A bit of all", "Pirates of old"], comps.For(inGame).Select(c => c.Name));
        Assert.Equal(["A bit of all", "Mechs at last", "Pirates of old"], comps.For(null).Select(c => c.Name));
    }

    [Fact]
    public void TheLastGoodCompsStayWhenANewDownloadFailsOrIsBroken()
    {
        Load(Guides);
        foreach (var (answer, status) in new[] { (null, HttpStatusCode.OK), ("<html>", HttpStatusCode.OK), ("[]", HttpStatusCode.OK), ("{}", HttpStatusCode.Forbidden) })
        {
            File.SetLastWriteTimeUtc(Path.Combine(cacheDir, "comps.json"), DateTime.UtcNow.AddDays(-2));
            Assert.Equal(3, Load(answer, status)?.All.Count);
        }
    }

    [Fact]
    public void WithoutAnyCompsThereAreNone() => Assert.Null(Load(null));

    [Fact]
    public void TheCompsAreAskedForAtMostOnceADay()
    {
        var http = new FakeHttp(Encoding.UTF8.GetBytes(Guides));
        for (var i = 0; i < 2; i++) Comps.Load(cacheDir, CardsFixture(), new HttpClient(http));
        Assert.Single(http.Requests);
    }
}
