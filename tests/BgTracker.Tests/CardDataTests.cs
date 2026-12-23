using BgTracker;
using static TestHelpers;

public class CardDataTests : IDisposable
{
    // A Solo Game on build 258741 where we pick Kel'Thuzad.
    const string KelThuzadPick = """
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintGame() - BuildNumber=258741
        D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=TB_BaconShop_HERO_KelThuzad
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        """;

    [Fact]
    public void HeroIsNamedFromTheCardData()
    {
        var tracker = new Tracker(CardsFixture).Replay(KelThuzadPick);

        Assert.Equal("Kel'Thuzad", tracker.Cards.Name(tracker.Game!.Hero!));
    }

    [Fact]
    public void AMinionHasItsTierAndAllItsTribes()
    {
        var hooktail = CardsFixture()["BG27_005"]!;

        Assert.Equal(3, hooktail.Tier);
        Assert.Equal(["DRAGON", "PIRATE"], hooktail.Tribes);
        Assert.Empty(CardsFixture()["BG22_402"]!.Tribes); // Mantid Queen is neutral
    }

    [Fact]
    public void AMinionLinksToItsGoldenVersion()
    {
        var golden = CardsFixture()["BG27_005"]!.Golden!;

        Assert.Equal(("BG27_005_G", "Timecap'n Hooktail", 2, 8), (golden.Id, golden.Name, golden.Attack, golden.Health));
        Assert.Null(golden.Golden);
    }

    [Theory]
    [InlineData("BG27_005", true, false, false)]     // Timecap'n Hooktail
    [InlineData("BG27_005_G", false, false, false)]  // its Golden version is not in the pool itself
    [InlineData("BG28_168", false, true, false)]     // Shiny Ring, a Tavern spell
    [InlineData("BG28_509", false, false, false)]    // Brann's Blessing, a Tavern spell out of the pool
    [InlineData("BGDUO31_201", true, false, true)]   // Gathering Stormer, Duos only
    [InlineData("TB_BaconShop_HERO_KelThuzad", false, false, false)]
    public void CardsKnowWhetherTheyAreInTheShopPoolAndWhetherOnlyInDuos(string id, bool poolMinion, bool poolSpell, bool duosOnly)
    {
        var card = CardsFixture()[id]!;

        Assert.Equal((poolMinion, poolSpell, duosOnly), (card.IsPoolMinion, card.IsPoolSpell, card.IsDuosOnly));
    }

    readonly string cacheDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(cacheDir, recursive: true);

    Cards Load(FakeHttp http) => Cards.Load(cacheDir, new HttpClient(http));

    [Fact]
    public void TheCardDataIsDownloadedOnceAndAgainOnlyWhenItChanged()
    {
        var online = new FakeHttp(File.ReadAllBytes("cards.json"));
        var unchanged = new FakeHttp([]) { Status = System.Net.HttpStatusCode.NotModified };
        var changed = new FakeHttp("""[{"id":"TB_BaconShop_HERO_KelThuzad","dbfId":1,"name":"Kel'Thuzad the New"}]"""u8.ToArray());

        var names = new[] { online, unchanged, changed }.Select(http => Load(http).Name("TB_BaconShop_HERO_KelThuzad"));

        Assert.Equal(["Kel'Thuzad", "Kel'Thuzad", "Kel'Thuzad the New"], names);
        Assert.Equal(["https://api.hearthstonejson.com/v1/latest/enUS/cards.json"], online.Requests);
        Assert.Null(online.IfModifiedSince);
        // Hours back: just after a change HearthstoneJSON's caches may still have answered with the old file.
        Assert.InRange(unchanged.IfModifiedSince!.Value, DateTimeOffset.UtcNow.AddHours(-3), DateTimeOffset.UtcNow.AddHours(-1));
    }

    [Fact]
    public void TheCachedCardDataStaysWhenANewDownloadFailsOrIsBroken()
    {
        Load(new FakeHttp(File.ReadAllBytes("cards.json")));

        foreach (var http in new[] { new FakeHttp(null), new FakeHttp("<html>"u8.ToArray()), new FakeHttp([]) { Status = System.Net.HttpStatusCode.NotFound }, new FakeHttp(null) })
            Assert.Equal("Kel'Thuzad", Load(http).Name("TB_BaconShop_HERO_KelThuzad"));
        Assert.Single(Directory.GetFiles(cacheDir));
    }

    [Theory]
    [InlineData("{ half a fi")]
    [InlineData("""[{"id":"A","dbfId":1},{"id":"A","dbfId":2}]""")]
    public void ABrokenCacheIsDownloadedAgainAtTheNextLoad(string broken)
    {
        File.WriteAllText(Cards.CachePath(cacheDir), broken);

        Assert.Equal(Cards.None, Load(new FakeHttp([]) { Status = System.Net.HttpStatusCode.NotModified }));
        var http = new FakeHttp(File.ReadAllBytes("cards.json"));
        Assert.Equal("Kel'Thuzad", Load(http).Name("TB_BaconShop_HERO_KelThuzad"));
        Assert.Null(http.IfModifiedSince);
    }

    [Fact]
    public void WithNoNetworkAndNoCacheTheGameIsTrackedWithCardIds()
    {
        var tracker = new Tracker(() => Load(new FakeHttp(null))).Replay(KelThuzadPick);

        Assert.Equal("TB_BaconShop_HERO_KelThuzad", tracker.Game!.Hero);
        Assert.Equal("TB_BaconShop_HERO_KelThuzad", tracker.Cards.Name(tracker.Game.Hero!));
    }

    [Fact]
    public void MissingCardDataIsAskedForAgainAtTheNextGame()
    {
        var hearthstoneJson = new FakeHttp(File.ReadAllBytes("cards.json")) { Status = System.Net.HttpStatusCode.ServiceUnavailable };
        var tracker = new Tracker(() => Load(hearthstoneJson)).Replay(KelThuzadPick);
        Assert.Equal(Cards.None, tracker.Cards);

        hearthstoneJson.Status = System.Net.HttpStatusCode.OK;
        tracker.Replay(KelThuzadPick).Replay(KelThuzadPick);

        Assert.Equal("Kel'Thuzad", tracker.Cards.Name(tracker.Game!.Hero!));
        Assert.Equal(2, hearthstoneJson.Requests.Count);
    }
}
