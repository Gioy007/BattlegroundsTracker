using BgTracker;
using static TestHelpers;

/// <summary>What a recruit turn gives the overlay: the shop, the Counters, and the board you take into Combat.</summary>
public class RecruitTests
{
    // Our player is entity 8, PlayerID 3; Bob's dummy player is entity 9, PlayerID 11. The shop offers two minions and a Tavern spell,
    // created out of order, and we have one minion in play.
    static string FirstTurn(string gameType = "GT_BATTLEGROUNDS") => $"""
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=GAME_SEED value=5
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=11 GameAccountId=[hi=0 lo=0]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 22:17:30.0 GameState.DebugPrintGame() - BuildNumber=258741
        D 22:17:30.0 GameState.DebugPrintGame() - GameType={gameType}
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=11, PlayerName=The Innkeeper
        D 22:17:40.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=1
        {Card(102, "BG27_000", player: 11, position: 2, attack: 2, health: 2)}
        {Card(101, "BG36_763", player: 11, position: 1, attack: 5, health: 5)}
        {Card(103, "BG28_168", player: 11, position: 3, type: "BATTLEGROUND_SPELL")}
        {Card(90, "BG37_180", player: 3, position: 1, attack: 3, health: 1)}
        """;

    // A card as the game creates it, and as the client then shows it.
    static string Card(int id, string card, int player, int position, int attack = 0, int health = 0, string type = "MINION") =>
        LogCard(id, card, player, position, attack, health, type) + $"""

        D 22:17:40.0 PowerTaskList.DebugPrintPower() -     FULL_ENTITY - Updating [entityName=Some Card id={id} zone=PLAY zonePos={position} cardId={card} player={player}] CardID={card}
        D 22:17:40.0 PowerTaskList.DebugPrintPower() -         tag=CONTROLLER value={player}
        D 22:17:40.0 PowerTaskList.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:17:40.0 PowerTaskList.DebugPrintPower() -         tag=ZONE_POSITION value={position}
        """;

    static string LogCard(int id, string card, int player, int position, int attack = 0, int health = 0, string type = "MINION") => $"""
        D 22:17:40.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=CONTROLLER value={player}
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=CARDTYPE value={type}
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=ATK value={attack}
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=HEALTH value={health}
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:17:40.0 GameState.DebugPrintPower() -         tag=ZONE_POSITION value={position}
        """;

    const string Combat = "D 22:18:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1";

    static string Client(string entity, string tag, int value) => $"D 22:18:00.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity={entity} tag={tag} value={value}";

    [Fact]
    public void TheShopHoldsItsCardsLeftToRight()
    {
        Assert.Equal(["BG36_763", "BG27_000", "BG28_168"], Replay(FirstTurn()).Game!.Shop);
    }

    [Fact]
    public void ACardLeavesTheShopOnceTheClientShowsThatYouBoughtItAndTheShopIsEmptyInCombat()
    {
        const string Bought = """
            D 22:17:50.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=101 tag=CONTROLLER value=3
            D 22:17:50.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=101 tag=ZONE value=HAND
            D 22:17:50.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=102 tag=ZONE_POSITION value=1
            D 22:17:50.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=103 tag=ZONE_POSITION value=2
            """;
        var tracker = Replay(FirstTurn(), Bought);
        Assert.Equal(["BG36_763", "BG27_000", "BG28_168"], tracker.Game!.Shop);

        tracker.Replay(Bought.Replace("GameState", "PowerTaskList"));
        Assert.Equal(["BG27_000", "BG28_168"], tracker.Game.Shop);

        // The dummy player also holds the opponent's minions.
        tracker.Replay(Combat, Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Card(201, "BG37_863", player: 11, position: 1, attack: 4, health: 6));
        Assert.Empty(tracker.Game.Shop);
    }

    [Fact]
    public void AShopCardThatTurnsIntoAnotherChangesOnceTheClientShowsIt()
    {
        const string Changed = "D 22:17:50.0 GameState.DebugPrintPower() - CHANGE_ENTITY - Updating Entity=[entityName=Some Card id=102 zone=PLAY zonePos=2 cardId=BG27_000 player=11] CardID=BG37_011";
        var tracker = Replay(FirstTurn(), Changed);
        Assert.Equal(["BG36_763", "BG27_000", "BG28_168"], tracker.Game!.Shop);

        tracker.Replay(Changed.Replace("GameState", "PowerTaskList"));
        Assert.Equal(["BG36_763", "BG37_011", "BG28_168"], tracker.Game.Shop);
    }

