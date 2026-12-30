using BgTracker;

public class TrackerTests
{
    // A whole Solo Game, from hero pick to final Placement.
    const string SoloGame = """
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=TURN value=1
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=NEXT_OPPONENT_PLAYER_ID value=5
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=11 GameAccountId=[hi=0 lo=0]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=11, PlayerName=The Innkeeper
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=81 CardID=HERO_A
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE value=HAND
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=83 CardID=HERO_B
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=HEALTH value=30
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE value=HAND
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=111 CardID=HERO_C
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=5
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Sylvanas id=83 zone=HAND zonePos=2 cardId=HERO_B player=3] tag=LINKED_ENTITY value=29
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=81 tag=ZONE value=GRAVEYARD
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=ZONE value=PLAY
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Sylvanas id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TECH_LEVEL value=2
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Tickatus id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=PLAYER_LEADERBOARD_PLACE value=2
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=199 CardID=HERO_C
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:17:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=199 tag=PLAYER_ID value=5
        D 22:17:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=The Innkeeper tag=HERO_ENTITY value=199
        D 22:17:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=199 tag=BACON_COMBAT_PHASE_HERO value=1
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=200 CardID=MINION_X
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ATK value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=HEALTH value=2
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:17:30.0 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion X id=200 zone=PLAY zonePos=1 cardId=MINION_X player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=DAMAGE value=5
        D 22:17:30.0 GameState.DebugPrintPower() - BLOCK_END
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=200 tag=ZONE value=REMOVEDFROMGAME
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=The Innkeeper tag=HERO_ENTITY value=50
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Sylvanas id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_LEADERBOARD_PLACE value=1
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        """;

    [Fact]
    public void ReplaysASoloGameFromHeroPickToPlacement()
    {
        var game = Replay(SoloGame)!;

        Assert.Equal(Mode.Solo, game.Mode);
        Assert.Equal(["HERO_A", "HERO_B"], game.HeroesOffered);
        Assert.Equal("HERO_B", game.Hero);
        Assert.Equal(2, game.Tier);
        Assert.Equal(new Combat(1, "HERO_C"), game.Combat);
        Assert.Equal([new Minion("MINION_X", 3, 2, Golden: false)], game.LastSeenBoards[5].Minions);
        Assert.Equal(1, game.Placement);
    }

    [Theory]
    [InlineData("GT_BATTLEGROUNDS", Mode.Solo)]
    [InlineData("GT_BATTLEGROUNDS_DUO", Mode.Duos)]
    public void GameStartsInItsMode(string gameType, Mode mode)
    {
        var game = Replay($"""
            D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
            D 22:17:30.0 GameState.DebugPrintGame() - GameType={gameType}
            """);

        Assert.Equal(mode, game?.Mode);
    }

    [Fact]
    public void AGameOfAnyTypeIsOnFromItsStartUntilTheClientHasShownItsEnd()
    {
        var tracker = new Tracker();
        Assert.False(tracker.InAnyGame);

        tracker.Replay("""
            D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
            D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=1
            D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_RANKED
            """);
        Assert.True(tracker.InAnyGame);

        // GameState knows the end as soon as the last Combat is computed, long before the client has shown it.
        tracker.Replay("D 22:30:00.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE");
        Assert.True(tracker.InAnyGame);

        tracker.Replay("D 22:30:40.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE");
        Assert.False(tracker.InAnyGame);
    }

    [Fact]
    public void OtherGameTypesAreIgnored()
    {
        var game = Replay("""
            D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
            D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_RANKED
            """);

        Assert.Null(game);
    }

    // A Duos lobby: we are PlayerID 3, our teammate 4; Bob's dummy player (PlayerID 11) stands in for every opponent.
    const string DuosLobby = """
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUO_TEAMMATE_PLAYER_ID value=4
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=11 GameAccountId=[hi=0 lo=0]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=HERO_ENTITY value=50
        D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS_DUO
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=11, PlayerName=The Innkeeper
        D 22:17:30.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=50 CardID=TB_BaconShopBob_SKIN_F
        D 22:17:30.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:30.0 GameState.DebugPrintPower() -     tag=ZONE value=PLAY
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=111 CardID=HERO_C
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=5
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=112 CardID=HERO_D
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=6
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=113 CardID=HERO_E
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=7
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        """;

