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
    [InlineData(23, true)]
    [InlineData(24, false)]
    public void AReserveBoardThatNeverEntersAddsTheDamageOfTheMinionsThatFit(int health, bool knockedOut)
    {
        // Six minions survive, so only the leftmost of the Reserve board's three has room.
        // 23 damage: the hero's Tier 2, the six of Tier 3, and one more of Tier 3. The other two are of Tier 6.
        var estimate = EstimateOf(health, DuosCombatStart([Plain(1, 1)], [], [.. Enumerable.Repeat(Plain(10, 10), 6)],
            [Plain(1, 1), new("BG22_402", 1, 1), new("BG22_402", 1, 1)]), FirstAttack(attacker: 301));

        Assert.Equal(estimate.Completed, estimate.Losses);
        Assert.Equal(knockedOut ? estimate.Completed : 0, estimate.KnockedOut);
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

        Assert.Equal(["BG99_001", "BG99_002", "BG99_003", "BG99_004"], estimate.Absent.Select(c => c.Name).Order());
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