    [Fact]
    public void TheNextShopWaitsForTheClientToHaveShownTheCombat()
    {
        // GameState leaves the Combat and fills the next shop about a second into the fight.
        var tracker = Replay(FirstTurn(), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), LogCard(104, "BG37_863", player: 11, position: 1, attack: 4, health: 6));
        Assert.Empty(tracker.Game!.Shop);

        tracker.Replay(Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0), Card(104, "BG37_863", player: 11, position: 1, attack: 4, health: 6));
        Assert.Equal(["BG37_863"], tracker.Game.Shop);
    }

    static Pins Pinned(params string[] what)
    {
        var pins = new Pins();
        foreach (var one in what) pins.Toggle(one);
        return pins;
    }

    [Theory]
    [InlineData("0, 2", "BG36_763", "BG28_168")]
    [InlineData("0", "Pirate")]
    [InlineData("", "Murloc", "BG27_005")]
    public void PinnedCardsAndTribesAreMarkedInTheShop(string expected, params string[] pinned)
    {
        var tracker = Replay(FirstTurn());

        Assert.Equal(expected, string.Join(", ", Pinned(pinned).Marked(tracker.Game, tracker.Cards).Select(f => f.Place)));
    }

    [Fact]
    public void APinnedCardIsMarkedAsItsGoldenVersionToo()
    {
        var tracker = Replay(FirstTurn(), Card(104, "BG27_005_G", player: 11, position: 4, attack: 2, health: 8));

        Assert.Equal([(3, true)], Pinned("BG27_005").Marked(tracker.Game, tracker.Cards));
    }

    [Fact]
    public void APinnedCompMarksItsCoreCardsWhollyAndItsSupportCardsLess()
    {
        // The shop has Treasure Parrot, Iron Groundskeeper, Shiny Ring and a Golden Timecap'n Hooktail.
        var tracker = Replay(FirstTurn(), Card(104, "BG27_005_G", player: 11, position: 4, attack: 2, health: 8));
        Comp Comp(int id, string[] core, string[] support) => new(id, "Made up", "S", 1, null, [.. core.Select(c => tracker.Cards[c]!)], [.. support.Select(c => tracker.Cards[c]!)], "", "", "");
        var (first, second) = (Comp(1, ["BG36_763"], ["BG27_005", "BG28_168"]), Comp(2, ["BG28_168"], ["BG36_763"]));
        var pins = Pinned();

        pins.Toggle(first);
        Assert.Equal([(0, true), (2, false), (3, false)], pins.Marked(tracker.Game, tracker.Cards));

        // The strongest reason counts, whichever comes first.
        pins.Toggle(second);
        pins.Toggle("BG27_005");
        Assert.Equal([(0, true), (2, true), (3, true)], pins.Marked(tracker.Game, tracker.Cards));

        pins.Toggle(first);
        Assert.Equal((false, true), (pins.Contains(first), pins.Contains(second)));
        Assert.Equal([(0, false), (2, true), (3, true)], pins.Marked(tracker.Game, tracker.Cards));

        pins.Follow(tracker.Game);
        Assert.Empty(pins.Marked(tracker.Game, tracker.Cards));
    }

    [Fact]
    public void APinnedKeywordMarksTheCardsThatHaveItWhollyAndThoseThatInteractWithItLess()
    {
        // After the first three come Brann's Blessing, which is about Battlecries, and Mantid Queen, which has Venomous.
        var tracker = Replay(FirstTurn(), Card(104, "BG28_509", player: 11, position: 4, type: "BATTLEGROUND_SPELL"), Card(105, "BG22_402", player: 11, position: 5, attack: 5, health: 5));
        var pins = Pinned("Battlecry", "Venomous");
        Assert.Equal([(3, false), (4, true)], pins.Marked(tracker.Game, tracker.Cards));

        // The strongest reason counts.
        pins.Toggle("BG28_509");
        Assert.Equal([(3, true), (4, true)], pins.Marked(tracker.Game, tracker.Cards));
    }

    [Fact]
    public void NothingIsMarkedWhileTheGameOffersAChoiceOverTheShop()
    {
        var tracker = Replay(FirstTurn(), "D 22:17:50.0 GameState.DebugPrintEntityChoices() - id=2 Player=Me#1234 TaskList=1196 ChoiceType=GENERAL CountMin=1 CountMax=1");
        Assert.Empty(Pinned("Pirate").Marked(tracker.Game, tracker.Cards));

        tracker.Replay("D 22:17:55.0 GameState.SendChoices() - id=2 ChoiceType=GENERAL");
        Assert.Equal([(0, true)], Pinned("Pirate").Marked(tracker.Game, tracker.Cards));
    }

    [Fact]
    public void PinsEndWithTheirGame()
    {
        var pins = new Pins();
        var (game, next) = (Replay(FirstTurn()).Game, Replay(FirstTurn()).Game);
        pins.Follow(game);
        pins.Toggle("Pirate");
        pins.Toggle("BG28_168");
        pins.Toggle("BG28_168");
        pins.Follow(game);
        Assert.Equal((true, false), (pins.Contains("Pirate"), pins.Contains("BG28_168")));

        pins.Follow(next);
        Assert.False(pins.Contains("Pirate"));
    }

    [Fact]
    public void YourBoardIsKeptAsTheCombatBegan()
    {
        var tracker = Replay(FirstTurn(), Combat, "D 22:18:40.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=90 tag=ZONE value=GRAVEYARD");

        Assert.Equal([new Minion("BG37_180", 3, 1, Golden: false)], tracker.Game!.Board);
    }

    [Fact]
    public void ACounterShowsOnceItHasSomethingToTell()
    {
        var tracker = Replay(FirstTurn());
        Assert.Empty(tracker.Game!.Counters);

        tracker.Replay(
            Card(60, "TB_BaconShop_8p_Reroll_Button", player: 3, position: 0, type: "GAME_MODE_BUTTON"),
            Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 2),
            Client("Me#1234", "TAVERN_SPELL_HEALTH_INCREASE", 3),
            Client("Me#1234", "BACON_OLD_GOD_ATTACK", 8), Client("Me#1234", "BACON_OLD_GOD_HEALTH", 7),
            Client("[entityName=Refresh id=60 zone=PLAY zonePos=0 cardId=TB_BaconShop_8p_Reroll_Button player=3]", "BACON_FREE_REFRESH_COUNT", 2),
            Client("Me#1234", "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN", 1));

        Assert.Equal([new("Blood Gem", "+3/+1"), new("Tavern spells", "+0/+3"), new("Deity", "8/7"), new("Free Refreshes", "2"), new("Gold next turn", "+1")],
            tracker.Game.Counters);
    }

    // The game creates an enchantment on an entity, and the client shows it a moment later.
    static string Enchantment(int id, string card, int attached, int first, int second = 0) => $"""
        D 22:18:00.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=ENCHANTMENT
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=ATTACHED value={attached}
        D 22:18:00.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:00.0 PowerTaskList.DebugPrintPower() -     FULL_ENTITY - Updating {Shown(id, card)} CardID={card}
        D 22:18:00.0 PowerTaskList.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_1 value={first}
        D 22:18:00.0 PowerTaskList.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_2 value={second}
        {Zone(id, "PLAY")}
        """;

    static string Zone(int id, string zone) => $"D 22:18:00.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity={id} tag=ZONE value={zone}";

    static string Shown(int id, string card) => $"[entityName=Some Player Enchant [DNT] id={id} zone=PLAY zonePos=0 cardId={card} player=3]";

    [Fact]
    public void AnEnchantmentOnYouIsACounterToo()
    {
        var tracker = Replay(FirstTurn(), Enchantment(70, "BG_ShopBuff", attached: 8, 2, 1), Enchantment(71, "BG25_011pe", attached: 8, 6),
            Enchantment(72, "BG_TTN_401pe", attached: 8, 0), Enchantment(73, "BG25_011pe", attached: 9, 50), """
            D 22:18:00.0 PowerTaskList.DebugPrintPower() -     SHOW_ENTITY - Updating Entity=[entityName=UNKNOWN ENTITY [cardType=INVALID] id=90 zone=HAND zonePos=1 cardId= player=3] CardID=BG37_180
            D 22:18:00.0 PowerTaskList.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_1 value=40
            """);
        Assert.Equal([new("Shop minions", "+2/+1"), new("Undead", "+6/+0")], tracker.Game!.Counters);

        tracker.Replay(Client(Shown(71, "BG25_011pe"), "TAG_SCRIPT_DATA_NUM_1", 9), Client(Shown(72, "BG_TTN_401pe"), "TAG_SCRIPT_DATA_NUM_1", 3));
        Assert.Equal([new("Shop minions", "+2/+1"), new("Undead", "+9/+0"), new("Automatons summoned", "3")], tracker.Game.Counters);
    }

    [Fact]
    public void TheGoldOfNextTurnCountsWhatYourBoardGivesAndTheOverconfidencesYouCouldWin()
    {
        // An Accord-o-Tron on the board and one in the shop, and one magnetized to our minion.
        var tracker = Replay(FirstTurn(), Card(91, "BG26_147_G", player: 3, position: 2), Card(104, "BG26_147", player: 11, position: 4),
            Zone(90, "PLAY"), Zone(91, "PLAY"), Zone(104, "PLAY"), Enchantment(92, "BG26_147e", attached: 90, 1));
        Assert.Equal([new("Gold next turn", "+3")], tracker.Game!.Counters);

        tracker.Replay(Client("Me#1234", "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN", 1), Enchantment(93, "BG28_884e", attached: 8, 0), Enchantment(94, "BG28_884e", attached: 8, 0));
        Assert.Equal([new("Gold next turn", "+4 to +10")], tracker.Game.Counters);

        tracker.Replay(Zone(90, "GRAVEYARD"));
        Assert.Equal([new("Gold next turn", "+3 to +9")], tracker.Game.Counters);
    }

    [Fact]
    public void ACounterStaysUntilTheClientShowsThatItsEnchantmentIsGone()
    {
        // GameState goes through the whole Combat, which takes the enchantment away and puts back a copy, before the client has even started it.
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), Enchantment(70, "BG25_011pe", attached: 8, 6),
            "D 22:18:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=70 tag=ZONE value=REMOVEDFROMGAME", Zone(101, "SETASIDE"));
        Assert.Equal([new("Undead", "+6/+0")], tracker.Game!.Counters);

        tracker.Replay(Zone(70, "REMOVEDFROMGAME"));
        Assert.Empty(tracker.Game.Counters);
    }

    [Fact]
    public void InADuosCombatTheTeammatesEnchantmentsNeverShowAsYours()
    {
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), Enchantment(70, "BG25_011pe", attached: 8, 6), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1),
            Enchantment(80, "BG25_011pe", attached: 8, 50));
        Assert.Equal([new("Undead", "+6/+0")], tracker.Game!.Counters);

        tracker.Replay(Zone(80, "REMOVEDFROMGAME"), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        Assert.Equal([new("Undead", "+6/+0")], tracker.Game.Counters);
    }

    [Fact]
    public void ADeityStillAtItsStartingSizeAndTheOpponentsValuesAreNoCounters()
    {
        var tracker = Replay(FirstTurn(), Client("Me#1234", "BACON_OLD_GOD_ATTACK", 1), Client("Me#1234", "BACON_OLD_GOD_HEALTH", 1),
            Client("The Innkeeper", "TAVERN_SPELL_ATTACK_INCREASE", 5));

        Assert.Empty(tracker.Game!.Counters);
    }

    [Fact]
    public void InADuosCombatTheTeammatesValuesNeverShowAsYours()
    {
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 1),
            Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 9));
        Assert.Equal([new("Tavern spells", "+1/+0")], tracker.Game!.Counters);

        tracker.Replay(Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 2), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        Assert.Equal([new("Tavern spells", "+2/+0")], tracker.Game.Counters);
    }

    // GameState goes through the whole Combat at once: the values you are left with are there before the client shows any of it.
    static string Log(string entity, string tag, int value) => $"D 22:18:31.0 GameState.DebugPrintPower() - TAG_CHANGE Entity={entity} tag={tag} value={value}";

    [Fact]
    public void ABonusGrowsInACombatAsTheClientShowsIt()
    {
        var tracker = Replay(FirstTurn(), Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 1), Enchantment(70, "BG25_011pe", attached: 8, 6),
            Client("Me#1234", "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN", 1), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1),
            Log("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 3), Log("70", "TAG_SCRIPT_DATA_NUM_1", 8));
        Assert.Equal([new("Blood Gem", "+2/+1"), new("Undead", "+6/+0"), new("Gold next turn", "+1")], tracker.Game!.Counters);

        tracker.Replay(Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 2), Client(Shown(70, "BG25_011pe"), "TAG_SCRIPT_DATA_NUM_1", 8),
            Client("Me#1234", "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN", 2));
        Assert.Equal([new("Blood Gem", "+3/+1"), new("Undead", "+8/+0"), new("Gold next turn", "+1")], tracker.Game.Counters);

        tracker.Replay(Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        Assert.Equal([new("Blood Gem", "+3/+1"), new("Undead", "+8/+0"), new("Gold next turn", "+2")], tracker.Game.Counters);
    }

    [Fact]
    public void ABonusThatEndsWithTheCombatNeverShows()
    {
        var tracker = Replay(FirstTurn(), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 7), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1),
            Log("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 8), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 10));

        Assert.Equal([new("Tavern spells", "+8/+0")], tracker.Game!.Counters);
    }

    [Fact]
    public void ACounterDoesNotFallDuringACombat()
    {
        var tracker = Replay(FirstTurn(), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 7), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1),
            Log("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 7), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 4));

        Assert.Equal([new("Tavern spells", "+7/+0")], tracker.Game!.Counters);
    }

    // The teammate's hero, player 4's, that the client puts on our side for their board.
    static readonly string TeammatesHero = Card(200, "TB_BaconShop_HERO_01", player: 3, position: 0, type: "HERO") + """

        D 22:18:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=200 tag=PLAYER_ID value=4
        D 22:18:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=BACON_DUO_TEAMMATE_PLAYER_ID value=4
        """;

    [Fact]
    public void YourCountersHoldStillWhileYourTeammatesBoardFights()
    {
        // As in the real logs: our values go to 0, the teammate's come after their hero, and stay a moment after ours is back.
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), TeammatesHero, Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 3),
            Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Log("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 5),
            Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 0), Client("Me#1234", "HERO_ENTITY", 200), Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 9),
            Enchantment(80, "BG25_011pe", attached: 8, 50));
        Assert.Equal([new("Tavern spells", "+3/+0")], tracker.Game!.Counters);

        tracker.Replay(Client("Me#1234", "HERO_ENTITY", 20), Zone(80, "REMOVEDFROMGAME"), Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 0));
        Assert.Equal([new("Tavern spells", "+3/+0")], tracker.Game.Counters);

        tracker.Replay(Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 4));
        Assert.Equal([new("Tavern spells", "+4/+0")], tracker.Game.Counters);
    }

    // Client lines a moment later: what a board loses as it leaves goes in the very instant that it leaves.
    static string At(string time, params string[] lines) => string.Join('\n', lines).Replace("D 22:18:00.0 PowerTaskList", $"D {time} PowerTaskList");

    [Fact]
    public void WhileYourTeammatesBoardFightsTheirCountersShowUpAndGrow()
    {
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), TeammatesHero, Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 3), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1));
        Assert.False(tracker.Game!.TeammateOnScreen);
        Assert.Null(tracker.Game.TeammateCounters);

        tracker.Replay(Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 0), Client("Me#1234", "HERO_ENTITY", 200), Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 7),
            Client("Me#1234", "BACON_PLAYER_EXTRA_GOLD_NEXT_TURN", 2), Enchantment(80, "BG25_011pe", attached: 8, 50));
        Assert.True(tracker.Game.TeammateOnScreen);
        Assert.Equal([new("Blood Gem", "+8/+1"), new("Undead", "+50/+0")], tracker.Game.TeammateCounters!);

        tracker.Replay(At("22:18:05.0", Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 9)));
        Assert.Equal([new("Blood Gem", "+10/+1"), new("Undead", "+50/+0")], tracker.Game.TeammateCounters!);
        Assert.Equal([new("Tavern spells", "+3/+0")], tracker.Game.Counters);
    }

    [Fact]
    public void YourTeammatesLastCountersStayAfterTheirBoardLeavesWithoutWhatEndedWithTheCombat()
    {
        var tracker = Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), TeammatesHero, Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Client("Me#1234", "HERO_ENTITY", 200),
            Client("Me#1234", "TAVERN_SPELL_HEALTH_INCREASE", 6), Enchantment(80, "BG25_011pe", attached: 8, 50),
            At("22:18:05.0", Client("Me#1234", "TAVERN_SPELL_HEALTH_INCREASE", 4)),
            At("22:18:05.1", Client("Me#1234", "TAVERN_SPELL_HEALTH_INCREASE", 0), Zone(80, "REMOVEDFROMGAME"), Client("Me#1234", "HERO_ENTITY", 20)));
        Assert.False(tracker.Game!.TeammateOnScreen);
        Assert.Equal([new("Tavern spells", "+0/+4"), new("Undead", "+50/+0")], tracker.Game.TeammateCounters!);

        // A Combat that their board never enters tells nothing new.
        tracker.Replay(Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        Assert.Equal([new("Tavern spells", "+0/+4"), new("Undead", "+50/+0")], tracker.Game.TeammateCounters!);
    }

    [Fact]
    public void WhileYouLookAtYourTeammatesBoardItIsTheOneOnScreen()
    {
        bool? theirs = false;
        var tracker = new Tracker(CardsFixture, memory: new ScriptedMemory(teammate: () => theirs)).Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"), TeammatesHero);
        var pins = Pinned("Pirate");
        void Look(bool? now) { theirs = now; tracker.SeeBoardOnScreen(); }

        Look(true);
        Assert.Equal((true, null), (tracker.Game!.TeammateOnScreen, tracker.Game.TeammateCounters));
        Assert.Empty(pins.Marked(tracker.Game, tracker.Cards));

        // What the log says meanwhile is still about you.
        tracker.Replay(Client("Me#1234", "TAVERN_SPELL_ATTACK_INCREASE", 3));
        Assert.Equal([new("Tavern spells", "+3/+0")], tracker.Game.Counters);

        Look(false);
        Assert.False(tracker.Game.TeammateOnScreen);
        Assert.Equal([(0, true)], pins.Marked(tracker.Game, tracker.Cards));

        // A Combat brings your own board back, whatever you were looking at.
        Look(true);
        tracker.Replay(Client("GameEntity", "TURN", 2), Combat, Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1));
        tracker.SeeBoardOnScreen();
        Assert.False(tracker.Game.TeammateOnScreen);

        // Their Counters are those of the last Combat that showed them.
        tracker.Replay(Client("Me#1234", "HERO_ENTITY", 200), Client("Me#1234", "BACON_BLOODGEMBUFFATKVALUE", 7), At("22:18:05.0", Client("Me#1234", "HERO_ENTITY", 20)),
            Client("GameEntity", "TURN", 3), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        Look(true);
        Assert.Equal([new("Blood Gem", "+8/+1")], tracker.Game.TeammateCounters!);
        Assert.Equal((1, 2), (tracker.Game.TeammateCountersTurn, tracker.Game.Turn));
    }

    [Fact]
    public void WhenMemoryDoesNotTellWhoseBoardIsOnScreenItIsYoursAndMemoryIsLeftAloneUntilTheNextTurn()
    {
        var reads = 0;
        var memory = new ScriptedMemory(teammate: () => { reads++; throw new InvalidOperationException(); });
        var tracker = new Tracker(CardsFixture, memory: memory).Replay(FirstTurn("GT_BATTLEGROUNDS_DUO"));
        tracker.SeeBoardOnScreen();
        tracker.SeeBoardOnScreen();
        Assert.Equal((false, 1), (tracker.Game!.TeammateOnScreen, reads));

        tracker.Replay(Combat, Client("GameEntity", "BACON_IN_COMBAT_PHASE", 1), Client("GameEntity", "BACON_IN_COMBAT_PHASE", 0));
        tracker.SeeBoardOnScreen();
        Assert.Equal(2, reads);
    }

    [Fact]
    public void InSoloMemoryIsNotAskedWhoseBoardIsOnScreen()
    {
        var reads = 0;
        new Tracker(CardsFixture, memory: new ScriptedMemory(teammate: () => { reads++; return true; })).Replay(FirstTurn()).SeeBoardOnScreen();
        Assert.Equal(0, reads);
    }

    static Tracker Replay(params string[] excerpts) => new Tracker(CardsFixture, launchStart: new(2026, 12, 13, 22, 0, 0)).Replay(excerpts);
}
