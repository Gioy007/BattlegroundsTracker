/// <summary>
/// Synthetic Power.log excerpts of a Game's Combats, laid out as in the real logs and with what a combat odds engine
/// needs to read the boards. We are PlayerID 3 with 30 Health; the opponent has 30 Health too. Both are on Tier 2.
/// </summary>
static class CombatOddsLog
{
    /// <summary>A Game up to its hero pick.</summary>
    public static string Lobby(string gameType = "GT_BATTLEGROUNDS", int health = 30) => $"""
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=GAME
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_COMBAT_DAMAGE_CAP_ENABLED value=0
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=NEXT_OPPONENT_PLAYER_ID value=5
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=11 GameAccountId=[hi=0 lo=0]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 22:17:30.0 GameState.DebugPrintGame() - BuildNumber=258741
        D 22:17:30.0 GameState.DebugPrintGame() - GameType={gameType}
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=11, PlayerName=The Innkeeper
        D 22:17:40.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=BG22_HERO_001
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=HEALTH value={health}
        D 22:17:40.0 GameState.DebugPrintPower() -     tag=ZONE value=PLAY
        D 22:17:45.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 22:17:45.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=PLAYER_ID value=3
        D 22:17:45.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=83 tag=PLAYER_TECH_LEVEL value=2
        D 22:17:45.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=1
        """;

    /// <summary>A Combat up to its first attack, on a Battlegrounds turn: the opponent's hero enters, then the minions of both boards.</summary>
    public static string CombatStart(int turn, params string[] minions) => $"""
        D 22:{17 + turn}:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value={2 * turn}
        D 22:{17 + turn}:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={turn}13 CardID=TB_BaconShop_HERO_PH
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=30
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={turn}13 tag=PLAYER_ID value=5
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={turn}13 tag=PLAYER_TECH_LEVEL value=2
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=The Innkeeper tag=HERO_ENTITY value={turn}13
        D 22:{17 + turn}:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={turn}13 tag=BACON_COMBAT_PHASE_HERO value=1
        {string.Join('\n', minions)}
        """;

    /// <summary>A minion entering the Combat on turn 1: ours, or the opponent's. Its Tier is its card's when the log doesn't give it.</summary>
    public static string Minion(int id, bool ours, string card, int attack, int health, int position = 1) => $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value={(ours ? 3 : 11)}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value={attack}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value={health}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE_POSITION value={position}
        """;

    /// <summary>
    /// A secret of the opponent's entering the Combat on turn 1. As in the real logs, it is created with its card ID,
    /// then hidden before it moves to the opponent's side.
    /// </summary>
    public static string HiddenSecret(int id, string card) => $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=SPELL
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=SETASIDE
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=SECRET value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     HIDE_ENTITY - Entity={id} tag=ZONE value=SETASIDE
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={id} tag=CONTROLLER value=11
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={id} tag=SECRET value=1
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={id} tag=ZONE value=SECRET
        """;

    /// <summary>The first attack of a Combat, by minion 21 unless told otherwise.</summary>
    public static string FirstAttack(int turn = 1, int attacker = 21) => $"""
        D 22:{17 + turn}:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity={attacker} EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:{17 + turn}:46.5 GameState.DebugPrintPower() - BLOCK_END
        """;

    /// <summary>The hero left with minions strikes the other at the end of a Combat: ours (83) or the opponent's. As in the real logs, the block doesn't tell its target. The DAMAGE tag counts all the damage so far.</summary>
    public static string HeroStrike(int turn, bool ours, int damageTag)
    {
        var (attacker, defender) = ours ? ("83", $"{turn}13") : ($"{turn}13", "83");
        return $"""
            D 22:{17 + turn}:46.6 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity={attacker} EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
            D 22:{17 + turn}:46.6 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=PROPOSED_DEFENDER value={defender}
            D 22:{17 + turn}:46.6 GameState.DebugPrintPower() -     TAG_CHANGE Entity={defender} tag=DAMAGE value={damageTag}
            D 22:{17 + turn}:46.6 GameState.DebugPrintPower() - BLOCK_END
            """;
    }

    /// <summary>The end of a Combat and the start of the recruit turn after it, which the client shows seconds later.</summary>
    public static string RecruitTurn(int turn) => $"""
        D 22:{16 + turn}:47.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 22:{16 + turn}:47.1 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value={2 * turn - 1}
        D 22:{16 + turn}:59.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value={2 * turn - 1}
        D 22:{16 + turn}:59.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        """;
}
