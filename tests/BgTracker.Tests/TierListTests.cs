using BgTracker;
using static TestHelpers;

public class TierListTests
{
    static string Lobby(string gameType) => $"""
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintGame() - BuildNumber=258741
        D 22:17:30.0 GameState.DebugPrintGame() - GameType={gameType}
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=TB_BaconShop_HERO_KelThuzad
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=BACON_SUBSET_DEMON value=1
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=BACON_SUBSET_BEAST value=1
        """;

    // The first shop shows five Tribes, but Dragon, Pirate and Beast only on dual-tribe minions,
    // whose second Tribe may be outside the lobby (Beast here). Mech and Undead are the only sure ones.
    const string FirstShop = """
        D 22:18:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=101 CardID=BG27_005
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_DRAGON value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_PIRATE value=1
        D 22:18:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=102 CardID=BG36_763
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_BEAST value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_PIRATE value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:18:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=103 CardID=BG37_180
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_MECH value=1
        D 22:18:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=104 CardID=BG25_001
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_UNDEAD value=1
        D 22:18:05.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Bot Launcher id=103 zone=HAND zonePos=1 cardId=BG37_180 player=3] tag=BACON_SUBSET_MECH value=0
        """;

    // Later shops bring the other Lobby tribes; a Demon-tagged Tavern spell and token are not pool minions.
    const string LaterShops = """
        D 22:19:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=105 CardID=BG29_611
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_MECH value=1
        D 22:19:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=106 CardID=BG33_886
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_QUILLBOAR value=1
        D 22:19:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=107 CardID=BG28_510
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=BATTLEGROUND_SPELL
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_DEMON value=1
        D 22:19:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=108 CardID=BG_TOKEN_IMP
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:19:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_DEMON value=1
        D 22:20:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=109 CardID=BG24_500
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_DRAGON value=1
        D 22:20:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=110 CardID=BG32_236
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_PIRATE value=1
        D 22:20:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=111 CardID=BG28_300
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=IS_BACON_POOL_MINION value=1
        D 22:20:00.0 GameState.DebugPrintPower() -         tag=BACON_SUBSET_UNDEAD value=1
        D 22:20:00.0 GameState.DebugPrintPower() - BLOCK_END
        """;

    [Theory]
    [InlineData("GT_BATTLEGROUNDS")]
    [InlineData("GT_BATTLEGROUNDS_DUO")]
    public void LobbyTribesAreTheFiveMostFrequentTribesAmongSingleTribePoolMinionsSeen(string gameType)
    {
        var tracker = Replay(Lobby(gameType), FirstShop, LaterShops);

        Assert.Equal(["DRAGON", "MECHANICAL", "PIRATE", "QUILBOAR", "UNDEAD"], tracker.Game!.LobbyTribes);
    }

    [Fact]
    public void ATiersListHoldsItsLobbyTribeAndNeutralMinionsByTribeThenItsTavernSpells()
    {
        var list = Replay(Lobby("GT_BATTLEGROUNDS"), FirstShop, LaterShops).TierList(3);

        Assert.Equal([
            "Dragon: Timecap'n Hooktail 1/4",
            "Mech: Bot Launcher 3/1",
            "Pirate: Timecap'n Hooktail 1/4, Treasure Parrot 5/5",
            "Neutral: Iron Groundskeeper 2/2",
            "Tavern spells: Shiny Ring",
        ], Describe(list));
    }

    [Fact]
    public void OnlyATribesGroupCanBePinned()
    {
        var cards = CardsFixture();

        Assert.Equal(["Neutral", "Tavern spells"], Enumerable.Range(1, 7).SelectMany(t => cards.TierList(null, t)).Where(g => !g.IsTribe).Select(g => g.Name).Distinct().Order());
        Assert.DoesNotContain(cards.TierList(null, group: "Beast"), g => g.IsTribe); // named by Tier
    }

