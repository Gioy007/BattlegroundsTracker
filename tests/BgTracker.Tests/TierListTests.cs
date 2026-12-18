using BgTracker;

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

    [Fact]
    public void AMinionInTheListLinksToItsGoldenVersion()
    {
        var hooktail = Replay(Lobby("GT_BATTLEGROUNDS"), FirstShop, LaterShops).TierList(3)[0].Cards[0];

        Assert.Equal(("Timecap'n Hooktail", 2, 8), (hooktail.Golden!.Name, hooktail.Golden.Attack, hooktail.Golden.Health));
    }

    static string[] Describe(IReadOnlyList<TierGroup> list) => [.. list.Select(group =>
        $"{group.Name}: {string.Join(", ", group.Cards.Select(c => c.IsPoolSpell ? c.Name : $"{c.Name} {c.Attack}/{c.Health}"))}")];

    static Tracker Replay(params string[] excerpts)
    {
        var tracker = new Tracker(_ => Fixture());
        foreach (var line in string.Join('\n', excerpts).Split('\n')) tracker.Feed(line.TrimEnd('\r'));
        return tracker;
    }

    static Cards Fixture()
    {
        using var json = File.OpenRead("cards.json");
        return Cards.Parse(json);
    }
}