    // Offers HERO_A and HERO_B; we pick HERO_B (entity 83). When the pick is logged, HERO_A is already in the graveyard.
    const string HeroPick = """
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=49 CardID=TB_BaconShop_HERO_KelThuzad
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=81 CardID=HERO_A
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=HERO_B
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero A id=81 zone=HAND zonePos=1 cardId=HERO_A player=3] tag=ZONE value=GRAVEYARD
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=HAND zonePos=2 cardId=HERO_B player=3] tag=ZONE value=PLAY
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_ID value=3
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TECH_LEVEL value=1
        """;

    // Our teammate's Combat comes first: our Player's hero is briefly a copy of the teammate's hero, at their Tier.
    const string TeammateInCombatFirst = """
        D 22:19:35.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:19:36.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=1208 CardID=HERO_T
        D 22:19:36.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:19:36.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:19:36.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:19:36.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1208 tag=PLAYER_TECH_LEVEL value=4
        D 22:19:36.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1208 tag=PLAYER_ID value=4
        D 22:19:36.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=1208
        D 22:19:36.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1208 tag=BACON_COMBAT_PHASE_HERO value=1
        D 22:19:37.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 22:19:37.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        """;

    // Turn 1 Combat against PlayerID 5 (HERO_C): MINION_X 3/2 then a Golden MINION_Y 6/4, logged out of board order.
    const string CombatOnTurn1 = """
        D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=NEXT_OPPONENT_PLAYER_ID value=5
        D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 22:18:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=613 CardID=HERO_C
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=PLAYER_ID value=5
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=613
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=BACON_COMBAT_PHASE_HERO value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=616 CardID=MINION_Y
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value=6
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=4
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=PREMIUM value=1
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=2
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=617 CardID=MINION_X
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value=3
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=2
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=618 CardID=OUR_MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value=1
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=1
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion X id=617 zone=PLAY zonePos=1 cardId=MINION_X player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity=617 tag=DAMAGE value=1
        D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity=618 tag=ZONE value=GRAVEYARD
        D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END
        D 22:18:46.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=616 tag=ZONE value=REMOVEDFROMGAME
        D 22:18:46.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=617 tag=ZONE value=REMOVEDFROMGAME
        D 22:18:46.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=50
        D 22:18:46.9 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        """;

    [Fact]
    public void CombatKeepsTheOpponentsBoardAsItBegan()
    {
        var game = Replay(DuosLobby, HeroPick, CombatOnTurn1)!;

        Assert.Equal(new Combat(1, "HERO_C"), game.Combat);
        var board = game.LastSeenBoards[5];
        Assert.Equal(("HERO_C", 1), (board.Hero, board.Turn));
        Assert.Equal([new Minion("MINION_X", 3, 2, Golden: false), new Minion("MINION_Y", 6, 4, Golden: true)], board.Minions);
    }

