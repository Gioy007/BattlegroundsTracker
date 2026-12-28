using BgTracker;
using static CombatOddsLog;

public class CinderEngineDuosTests
{
    /// <summary>An Iron Groundskeeper, which has no effect in Combat. Its Tier is 3.</summary>
    static DuosMinion Plain(int attack, int health) => new("BG27_000", attack, health);

    [Fact]
    public void AReserveBoardDecidesTheCombat()
    {
        // Our 1/1 falls to the 4/4, which our teammate's 10/10 then beats.
        var alone = EstimateOf(DuosCombatStart([Plain(1, 1)], [], [Plain(4, 4)], []), FirstAttack(attacker: 301));
        var together = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(10, 10)], [Plain(4, 4)], []), FirstAttack(attacker: 301));

        Assert.Equal(alone.Completed, alone.Losses);
        Assert.Equal(together.Completed, together.Wins);
    }

    [Fact]
    public void OurFrontBoardCanBeOurTeammates()
    {
        // The two 4-Attack minions kill each other, and our 1/1s are left. If ours went first, they would only
        // weaken the 4/4 to a 4/2, which our teammate's 4/1 would trade with: a tie.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1), Plain(1, 1)], [Plain(4, 1)], [Plain(4, 4)], [], teammateFirst: true), FirstAttack(attacker: 451));

        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void SurvivorsKeepTheirAttackOrder()
    {
        // Our 3/9 kills the 1/1, so our 10/1 attacks next: it leaves the 5/13 with 3 Health, and that dies on our 3/8.
        // If our 3/8 attacked again instead, the 5/13 could kill it and then trade with the 10/1: a tie.
        var estimate = EstimateOf(DuosCombatStart([Plain(3, 9), Plain(10, 1)], [], [Plain(1, 1)], [Plain(5, 13)]), FirstAttack(attacker: 301));

        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void SurvivorsDontGetAnotherStartOfCombat()
    {
        // At the first attack the Hopebringer is a 10/10, its Start of Combat done. The 1/1 leaves it a 10/9, which
        // trades with the 10/9 of the Reserve board: a tie. With its buff once more, it would win.
        var estimate = EstimateOf(DuosCombatStart([new("BG36_364", 10, 10)], [], [Plain(1, 1)], [Plain(10, 9)]), FirstAttack(attacker: 301));

        Assert.Equal(estimate.Completed, estimate.Ties);
    }

    [Fact]
    public void FireforgedEvokerGivesDragonsWhatItsTagsTell()
    {
        // Our 1/1 leaves the 4/4 with 3 Health. The Evoker, a Dragon itself, meets it as a 10/10 and wins. With the +2/+2 it starts from, it would tie.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [new("BG32_822", 1, 1, "TAG_SCRIPT_DATA_NUM_1 value=9", "TAG_SCRIPT_DATA_NUM_2 value=9")],
            [Plain(4, 4)], []), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void YamatoCannonDamagesTheEnemyMinionWithTheMostHealth()
    {
        // The 4/9 has 8 Health when the Battlecruiser enters, and 3 after the Cannon's 5 damage: the 4/5 wins. Without it they would tie.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [new("BG31_HERO_801pt", 4, 5) { Enchantment = ("BG31_HERO_801ptce", 5) }],
            [Plain(4, 9)], []), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void AMagnetizedTransportReactorsAuraIsOnlyStats()
    {
        // As in the real logs, the Reactor leaves its AURA tag on the minion.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [new("BG37_018", 9, 9, "AURA value=1") { Enchantment = ("BGDUO31_211e", 3) }],
            [Plain(4, 4)], []), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void TentacularSummonsItsTentacleWhenTheReserveBoardEnters()
    {
        // The 9/9 Tentacle beats what is left of the 4/9. The 1/1 alone would lose.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(4, 9)], [], owner: 4,
            otherCards: new DuosCard(410, "BG23_HERO_201p", "HERO_POWER", "PLAY", "TAG_SCRIPT_DATA_NUM_1 value=9")), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    // The hero power of our teammate, whose Reserve board is a 1/1. It took minion 999, which the log doesn't show.
    static readonly DuosCard LockAndLoad = new(410, "BG22_HERO_000p_Alt", "HERO_POWER", "PLAY", "TAG_SCRIPT_DATA_NUM_1 value=1", "TAG_SCRIPT_DATA_ENT_1 value=999");

    [Fact]
    public void LockAndLoadFiresARandomMinionOfTheTavernWhileTheLogDoesntTellWhich()
    {
        // The 1/2 is left with 1 Health, which any minion fired at it takes: our 1/1 is left. Without the shot the 1/1s would tie.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(1, 2)], [], owner: 4, otherCards: LockAndLoad), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Fact]
    public void LockAndLoadFiresNothingBeforeItHasTakenAMinion()
    {
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(1, 2)], [], owner: 4, otherCards: LockAndLoad with { Tags = [] }),
            FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Ties);
    }

    [Fact]
    public void LockAndLoadFiresTheMinionThatTheLogShowsLater()
    {
        // No minion of the Tavern on Tier 2 could beat the 9/50, as the 100/100 does.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(9, 50)], [], owner: 4, otherCards: LockAndLoad), FirstAttack(attacker: 301),
            Minion(998, ours: true, "BG27_000", attack: 100, health: 100), """
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=CREATOR value=410
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=COPIED_FROM_ENTITY_ID value=999
            D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END
            """);

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(estimate.Completed, estimate.Wins);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SneedsNewShredderSummonsFromAHandThatGotHiddenCardsDuringTheCombat(bool summoned)
    {
        // The 1/1 and the Shredder leave our 10/7 at 4 Health. A 6/3 with Divine Shield from the hand then beats it.
        // The log shows a hidden card only once it is summoned; the others had no more Health than that one.
        var estimate = EstimateOf(DuosCombatStart([Plain(10, 7)], [], [Plain(1, 1)], [new("BG21_HERO_030t", 2, 1, "DEATHRATTLE value=1")]), FirstAttack(attacker: 301),
            HiddenCardInHand(691), HiddenCardInHand(692), ReserveEnters(6, [new("BG21_HERO_030t", 2, 1, "DEATHRATTLE value=1")], dead: 551),
            summoned ? """
            D 22:18:46.5 GameState.DebugPrintPower() -     SHOW_ENTITY - Updating Entity=692 CardID=BG27_000
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=ATK value=6
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=HEALTH value=3
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=ZONE value=HAND
            D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END
            """ : "");

        Assert.Empty(estimate.Unsupported);
        Assert.Equal(summoned ? estimate.Completed : 0, estimate.Losses);
    }

    static string HiddenCardInHand(int id) => $"""
        D 22:18:46.5 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID=
        D 22:18:46.5 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.5 GameState.DebugPrintPower() -         tag=ZONE value=HAND
        """;

    [Fact]
    public void AReserveBoardCountsAsItEnteredOnceItHas()
    {
        // The Combat so far made our teammate's 1/1 a 10/10.
        string[] log = [DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(4, 4)], []), FirstAttack(attacker: 301)];

        var copied = EstimateOf(log);
        var entered = EstimateOf([.. log, ReserveEnters(4, [Plain(10, 10)], dead: 301)]);

        Assert.Equal(copied.Completed, copied.Losses);
        Assert.Equal(entered.Completed, entered.Wins);
    }

    [Theory]
    [InlineData(23, 0, 23)]
    [InlineData(24, 0, 23)]
    [InlineData(23, 15, 15)] // the game's cap on damage
    public void AReserveBoardThatNeverEntersAddsTheDamageOfTheMinionsThatFit(int health, int cap, int damage)
    {
        // Six minions survive, so only the leftmost of the Reserve board's three has room.
        // 23 damage: the hero's Tier 2, the six of Tier 3, and one more of Tier 3. The other two are of Tier 6.
        var estimate = EstimateOf(health, DuosCombatStart([Plain(1, 1)], [], [.. Enumerable.Repeat(Plain(10, 10), 6)],
            [Plain(1, 1), new("BG22_402", 1, 1), new("BG22_402", 1, 1)]), DamageCap(cap), FirstAttack(attacker: 301));

        Assert.Equal(estimate.Completed, estimate.Losses);
        Assert.Equal(damage, estimate.WorstLoss);
        Assert.Equal(damage >= health ? estimate.Completed : 0, estimate.KnockedOut);
    }

    [Fact]
    public void AnEmptyFrontBoardGivesWayBeforeTheFirstAttack()
    {
        // The 4/4s trade: our teammate's fights only once, although it is on the field at the first attack.
        var estimate = EstimateOf(DuosCombatStart([], [Plain(4, 4)], [Plain(4, 4)], []), ReserveEnters(4, [Plain(4, 4)]), FirstAttack(attacker: 451));

        Assert.Equal(estimate.Completed, estimate.Ties);
    }

    [Fact]
    public void CardsMissingFromTheCardDataAreFoundOnAllFourBoards()
    {
        var estimate = EstimateOf(DuosCombatStart([new("BG99_001", 1, 1)], [new("BG99_002", 1, 1)], [new("BG99_003", 1, 1)], [new("BG99_004", 1, 1)]),
            FirstAttack(attacker: 301));

        Assert.Equal([new("BG99_001"), new("BG99_002"), new("BG99_003"), new("BG99_004", "a hidden card")], estimate.Absent.OrderBy(c => c.Name));
    }

    [Theory]
    [InlineData(4, null, null)] // our teammate
    [InlineData(5, null, "a secret")] // the opponents' Front board
    [InlineData(6, "a hidden card", "a secret")] // their Reserve board
    public void WhatTheEngineCantModelIsNamedOnScreenOnlyWhenTheGameShowsIt(int player, string? card, string? secret)
    {
        // The engine doesn't know these cards, and the Deity lacks what it needs.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(4, 4)], [Plain(1, 1)], owner: player, otherCards: [
            new(player * 100 + 10, "BG99_HP_001", "HERO_POWER", "PLAY"),
            new(player * 100 + 11, "BG99_MagicItem_001", "BATTLEGROUND_TRINKET", "PLAY"),
            new(player * 100 + 12, "BG_OldGod", "SPELL", "SECRET"),
            new(player * 100 + 13, "BG99_Secret_001", "SPELL", "SECRET"),
        ]), FirstAttack(attacker: 301));

        Assert.Equal([new("BG99_HP_001", card), new("BG99_MagicItem_001", card), new("BG99_Secret_001", secret), new("Secret Deity", card)],
            estimate.Unsupported.OrderBy(c => c.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void WhatCantBePlacedOnTheOpponentsFrontBoardIsNotNamedOnScreen()
    {
        // An enchantment on the player could come from the hand or from the other opponent.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [], [Plain(4, 4)], []), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=590 CardID=BG99_001e
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=ENCHANTMENT
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATTACHED value=9
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """, FirstAttack(attacker: 301));

        Assert.Equal(new BlamedCard("BG99_001e", "a hidden card"), Assert.Single(estimate.Unsupported));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ASpellInHandIsNotToBlame(int player)
    {
        // As in the real logs, the spell's enchantment is in play and ours to control, whoever holds the spell. The engine doesn't know it.
        var estimate = EstimateOf(DuosCombatStart([Plain(1, 1)], [], [Plain(4, 4)], [], owner: player, otherCards: [
            new(player * 100 + 10, "BG28_168", "SPELL", "HAND"),
            new(player * 100 + 11, "BG99_001e", "ENCHANTMENT", "PLAY"),
        ]), FirstAttack(attacker: 301));

        Assert.Empty(estimate.Unsupported);
    }

    [Fact]
    public void AMinionOfTheOpponentsReserveBoardIsNotNamedOnScreenEvenOnceItEntered()
    {
        string[] log = [DuosCombatStart([Plain(4, 4)], [], [Plain(1, 1)], [new("BG99_001", 1, 1)]), FirstAttack(attacker: 301)];

        Assert.All([EstimateOf(log), EstimateOf([.. log, ReserveEnters(6, [new("BG99_001", 1, 1)], dead: 551)])],
            estimate => Assert.All(estimate.Absent.Concat(estimate.Unsupported), c => Assert.Equal(new("BG99_001", "a hidden card"), c)));
    }

    [Fact]
    public void WithoutAllFourBoardsThereIsNoEstimate()
    {
        var engine = EngineAfter(30, DuosCombatStart([Plain(1, 1)], [], [Plain(4, 4)], opponentsTeammates: null), FirstAttack(attacker: 301));

        Assert.Contains("four boards", Assert.Throws<InvalidOperationException>(engine.Estimate).Message);
    }

    [Fact]
    public void TheRealResultIsReadInDuosToo()
    {
        // Our teammate's board falls, and ours beats the opponents' two.
        string[] won = [DuosCombatStart([Plain(9, 9)], [Plain(1, 1)], [Plain(4, 4)], [Plain(1, 1)], teammateFirst: true), FirstAttack(attacker: 451),
            OurReserveEnters(1, dead: 451), ReserveEnters(6, [Plain(1, 1)], dead: 551)];
        // Our board falls, and our teammate's too.
        string[] lost = [DuosCombatStart([Plain(1, 1)], [Plain(1, 1)], [Plain(4, 4)], []), FirstAttack(attacker: 301), ReserveEnters(4, [Plain(1, 1)], dead: 301)];

        Assert.Equal(new CombatResult(Turn: 1, Damage: 5, LoserKnockedOut: false), ResultOf([.. won, HeroStrike(1, 83, 650, damageTag: 5)]));
        Assert.Equal(new CombatResult(Turn: 1, Damage: 30, LoserKnockedOut: true), ResultOf([.. won, HeroStrike(1, 83, 650, damageTag: 30)]));
        Assert.Equal(new CombatResult(Turn: 1, Damage: -5, LoserKnockedOut: false), ResultOf([.. lost, HeroStrike(1, 550, 450, damageTag: 5)]));
        Assert.Equal(new CombatResult(Turn: 1, Damage: 0, LoserKnockedOut: false), ResultOf([.. lost])); // no hero strikes
    }

    static CombatResult? ResultOf(string[] combat) => EngineAfter(30, [.. combat, RecruitTurn(2)]).ObservedResult();

    static CombatEstimate EstimateOf(params string[] combat) => EstimateOf(30, combat);

    static CombatEstimate EstimateOf(int health, params string[] combat) => EngineAfter(health, combat).Estimate();

    static CinderEngine EngineAfter(int health, params string[] combat)
    {
        var engine = new CinderEngine(File.ReadAllBytes("cards.json"));
        foreach (var line in TestHelpers.Lines([Lobby("GT_BATTLEGROUNDS_DUO", health), .. combat])) engine.Feed(line);
        return engine;
    }
}
