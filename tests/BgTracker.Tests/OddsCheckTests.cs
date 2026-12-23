using BgTracker;
using static CombatOddsLog;

public class OddsCheckTests
{
    static readonly string OurMinion = Minion(21, ours: true, "BG27_000", attack: 2, health: 2);

    [Fact]
    public void ACombatGetsItsOddsNextToHowItReallyEnded()
    {
        // Our 2/2 meets an empty board, so our hero strikes at once.
        var combat = Assert.Single(Check(Lobby(), CombatStart(turn: 1, OurMinion), HeroStrike(turn: 1, ours: true, damageTag: 5), RecruitTurn(2)));

        Assert.Equal(1, combat.Turn);
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(combat.Odds).Win);
        Assert.Equal(new CombatResult(Turn: 1, Damage: 5, LoserKnockedOut: false), combat.Result);
    }

    [Fact]
    public void EachCombatGetsItsOwnResult()
    {
        // We win on turn 1. On turn 2 our minion attacks and no hero strikes after it: a tie. The log ends before the Combat on turn 3 does.
        var combats = Check(Lobby(),
            CombatStart(turn: 1, OurMinion), HeroStrike(turn: 1, ours: true, damageTag: 5), RecruitTurn(2),
            CombatStart(turn: 2), FirstAttack(turn: 2), RecruitTurn(3),
            CombatStart(turn: 3), FirstAttack(turn: 3));

        Assert.Equal([new(1, 5, false), new(2, 0, false), null], combats.Select(c => c.Result));
        Assert.Equal([1, 2, 3], combats.Select(c => c.Turn));
        Assert.All(combats, c => Assert.IsType<CombatOdds.Odds>(c.Odds));
    }

    [Theory]
    [InlineData(true, 29, false)]
    [InlineData(true, 30, true)]
    [InlineData(false, 11, false)]
    [InlineData(false, 12, true)] // the rest of our Health
    public void DamageThatTakesAllTheHealthLeftKnocksTheHeroOut(bool weWin, int damage, bool knockedOut)
    {
        var minion = Minion(21, weWin, "BG27_000", attack: 2, health: 2);

        var combat = Assert.Single(Check(Lobby(health: 12), CombatStart(turn: 1, minion), HeroStrike(turn: 1, ours: weWin, damage)));

        Assert.Equal(new CombatResult(1, weWin ? damage : -damage, knockedOut), combat.Result);
    }

    [Fact]
    public void APlayerAlreadyOutOfTheGameIsNotKnockedOutAgain()
    {
        // As in the real logs, their hero is Kel'Thuzad with the damage that knocked the player out.
        var combatStart = CombatStart(turn: 1, OurMinion).Replace("TB_BaconShop_HERO_PH", "TB_BaconShop_HERO_KelThuzad")
            + "\nD 22:18:46.3 GameState.DebugPrintPower() - TAG_CHANGE Entity=113 tag=DAMAGE value=30";

        var combat = Assert.Single(Check(Lobby(), combatStart, HeroStrike(turn: 1, ours: true, damageTag: 73)));

        Assert.Equal(new CombatResult(1, 43, false), combat.Result);
        Assert.Equal(0, Assert.IsType<CombatOdds.Odds>(combat.Odds).KnocksOut);
    }

    [Fact]
    public void ADuosCombatIsCheckedToo()
    {
        // Our teammate's 9/9 beats both opponents. The recruit turn ends the wait for the odds.
        var combat = Assert.Single(Check(Lobby("GT_BATTLEGROUNDS_DUO"), DuosCombatStart([], [new("BG27_000", 9, 9)], [new("BG27_000", 1, 1)], [], teammateFirst: true),
            FirstAttack(attacker: 451), HeroStrike(1, attacker: 450, defender: 550, damageTag: 5), RecruitTurn(2)));

        Assert.Equal(Mode.Duos, combat.Mode);
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(combat.Odds).Win);
        Assert.Equal(new CombatResult(Turn: 1, Damage: 5, LoserKnockedOut: false), combat.Result);
    }

    [Fact]
    public void AHiddenCardToBlameHasItsRealName()
    {
        // In Solo a secret of the opponent's, and in Duos a minion of the opponents' Reserve board.
        var solo = Assert.Single(Check(Lobby(), CombatStart(turn: 1, OurMinion, HiddenSecret(41, "BG99_Secret_001")), FirstAttack(attacker: 83)));
        var duos = Assert.Single(Check(Lobby("GT_BATTLEGROUNDS_DUO"), DuosCombatStart([new("BG27_000", 9, 9)], [], [new("BG27_000", 1, 1)], [new("BG99_001", 1, 1)]),
            FirstAttack(attacker: 301), RecruitTurn(2)));

        Assert.Equal(["a secret"], Assert.IsType<CombatOdds.Unsupported>(solo.Odds).Cards);
        Assert.Equal(["BG99_Secret_001"], solo.ToBlame);
        Assert.Equal(["a hidden card"], Assert.IsType<CombatOdds.Unsupported>(duos.Odds).Cards);
        Assert.Equal(["BG99_001"], duos.ToBlame);
    }

    [Fact]
    public void ALineThatBreaksTheEngineLeavesTheRestOfTheGameUnknownAndTheRunGoesOn()
    {
        CinderEngine? engine = null;
        var check = new OddsCheck(() => TestHelpers.CardsFixture(), () => engine = new CinderEngine(File.ReadAllBytes("cards.json")));
        void Feed(params string[] excerpts) { foreach (var line in TestHelpers.Lines(excerpts)) check.Feed(line); }
        Feed(Lobby(), CombatStart(turn: 1, OurMinion), HeroStrike(turn: 1, ours: true, damageTag: 5), RecruitTurn(2), CombatStart(turn: 2), FirstAttack(turn: 2));

        // No line is known to break cinder, so the test frees the engine: like a broken one, it then fails every call.
        engine!.Dispose();
        Feed(RecruitTurn(3), CombatStart(turn: 3), FirstAttack(turn: 3), RecruitTurn(4));
        // The next Game gets a new engine.
        Feed(Lobby(), CombatStart(turn: 1, OurMinion), HeroStrike(turn: 1, ours: true, damageTag: 5));

        Assert.Equal([5, null, null, 5], check.Combats.Select(c => c.Result?.Damage));
        Assert.Equal([true, false, false, true], check.Combats.Select(c => c.Odds is not null));
    }

    /// <summary>The Combats of a log, checked with the real engine and the test card data.</summary>
    static IReadOnlyList<CheckedCombat> Check(params string[] excerpts)
    {
        var check = new OddsCheck(() => TestHelpers.CardsFixture(), () => new CinderEngine(File.ReadAllBytes("cards.json")));
        foreach (var line in TestHelpers.Lines(excerpts)) check.Feed(line);
        return check.Combats;
    }
}