    // Turn 1 Combat against PlayerID 5 (HERO_C), laid out as in the real logs: their hero and board come in one trigger block,
    // then Start of Combat effects run before the first attack. Ours sets MINION_X's Health to 1, their MINION_Y gives it +2 Attack.
    const string CombatWithStartOfCombatEffects = """
        D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=NEXT_OPPONENT_PLAYER_ID value=5
        D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 22:18:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:18:46.2 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=[entityName=BaconShop8PlayerEnchant id=51 zone=PLAY zonePos=0 cardId=TB_BaconShop_8P_PlayerE player=3] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=-1 Target=0 SubOption=-1 TriggerKeyword=TAG_NOT_SET
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=613 CardID=HERO_C
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=PLAYER_ID value=5
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=613
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=617 CardID=MINION_X
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value=3
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=2
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=618 CardID=MINION_Y
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value=6
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=4
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=2
        D 22:18:46.2 GameState.DebugPrintPower() - BLOCK_END
        D 22:18:46.3 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=[entityName=Upper Hand id=70 zone=SECRET zonePos=0 cardId=BG28_573 player=3] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1 TriggerKeyword=OBJECTIVE
        D 22:18:46.3 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Minion X id=617 zone=PLAY zonePos=1 cardId=MINION_X player=11] tag=HEALTH value=1
        D 22:18:46.3 GameState.DebugPrintPower() - BLOCK_END
        D 22:18:46.4 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=[entityName=Minion Y id=618 zone=PLAY zonePos=2 cardId=MINION_Y player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=-1 Target=0 SubOption=-1 TriggerKeyword=TRIGGER_VISUAL
        D 22:18:46.4 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Minion X id=617 zone=PLAY zonePos=1 cardId=MINION_X player=11] tag=ATK value=5
        D 22:18:46.4 GameState.DebugPrintPower() - BLOCK_END
        D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion X id=617 zone=PLAY zonePos=1 cardId=MINION_X player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END
        """;

    [Fact]
    public void TheLastSeenBoardIsTakenBeforeStartOfCombatEffects()
    {
        var game = Replay(DuosLobby, HeroPick, CombatWithStartOfCombatEffects)!;

        Assert.Equal([new Minion("MINION_X", 3, 2, Golden: false), new Minion("MINION_Y", 6, 4, Golden: false)], game.LastSeenBoards[5].Minions);
    }

    [Fact]
    public void AnOpponentNotMetInCombatYetHasNoLastSeenBoard()
    {
        var game = Replay(DuosLobby, HeroPick, CombatOnTurn1)!;

        Assert.False(game.LastSeenBoards.ContainsKey(7));
    }

    // Turn 3 Combat against the team of PlayerIDs 5 (HERO_C) and 6 (HERO_D): HERO_C's board is wiped, then HERO_D's enters.
    const string CombatAgainstTeamOnTurn3 = """
        D 22:20:37.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=NEXT_OPPONENT_PLAYER_ID value=5
        D 22:20:37.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=6
        D 22:20:37.6 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:20:37.7 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=1213 CardID=HERO_C
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:20:37.7 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1213 tag=PLAYER_ID value=5
        D 22:20:37.7 GameState.DebugPrintPower() -     TAG_CHANGE Entity=AnotherName tag=HERO_ENTITY value=1213
        D 22:20:37.7 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1213 tag=BACON_COMBAT_PHASE_HERO value=1
        D 22:20:37.7 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=1214 CardID=MINION_Z
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=ATK value=10
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=HEALTH value=10
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:20:37.7 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:20:37.8 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion Z id=1214 zone=PLAY zonePos=1 cardId=MINION_Z player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:20:37.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1214 tag=DAMAGE value=10
        D 22:20:37.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1214 tag=ZONE value=GRAVEYARD
        D 22:20:37.8 GameState.DebugPrintPower() - BLOCK_END
        D 22:20:38.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=1291 CardID=HERO_D
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:20:38.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1291 tag=PLAYER_ID value=6
        D 22:20:38.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=AnotherName tag=HERO_ENTITY value=1291
        D 22:20:38.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1291 tag=BACON_COMBAT_PHASE_HERO value=1
        D 22:20:38.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=1292 CardID=MINION_W
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=ATK value=2
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=HEALTH value=5
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:20:38.0 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
        D 22:20:38.1 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion W id=1292 zone=PLAY zonePos=1 cardId=MINION_W player=11] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:20:38.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1292 tag=DAMAGE value=3
        D 22:20:38.1 GameState.DebugPrintPower() - BLOCK_END
        D 22:20:38.3 GameState.DebugPrintPower() -     TAG_CHANGE Entity=1292 tag=ZONE value=REMOVEDFROMGAME
        D 22:20:38.3 GameState.DebugPrintPower() -     TAG_CHANGE Entity=AnotherName tag=HERO_ENTITY value=50
        D 22:20:38.4 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        """;

    const string TheClientShowsHeroDEnter = "D 22:21:02.0 PowerTaskList.DebugPrintPower() -         TAG_CHANGE Entity=AnotherName tag=HERO_ENTITY value=1291 ";