    [Fact]
    public void InDuosATiersListAlsoHoldsDuosOnlyCards()
    {
        var list = Replay(Lobby("GT_BATTLEGROUNDS_DUO"), FirstShop, LaterShops).TierList(3);

        Assert.Equal([
            "All: Jumping Jack 3/4",
            "Dragon: Timecap'n Hooktail 1/4",
            "Mech: Bot Launcher 3/1",
            "Pirate: Timecap'n Hooktail 1/4, Treasure Parrot 5/5",
            "Neutral: Iron Groundskeeper 2/2, Orc-estra Conductor 4/4",
            "Tavern spells: Portal in a Fountain, Shiny Ring",
        ], Describe(list));
    }

    [Fact]
    public void UntilTheLobbyTribesAreKnownTheListShowsEveryTribe()
    {
        var tracker = Replay(Lobby("GT_BATTLEGROUNDS"), FirstShop);

        Assert.Null(tracker.Game!.LobbyTribes);
        Assert.Equal([
            "Beast: Treasure Parrot 5/5",
            "Dragon: Timecap'n Hooktail 1/4",
            "Mech: Bot Launcher 3/1",
            "Murloc: Greymist Infiltrator 4/6",
            "Pirate: Timecap'n Hooktail 1/4, Treasure Parrot 5/5",
            "Neutral: Iron Groundskeeper 2/2",
            "Tavern spells: Shiny Ring",
        ], Describe(tracker.TierList(3)));
    }

    // The pick, and the next line as in the real logs.
    const string Pick = """
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Kel'Thuzad id=83 zone=HAND zonePos=3 cardId=TB_BaconShop_HERO_KelThuzad player=3] tag=PLAYER_ID value=3
        """;

    // Undead, Murloc, Mech, Beast and Pirate.
    static readonly ScriptedMemory MemoryTribes = new(lobbyTribes: () => [11, 14, 17, 20, 23]);

    [Fact]
    public void FromHeroPickTheListHoldsTheLobbyTribesReadFromMemory()
    {
        var tracker = Replay(MemoryTribes, default, Lobby("GT_BATTLEGROUNDS"), Pick);

        Assert.Equal(["BEAST", "MECHANICAL", "MURLOC", "PIRATE", "UNDEAD"], tracker.Game!.LobbyTribes);
        Assert.Equal([
            "Beast: Treasure Parrot 5/5",
            "Mech: Bot Launcher 3/1",
            "Murloc: Greymist Infiltrator 4/6",
            "Pirate: Timecap'n Hooktail 1/4, Treasure Parrot 5/5",
            "Neutral: Iron Groundskeeper 2/2",
            "Tavern spells: Shiny Ring",
        ], Describe(tracker.TierList(3)));
    }

    [Fact]
    public void MemorysLobbyTribesCanHaveAberrations()
    {
        var tracker = Replay(new ScriptedMemory(lobbyTribes: () => [126, 14, 17, 20, 23]), default, Lobby("GT_BATTLEGROUNDS"), Pick);

        Assert.Equal(["ABERRATION", "BEAST", "MECHANICAL", "MURLOC", "PIRATE"], tracker.Game!.LobbyTribes);
    }

    [Fact]
    public void TheLobbyTribesReadFromMemoryStayWhateverTheShopShows()
    {
        var tracker = Replay(MemoryTribes, default, Lobby("GT_BATTLEGROUNDS"), Pick, FirstShop, LaterShops);

        Assert.Equal(["BEAST", "MECHANICAL", "MURLOC", "PIRATE", "UNDEAD"], tracker.Game!.LobbyTribes);
    }

    [Fact]
    public void ATrackerStartedAfterHeroPickReadsTheLobbyTribesFromMemoryAtItsFirstLiveLine()
    {
        // Started at 22:30: memory shows only the present, so it isn't read for the log's past.
        var tracker = Replay(MemoryTribes, new(2026, 12, 13, 22, 30, 0), Lobby("GT_BATTLEGROUNDS"), Pick, FirstShop);
        Assert.Null(tracker.Game!.LobbyTribes);

        tracker.Replay("D 22:30:00.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=7");
        Assert.Equal(["BEAST", "MECHANICAL", "MURLOC", "PIRATE", "UNDEAD"], tracker.Game!.LobbyTribes);
    }

