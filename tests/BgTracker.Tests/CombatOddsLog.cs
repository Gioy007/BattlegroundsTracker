/// <summary>
/// Synthetic Power.log excerpts of a Game's Combats, laid out as in the real logs and with what a combat odds engine
/// needs to read the boards. We are PlayerID 3 with 30 Health; the opponent has 30 Health too. Both are on Tier 2.
/// In Duos our teammate is PLAYER_ID 4 and the opponents are 5 and 6, all on Tier 2 with 30 Health.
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
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUO_TEAMMATE_PLAYER_ID value={(gameType == "GT_BATTLEGROUNDS_DUO" ? 4 : 0)}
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

    /// <summary>An enchantment on a card, entering the Combat on turn 1 after it. The amount is that of its effect.</summary>
    public static string Enchantment(int id, int on, bool ours, string card, int amount = 0) => $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value={(ours ? 3 : 11)}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=ENCHANTMENT
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATTACHED value={on}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_1 value={amount}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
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

    /// <summary>A minion of a player's board in a Duos Combat: its card, Attack and Health, and any other tags, such as "TAUNT value=1".</summary>
    public sealed record DuosMinion(string Card, int Attack, int Health, params string[] Tags)
    {
        /// <summary>An enchantment on it, with the amount of its effect.</summary>
        public (string Card, int Amount)? Enchantment { get; init; }
    }

    /// <summary>A card of a player's in a Duos Combat that is not on the board, with the zone it goes to when it enters. An enchantment is attached to the card before it. Other tags are as a minion's.</summary>
    public sealed record DuosCard(int Id, string Card, string Type, string Zone, params string[] Tags);

    /// <summary>
    /// A Duos Combat on turn 1 up to its first attack, laid out as docs/power-log.md tells: the other three boards are copied, then both
    /// Front boards enter. Our minions are 301, 302 and so on from left to right; those of player p enter as p51, p52 and so on.
    /// The log lacks the copy of a board that is null. <paramref name="otherCards"/> are those of player <paramref name="owner"/>.
    /// </summary>
    public static string DuosCombatStart(DuosMinion[] ours, DuosMinion[] teammates, DuosMinion[] opponents, DuosMinion[]? opponentsTeammates, bool teammateFirst = false,
        int owner = 0, params DuosCard[] otherCards) => $"""
        {string.Join('\n', ours.Select((m, i) => Minion(301 + i, ours: true, m.Card, m.Attack, m.Health, i + 1)))}
        D 22:18:46.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 22:18:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 22:18:46.1 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=3533 value=1
        {BoardCopy(5, opponents, owner == 5 ? otherCards : [])}
        {BoardCopy(4, teammates, owner == 4 ? otherCards : [])}
        {(opponentsTeammates is null ? "" : BoardCopy(6, opponentsTeammates, owner == 6 ? otherCards : []))}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=1453 value=1
        {(teammateFirst ? $"{OurBoardMovesTo("SETASIDE", ours.Length)}\n{Board(4, teammates)}" : "")}
        {Board(5, opponents)}
        {(owner == 5 ? string.Join('\n', otherCards.Select(Enters)) : "")}
        {BoardsComplete}
        """;

    /// <summary>A Reserve board other than ours takes over in the Duos Combat on turn 1. The minions of the board before it are dead: their entities.</summary>
    public static string ReserveEnters(int player, DuosMinion[] minions, params int[] dead) => $"""
        {Dead(dead)}
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=1453 value=1
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=3533 value=1
        D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity={(player == 4 ? 83 : 550)} tag=ZONE value=SETASIDE
        {Board(player, minions)}
        {BoardsComplete}
        """;

    /// <summary>Our board, a Reserve board of so many minions, takes over from our teammate's.</summary>
    public static string OurReserveEnters(int minions, params int[] dead) => $"""
        {Dead(dead)}
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=1453 value=1
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=3533 value=1
        D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity=450 tag=ZONE value=REMOVEDFROMGAME
        {OurBoardMovesTo("PLAY", minions)}
        {BoardsComplete}
        """;

    const string BoardsComplete = """
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=1453 value=0
        D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=3533 value=0
        """;

    static string Dead(int[] minions) => string.Join('\n', minions.Select(id => $"D 22:18:46.5 GameState.DebugPrintPower() - TAG_CHANGE Entity={id} tag=ZONE value=GRAVEYARD"));

    // The copies are ours to control, and stand aside. Unlike the minions in play, they have no position.
    static string BoardCopy(int player, DuosMinion[] minions, DuosCard[] otherCards) => $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={player}00 CardID=TB_BaconShop_HERO_PH
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=PLAYER_ID value={player}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=30
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=SETASIDE
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=PLAYER_TECH_LEVEL value=2
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={player}00 tag=BACON_COMBAT_PHASE_HERO value=1
        {string.Join('\n', otherCards.Select(c => $"""
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={c.Id} CardID={c.Card}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value={c.Type}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value={(c.Type == "ENCHANTMENT" ? "PLAY" : "SETASIDE")}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag={(c.Type == "ENCHANTMENT" ? $"ATTACHED value={c.Id - 1}" : $"SECRET value={(c.Zone == "SECRET" && c.Card != "BG_OldGod" ? 1 : 0)}")}
            {Tags(c.Tags)}
            """))}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=1453 value=1
        {string.Join('\n', minions.Select((m, i) => $"""
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={player}{i + 1:00} CardID={m.Card}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATK value={m.Attack}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value={m.Health}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=SETASIDE
            {TagsAndEnchantment(m, player * 100 + i + 1, ours: true)}
            """))}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=1453 value=0
        """;

    // A board enters as new entities: the hero, then the minions.
    static string Board(int player, DuosMinion[] minions) => $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={player}50 CardID=TB_BaconShop_HERO_PH
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value={(player == 4 ? 3 : 11)}
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=HEALTH value=30
        D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={player}50 tag=PLAYER_TECH_LEVEL value=2
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={player}50 tag=PLAYER_ID value={player}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={(player == 4 ? "Me#1234" : "The Innkeeper")} tag=HERO_ENTITY value={player}50
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={player}50 tag=BACON_COMBAT_PHASE_HERO value=1
        {string.Join('\n', minions.Select((m, i) => $"""
            {Minion(player * 100 + 51 + i, ours: player == 4, m.Card, m.Attack, m.Health, i + 1)}
            {TagsAndEnchantment(m, player * 100 + 51 + i, ours: player == 4)}
            """))}
        """;

    static string TagsAndEnchantment(DuosMinion minion, int id, bool ours) => $"""
        {Tags(minion.Tags)}
        {(minion.Enchantment is var (card, amount) ? Enchantment(id * 10, id, ours, card, amount) : "")}
        """;

    static string Tags(string[] tags) => string.Join('\n', tags.Select(tag => $"D 22:18:46.2 GameState.DebugPrintPower() -         tag={tag}"));

    // The copies of a player's other cards enter themselves. On the opponents' side the log hides them, and shows again only those in play.
    // An enchantment on a card in hand is hidden too, but stays ours to control.
    static string Enters(DuosCard card) => card.Type == "ENCHANTMENT" ? $"D 22:18:46.2 GameState.DebugPrintPower() -     HIDE_ENTITY - Entity={card.Id} tag=ZONE value=PLAY" : $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     HIDE_ENTITY - Entity={card.Id} tag=ZONE value=SETASIDE
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={card.Id} tag=CONTROLLER value=11
        {(card.Zone == "PLAY" ? $"""
            D 22:18:46.2 GameState.DebugPrintPower() -     SHOW_ENTITY - Updating Entity={card.Id} CardID={card.Card}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            """ : "")}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity={card.Id} tag=ZONE value={card.Zone}
        """;

    static string OurBoardMovesTo(string zone, int minions) => $"""
        {string.Join('\n', Enumerable.Range(301, minions).Prepend(83).Select(id => $"D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity={id} tag=ZONE value={zone}"))}
        D 22:18:46.5 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        """;

    /// <summary>The most damage a Combat can do to a hero; 0 for no cap, as the Lobby has it.</summary>
    public static string DamageCap(int cap) => cap == 0 ? "" : $"""
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_COMBAT_DAMAGE_CAP value={cap}
        D 22:18:46.2 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_COMBAT_DAMAGE_CAP_ENABLED value=1
        """;

    /// <summary>The first attack of a Combat, by minion 21 unless told otherwise.</summary>
    public static string FirstAttack(int turn = 1, int attacker = 21) => $"""
        D 22:{17 + turn}:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity={attacker} EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:{17 + turn}:46.5 GameState.DebugPrintPower() - BLOCK_END
        """;

    /// <summary>The hero left with minions strikes the other at the end of a Combat: ours (83) or the opponent's. As in the real logs, the block doesn't tell its target. The DAMAGE tag counts all the damage so far.</summary>
    public static string HeroStrike(int turn, bool ours, int damageTag) =>
        ours ? HeroStrike(turn, 83, int.Parse($"{turn}13"), damageTag) : HeroStrike(turn, int.Parse($"{turn}13"), 83, damageTag);

    /// <summary>The same strike, between the heroes given by entity.</summary>
    public static string HeroStrike(int turn, int attacker, int defender, int damageTag) => $"""
        D 22:{17 + turn}:46.6 GameState.DebugPrintPower() - BLOCK_START BlockType=ATTACK Entity={attacker} EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1
        D 22:{17 + turn}:46.6 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=PROPOSED_DEFENDER value={defender}
        D 22:{17 + turn}:46.6 GameState.DebugPrintPower() -     TAG_CHANGE Entity={defender} tag=DAMAGE value={damageTag}
        D 22:{17 + turn}:46.6 GameState.DebugPrintPower() - BLOCK_END
        """;

    /// <summary>The end of a Combat and the start of the recruit turn after it, which the client shows seconds later.</summary>
    public static string RecruitTurn(int turn) => $"""
        D 22:{16 + turn}:47.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 22:{16 + turn}:47.1 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value={2 * turn - 1}
        D 22:{16 + turn}:59.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value={2 * turn - 1}
        D 22:{16 + turn}:59.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        """;
}