    [Fact]
    public void NextCombatAgainstAnOpponentReplacesTheirBoard()
    {
        var game = Replay(DuosLobby, HeroPick, CombatOnTurn1, CombatAgainstTeamOnTurn3)!;

        var board = game.LastSeenBoards[5];
        Assert.Equal(3, board.Turn);
        Assert.Equal([new Minion("MINION_Z", 10, 10, Golden: false)], board.Minions);
    }

    [Fact]
    public void DuosCombatKeepsTheBoardsOfBothOpposingMembers()
    {
        var tracker = new Tracker().Replay(DuosLobby, HeroPick, CombatAgainstTeamOnTurn3);
        var game = tracker.Game!;

        // GameState has the whole Combat at once: HERO_D's board, and that it had to enter, wait for the client to show it.
        Assert.Equal(new Combat(3, "HERO_C"), game.Combat);
        Assert.Equal(["HERO_C"], game.LastSeenBoards.Values.Select(b => b.Hero));

        tracker.Replay(TheClientShowsHeroDEnter);
        Assert.Equal(["HERO_C", "HERO_D"], game.LastSeenBoards.Values.Select(b => b.Hero).Order());
        Assert.Equal([new Minion("MINION_W", 2, 5, Golden: false)], game.LastSeenBoards[6].Minions);
    }

    [Theory]
    [InlineData(8, 5, "8/5")]
    [InlineData(1, 1, null)] // still at its starting size
    public void ALastSeenBoardComesWithTheOpponentsDeity(int attack, int health, string? deity)
    {
        // As in the real logs, the size comes right after the hero, and is taken back when they leave.
        const string Enters = "    TAG_CHANGE Entity=The Innkeeper tag=HERO_ENTITY value=199", Leaves = "TAG_CHANGE Entity=The Innkeeper tag=HERO_ENTITY value=50";
        const string Line = "D 22:17:30.0 GameState.DebugPrintPower() - ";
        static string Size(int attack, int health) => $"""

            {Line}TAG_CHANGE Entity=The Innkeeper tag=BACON_OLD_GOD_ATTACK value={attack}
            {Line}TAG_CHANGE Entity=The Innkeeper tag=BACON_OLD_GOD_HEALTH value={health}
            """;
        var game = Replay(SoloGame.Replace(Enters, Enters + Size(attack, health)).Replace(Leaves, Leaves + Size(0, 0)))!;

        Assert.Equal(deity, game.LastSeenBoards[5].Deity);
    }

    [Fact]
    public void AnOpponentMetInCombatWithAnEmptyBoardHasAnEmptyLastSeenBoard()
    {
        // With an empty board there is no attack: the Combat ends as soon as it starts.
        var game = Replay(DuosLobby, HeroPick, """
            D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=NEXT_OPPONENT_PLAYER_ID value=7
            D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
            D 22:18:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=613 CardID=HERO_E
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=PLAYER_ID value=7
            D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=613
            D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=BACON_COMBAT_PHASE_HERO value=1
            D 22:18:46.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=50
            D 22:18:46.9 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
            """)!;

        var board = game.LastSeenBoards[7];
        Assert.Equal(("HERO_E", 1), (board.Hero, board.Turn));
        Assert.Empty(board.Minions);
        Assert.Single(game.LastSeenBoards);
    }

    [Fact]
    public void HeroPickIgnoresTheTeammatesCombatCopy()
    {
        var game = Replay(DuosLobby, HeroPick, TeammateInCombatFirst)!;

        Assert.Equal(["HERO_A", "HERO_B"], game.HeroesOffered);
        Assert.Equal("HERO_B", game.Hero);
    }

    [Fact]
    public void TierAndTriplesFollowOurHeroOnly()
    {
        var game = Replay(DuosLobby, HeroPick, """
            D 22:18:10.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TECH_LEVEL value=2
            D 22:18:20.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TRIPLES value=1
            """, TeammateInCombatFirst)!;

        Assert.Equal((2, 1), (game.Tier, game.Triples));
    }