    // What the memory reader gives when Hearthstone isn't running or an update moved its data, when the game holds
    // no Lobby tribes, or when an update brings a Tribe the tracker doesn't know.
    [Theory]
    [InlineData("broken")]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("unknown tribe")]
    public void WhenMemoryCantGiveTheLobbyTribesTheListFallsBackOnTheLogs(string reading)
    {
        var memory = new ScriptedMemory(lobbyTribes: reading switch
        {
            "broken" => () => throw new ArgumentException("Field 'm_availableRacesInBattlegroundsExcludingAmalgam' does not exist."),
            "missing" => () => null,
            "empty" => () => [],
            _ => () => [11, 14, 17, 20, 999],
        });

        var tracker = Replay(memory, default, Lobby("GT_BATTLEGROUNDS"), Pick);
        Assert.Null(tracker.Game!.LobbyTribes);

        tracker.Replay(FirstShop, LaterShops);
        Assert.Equal(["DRAGON", "MECHANICAL", "PIRATE", "QUILBOAR", "UNDEAD"], tracker.Game!.LobbyTribes);
    }

    [Fact]
    public void AMinionInTheListLinksToItsGoldenVersion()
    {
        var hooktail = Replay(Lobby("GT_BATTLEGROUNDS"), FirstShop, LaterShops).TierList(3)[0].Cards[0];

        Assert.Equal(("Timecap'n Hooktail", 2, 8), (hooktail.Golden!.Name, hooktail.Golden.Attack, hooktail.Golden.Health));
    }

    [Fact]
    public void WithoutATierAPickedGroupListsItsCardsOfEveryTier()
    {
        var tracker = Replay(MemoryTribes, default, Lobby("GT_BATTLEGROUNDS"), Pick);

        Assert.Equal(["Beast", "Mech", "Murloc", "Pirate", "Neutral", "Tavern spells"], tracker.Cards.TierListGroups(tracker.Game));
        Assert.Equal(["Tier 3: Iron Groundskeeper 2/2", "Tier 6: Mantid Queen 5/5"], Describe(tracker.Cards.TierList(tracker.Game, group: "Neutral")));
        Assert.Equal(["Pirate: Timecap'n Hooktail 1/4, Treasure Parrot 5/5"], Describe(tracker.Cards.TierList(tracker.Game, tier: 3, group: "Pirate")));
    }

    [Fact]
    public void BetweenGamesTheListHoldsEveryTribeAndADualTribeMinionOnceUnderItsTier()
    {
        Assert.Equal([
            "Tier 2: Gathering Stormer 5/1",
            "Tier 3: Bot Launcher 3/1, Greymist Infiltrator 4/6, Iron Groundskeeper 2/2, Jumping Jack 3/4, Orc-estra Conductor 4/4, Portal in a Fountain, Shiny Ring, Timecap'n Hooktail 1/4, Treasure Parrot 5/5",
            "Tier 6: Mantid Queen 5/5",
        ], Describe(CardsFixture().TierList(game: null)));
    }

    [Theory]
    [InlineData("Venomous", "Tier 6: Mantid Queen 5/5")]
    [InlineData("End of turn", "Tier 2: Gathering Stormer 5/1")]
    [InlineData("Taunt")]
    public void AKeywordListsTheCardsThatHaveIt(string keyword, params string[] expected)
    {
        Assert.Contains(keyword, Keywords.All);
        Assert.Equal(expected, Describe(CardsFixture().TierList(game: null, keyword: keyword)));
    }

    static string[] Describe(IReadOnlyList<TierGroup> list) => [.. list.Select(group =>
        $"{group.Name}: {string.Join(", ", group.Cards.Select(c => c.IsPoolSpell ? c.Name : $"{c.Name} {c.Attack}/{c.Health}"))}")];

    static Tracker Replay(params string[] excerpts) => Replay(null, default, excerpts);

    static Tracker Replay(IMemoryReader? memory, DateTime liveFrom, params string[] excerpts) =>
        new Tracker(CardsFixture, launchStart: new(2026, 12, 13, 22, 0, 0), memory: memory, liveFrom: liveFrom).Replay(excerpts);
}
