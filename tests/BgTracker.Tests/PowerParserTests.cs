using BgTracker;

public class PowerParserTests
{
    const string Log = """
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
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=200 CardID=MINION_X
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ATK value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=HEALTH value=2
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:17:30.0 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity=200 EffectCardId= EffectIndex=0 Target=0 SubOption=-1
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=DAMAGE value=5
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Sylvanas id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_LEADERBOARD_PLACE value=1
        D 22:17:30.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        """;

    [Fact]
    public void ReportsPickTierCombatAndPlacement()
    {
        var events = new List<string>();
        var parser = new PowerParser(events.Add);
        foreach (var line in Log.Split('\n')) parser.Feed(line.TrimEnd('\r'));

        Assert.Equal(
        [
            "Partita GT_BATTLEGROUNDS",
            "Eroi offerti: HERO_A, Sylvanas",
            "Eroe scelto: Sylvanas",
            "Tier 2",
            "Turno 1: combattimento contro Tickatus",
            "  board avversario: MINION_X 3/2",
            "Fine combattimento: vita 25, armatura 0",
            "Fine partita: posizione 1",
        ], events);
    }
}