    [Fact]
    public void TurnMovesOnWhenTheClientHasShownTheCombat()
    {
        var tracker = new Tracker().Replay(DuosLobby, HeroPick, "D 22:18:46.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=2", CombatOnTurn1);

        // GameState moves on as soon as the Combat is computed: showing it now would tell that we survived.
        tracker.Replay("D 22:18:46.9 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=3");
        Assert.Equal(1, tracker.Game!.Turn);

        tracker.Replay("D 22:19:20.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=3");
        Assert.Equal(2, tracker.Game.Turn);
    }

    // A Solo lobby: we are PlayerID 5 and pick HERO_B; three opponents, all created at place 1, then sorted, which the client shows seconds later.
    const string SoloLeaderboard = """
        D 16:48:04.0 GameState.DebugPrintPower() - CREATE_GAME
        D 16:48:04.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 16:48:04.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=5 GameAccountId=[hi=1 lo=2]
        D 16:48:04.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 16:48:04.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=5
        D 16:48:04.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=13 GameAccountId=[hi=0 lo=0]
        D 16:48:04.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 16:48:04.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=13
        D 16:48:04.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 16:48:04.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
        D 16:48:04.0 GameState.DebugPrintGame() - PlayerID=5, PlayerName=Me#1234
        D 16:48:04.0 GameState.DebugPrintGame() - PlayerID=13, PlayerName=The Innkeeper
        D 16:48:04.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=81 CardID=HERO_A
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=5
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 16:48:04.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=HERO_B
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=5
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 16:48:04.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 16:48:10.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=HAND zonePos=2 cardId=HERO_B player=5] tag=PLAYER_LEADERBOARD_PLACE value=1
        D 16:48:10.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=HAND zonePos=2 cardId=HERO_B player=5] tag=PLAYER_LEADERBOARD_PLACE value=1
        D 16:48:15.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=81 tag=ZONE value=GRAVEYARD
        D 16:48:15.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=ZONE value=PLAY
        D 16:48:15.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 16:48:15.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=PLAYER_ID value=5
        D 16:48:20.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=111 CardID=HERO_C
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=13
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=3
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_LEADERBOARD_PLACE value=1
        D 16:48:20.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=112 CardID=HERO_D
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=13
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=4
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_LEADERBOARD_PLACE value=1
        D 16:48:20.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=113 CardID=HERO_E
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=13
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=6
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
        D 16:48:20.0 GameState.DebugPrintPower() -     tag=PLAYER_LEADERBOARD_PLACE value=1
        D 16:48:21.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=13] tag=PLAYER_LEADERBOARD_PLACE value=2
        D 16:48:21.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=5] tag=PLAYER_LEADERBOARD_PLACE value=3
        D 16:48:21.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=13] tag=PLAYER_LEADERBOARD_PLACE value=4
        D 16:48:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=13] tag=PLAYER_LEADERBOARD_PLACE value=2
        D 16:48:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=5] tag=PLAYER_LEADERBOARD_PLACE value=3
        D 16:48:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=13] tag=PLAYER_LEADERBOARD_PLACE value=4
        """;

    [Fact]
    public void LeaderboardListsTheHeroesTopToBottomByPlace()
    {
        var game = Replay(SoloLeaderboard)!;

        Assert.Equal(["HERO_C", "HERO_D", "HERO_B", "HERO_E"], game.Leaderboard.Select(h => h.Hero));
        Assert.Equal([true, true, false, true], game.Leaderboard.Select(h => h.IsOpponent));
    }

