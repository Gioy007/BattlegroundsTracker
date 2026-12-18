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
    public void HeroIsNamedFromTheCardDataOfTheLogsBuild()
    {
        int? build = null;
        var tracker = new Tracker(b => { build = b; return CardsFixture(); }).Replay(KelThuzadPick);

        Assert.Equal(258741, build);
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

    [Fact]
    public void FirstRunOnABuildDownloadsItsCardDataAndLaterRunsUseTheCache()
    {
        var online = new FakeHttp(File.ReadAllBytes("cards.json"));
        var offline = new FakeHttp(null);

        var first = Cards.Load(258741, cacheDir, new HttpClient(online));
        var later = Cards.Load(258741, cacheDir, new HttpClient(offline));

        Assert.Equal(["https://api.hearthstonejson.com/v1/258741/enUS/cards.json"], online.Requests);
        Assert.Empty(offline.Requests);
        Assert.Equal("Kel'Thuzad", first.Name("TB_BaconShop_HERO_KelThuzad"));
        Assert.Equal("Kel'Thuzad", later.Name("TB_BaconShop_HERO_KelThuzad"));
    }

    [Fact]
    public void WithNoNetworkAndNoCacheTheGameIsTrackedWithCardIds()
    {
        var tracker = new Tracker(build => Cards.Load(build, cacheDir, new HttpClient(new FakeHttp(null)))).Replay(KelThuzadPick);

        Assert.Equal("TB_BaconShop_HERO_KelThuzad", tracker.Game!.Hero);
        Assert.Equal("TB_BaconShop_HERO_KelThuzad", tracker.Cards.Name(tracker.Game.Hero!));
    }

    [Fact]
    public void OnPatchDayTheNewestCachedCardDataStandsInUntilHearthstoneJsonHasTheNewBuild()
    {
        // The cache holds the previous build, and HearthstoneJSON doesn't have the new one yet.
        File.Copy("cards.json", Path.Combine(cacheDir, "258740.json"));
        var hearthstoneJson = new FakeHttp(File.ReadAllBytes("cards.json")) { Status = System.Net.HttpStatusCode.NotFound };
        var tracker = new Tracker(build => Cards.Load(build, cacheDir, new HttpClient(hearthstoneJson))).Replay(KelThuzadPick);

        Assert.Equal("Kel'Thuzad", tracker.Cards.Name(tracker.Game!.Hero!));
        Assert.False(File.Exists(Path.Combine(cacheDir, "258741.json")));

        // The next Game, once HearthstoneJSON has it.
        hearthstoneJson.Status = System.Net.HttpStatusCode.OK;
        tracker.Replay(KelThuzadPick);

        Assert.Equal(2, hearthstoneJson.Requests.Count);
        Assert.True(File.Exists(Path.Combine(cacheDir, "258741.json")));
    }

    /// <summary>
    /// HearthstoneJSON: answers with the given cards.json, or with Status for a build it doesn't have yet,
    /// or fails like a machine with no network when null.
    /// </summary>
    sealed class FakeHttp(byte[]? cardsJson) : HttpMessageHandler
    {
        public readonly List<string> Requests = [];
        public System.Net.HttpStatusCode Status = System.Net.HttpStatusCode.OK;

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.ToString());
            if (cardsJson is null) throw new HttpRequestException("No such host is known. (api.hearthstonejson.com:443)");
            return new(Status) { Content = new ByteArrayContent(cardsJson) };
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Send(request, cancellationToken));
    }
}