    [Fact]
    public void LeaderboardShowsTheLastSeenBoardOfEachOpponentMetInCombatAndNoneForTheOthers()
    {
        // Turn 1 Combat against PlayerID 4 (HERO_D), who enters it as a combat copy of their hero.
        var game = Replay(SoloLeaderboard, """
            D 16:49:00.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=NEXT_OPPONENT_PLAYER_ID value=4
            D 16:49:00.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
            D 16:49:00.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
            D 16:49:00.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=613 CardID=HERO_D
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=13
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            D 16:49:00.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=PLAYER_ID value=4
            D 16:49:00.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=613
            D 16:49:00.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=613 tag=BACON_COMBAT_PHASE_HERO value=1
            D 16:49:00.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=616 CardID=MINION_Y
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=13
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=ATK value=6
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=HEALTH value=4
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=PREMIUM value=1
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=TAUNT value=1
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=DIVINE_SHIELD value=1
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=REBORN value=0
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            D 16:49:00.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value=1
            D 16:49:00.5 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=[entityName=Minion Y id=616 zone=PLAY zonePos=1 cardId=MINION_Y player=13] EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
            D 16:49:00.5 GameState.DebugPrintPower() - BLOCK_END
            D 16:49:00.8 GameState.DebugPrintPower() -     TAG_CHANGE Entity=SomeOpponent tag=HERO_ENTITY value=50
            D 16:49:00.9 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
            """)!;

        Assert.Equal(["HERO_C", "HERO_D", "HERO_B", "HERO_E"], game.Leaderboard.Select(h => h.Hero));
        var board = game.Leaderboard[1].Board!;
        Assert.Equal(1, board.Turn);
        Assert.Equal([new Minion("MINION_Y", 6, 4, Golden: true, MinionKeywords.Taunt | MinionKeywords.DivineShield)], board.Minions);
        Assert.Equal([null, null, null], new[] { 0, 2, 3 }.Select(i => game.Leaderboard[i].Board));
    }

    [Fact]
    public void TheLeaderboardIsSortedAgainWhenTheClientHasShownTheCombat()
    {
        // GameState has the places after the Combat as soon as it is computed: the client moves the portraits when it has shown it.
        var tracker = new Tracker().Replay(SoloLeaderboard, """
            D 16:49:00.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
            D 16:49:00.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
            D 16:49:00.8 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=13] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 16:49:00.8 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=13] tag=PLAYER_LEADERBOARD_PLACE value=4
            """);
        Assert.Equal(["HERO_C", "HERO_D", "HERO_B", "HERO_E"], tracker.Game!.Leaderboard.Select(h => h.Hero));

        tracker.Replay("""
            D 16:49:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=13] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 16:49:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=13] tag=PLAYER_LEADERBOARD_PLACE value=4
            """);
        Assert.Equal(["HERO_E", "HERO_D", "HERO_B", "HERO_C"], tracker.Game.Leaderboard.Select(h => h.Hero));
    }

    [Fact]
    public void TheHeroUnderTheCursorIsTheOneTheGameSaysOnceMemoryHasToldOne()
    {
        string? hovered = "";
        var reads = 0;
        var tracker = new Tracker(memory: new ScriptedMemory(hovered: () => { reads++; return hovered; })).Replay(SoloLeaderboard);
        string? Hover(string? hero, bool cursorOnPortrait = true) { hovered = hero; tracker.SeeHoveredHero(cursorOnPortrait); return tracker.Game!.HoveredHero; }

        Assert.Null(Hover("")); // nothing has shown yet that memory can tell
        Assert.Equal("HERO_D", Hover("HERO_D"));
        Assert.Equal("", Hover(""));
        Assert.Equal((3, "", 3), (reads, Hover("HERO_E", cursorOnPortrait: false), reads));

        // A read that fails isn't tried again before the next recruit turn.
        Assert.Null(Hover(null));
        Assert.Null(Hover("HERO_E"));
        Assert.Equal(4, reads);
        tracker.Replay("""
            D 16:49:00.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
            D 16:49:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
            """);
        Assert.Equal("HERO_E", Hover("HERO_E"));
    }

    [Fact]
    public void AHeroCopiedWhenItDiesKeepsItsSingleLeaderboardPortrait()
    {
        var game = Replay(SoloLeaderboard, """
            D 16:57:10.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=12912 CardID=HERO_B
            D 16:57:10.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=5
            D 16:57:10.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
            D 16:57:10.0 GameState.DebugPrintPower() -         tag=ZONE value=SETASIDE
            D 16:57:10.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=12912 tag=PLAYER_LEADERBOARD_PLACE value=3
            D 16:57:10.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=12912 tag=PLAYER_ID value=5
            D 16:57:10.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=12912 tag=COPIED_FROM_ENTITY_ID value=83
            D 16:57:10.0 PowerTaskList.DebugPrintPower() -         TAG_CHANGE Entity=12912 tag=PLAYER_LEADERBOARD_PLACE value=3
            """)!;

        Assert.Equal(["HERO_C", "HERO_D", "HERO_B", "HERO_E"], game.Leaderboard.Select(h => h.Hero));
    }

    [Fact]
    public void DuosLeaderboardKeepsTeammatesTogetherAndOurTeamIsNoOpponent()
    {
        // Teams by place: PlayerIDs 5 and 6 first, then us (3) with our teammate (4), then 7 and 8.
        var game = Replay(DuosLobby, HeroPick, """
            D 22:17:50.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=126 CardID=HERO_T
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=4
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:50.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=114 CardID=HERO_F
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=11
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=PLAYER_ID value=8
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=ZONE value=SETASIDE
            D 22:17:50.0 GameState.DebugPrintPower() -     tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_LEADERBOARD_PLACE value=2
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero F id=114 zone=SETASIDE zonePos=0 cardId=HERO_F player=11] tag=PLAYER_LEADERBOARD_PLACE value=3
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero T id=126 zone=SETASIDE zonePos=0 cardId=HERO_T player=11] tag=PLAYER_LEADERBOARD_PLACE value=2
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=11] tag=PLAYER_LEADERBOARD_PLACE value=3
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_LEADERBOARD_PLACE value=2
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero F id=114 zone=SETASIDE zonePos=0 cardId=HERO_F player=11] tag=PLAYER_LEADERBOARD_PLACE value=3
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero T id=126 zone=SETASIDE zonePos=0 cardId=HERO_T player=11] tag=PLAYER_LEADERBOARD_PLACE value=2
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero E id=113 zone=SETASIDE zonePos=0 cardId=HERO_E player=11] tag=PLAYER_LEADERBOARD_PLACE value=3
            """, TeammateInCombatFirst, CombatAgainstTeamOnTurn3, TheClientShowsHeroDEnter)!;

        Assert.Equal(["HERO_C", "HERO_D", "HERO_B", "HERO_T", "HERO_E", "HERO_F"], game.Leaderboard.Select(h => h.Hero));
        Assert.Equal([true, true, false, false, true, true], game.Leaderboard.Select(h => h.IsOpponent));
        Assert.Equal(new Combat(3, "HERO_C", Teammate: "HERO_T", OpponentTeammate: "HERO_D"), game.Combat);
        Assert.Equal([3, 3, null, null, null, null], game.Leaderboard.Select(h => h.Board?.Turn));
    }

    [Fact]
    public void TheTeammateWhoFightsFirstNextIsTheUpperOneOnceTheClientShowsIt()
    {
        // HERO_D and HERO_C are a team; the rest of the lobby has no place yet.
        var tracker = new Tracker().Replay(DuosLobby, HeroPick, """
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:51.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=PLAYER_LEADERBOARD_PLACE value=1
            D 22:17:58.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT value=1
            D 22:18:40.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT value=0
            D 22:18:40.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT value=1
            """);
        IEnumerable<string> Team() => tracker.Game!.Leaderboard.Select(h => h.Hero).Where(h => h is "HERO_C" or "HERO_D");
        Assert.Equal(["HERO_C", "HERO_D"], Team());

        tracker.Replay("""
            D 22:19:10.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero C id=111 zone=SETASIDE zonePos=0 cardId=HERO_C player=11] tag=BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT value=0
            D 22:19:10.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=[entityName=Hero D id=112 zone=SETASIDE zonePos=0 cardId=HERO_D player=11] tag=BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT value=1
            """);
        Assert.Equal(["HERO_D", "HERO_C"], Team());
    }

    static Game? Replay(params string[] excerpts) => new Tracker().Replay(excerpts).Game;
}
