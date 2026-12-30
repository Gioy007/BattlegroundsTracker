using BgTracker;
using static CombatOddsLog;

public class CombatOddsTests
{
    // 10,000 simulations: 60% wins, 10% ties and 30% losses; a quarter of the wins and half of the losses knock someone out.
    static readonly CombatEstimate Estimate = new(Completed: 10_000, Wins: 6_000, Ties: 1_000, Losses: 3_000, KnocksOut: 1_500, KnockedOut: 1_500, Exact: false, [], [], LeastLoss: 9, WorstLoss: 15);
    static readonly CombatOdds Odds = new CombatOdds.Odds(Win: 60, Tie: 10, Loss: 30, KnocksOut: 15, KnockedOut: 15, Simulations: 10_000, LeastLoss: 9, WorstLoss: 15);

    [Fact]
    public async Task TheOddsAppearAfterACombatsFirstAttack()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1));
        Assert.Null(tracker.Game!.CombatOdds);

        await tracker.ReplayWithOdds(FirstAttack());
        Assert.Equal(Odds, tracker.Game.CombatOdds);
    }

    [Fact]
    public async Task TheOddsStayUpThroughTheRecruitTurnUntilTheNextCombatStarts()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate, new(10_000, 10_000, 0, 0, 0, 0, Exact: false, [], [])]));
        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());

        await tracker.ReplayWithOdds(RecruitTurn(2));
        Assert.Equal(Odds, tracker.Game!.CombatOdds);

        await tracker.ReplayWithOdds(CombatStart(turn: 2));
        Assert.Null(tracker.Game.CombatOdds);

        await tracker.ReplayWithOdds(FirstAttack(turn: 2));
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(tracker.Game.CombatOdds).Win);
    }

    // GameState ends the Game within a second of its last Combat's first attack, while the client shows that Combat for up to a minute more.
    [Fact]
    public async Task TheLastCombatsOddsStayOnScreenUntilTheClientHasShownTheGamesEnd()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack(), "D 22:18:46.9 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE");
        Assert.NotNull(tracker.Game!.Placement);
        Assert.Equal(Odds, tracker.GameOnScreen?.CombatOdds);

        tracker.Replay("D 22:19:40.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE");
        Assert.Null(tracker.GameOnScreen);
    }

    [Fact]
    public async Task AnEstimateThatEndsAfterTheNextCombatStartedNeverShowsAsThatCombatsOdds()
    {
        using var nextCombatStarted = new ManualResetEventSlim();
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate], beforeEstimate: nextCombatStarted.Wait));

        tracker.Replay(Lobby(), CombatStart(turn: 1), FirstAttack(), RecruitTurn(2), CombatStart(turn: 2));
        nextCombatStarted.Set();
        await tracker.CombatOddsEstimate;

        Assert.Null(tracker.Game!.CombatOdds);
    }

    [Fact]
    public async Task ABetterKnownSnapshotOfTheCombatBringsNewOdds()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([new(10_000, 10_000, 0, 0, 0, 0, Exact: false, [], []), Estimate]));
        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(tracker.Game!.CombatOdds).Win);

        await tracker.ReplayWithOdds("D 22:18:46.6 GameState.DebugPrintPower() - SHOW_ENTITY - Updating Entity=50 CardID=SECRET_A");

        Assert.Equal(Odds, tracker.Game.CombatOdds);
    }

    [Fact]
    public async Task CombatsBeforeTheTrackerStartedHaveNoOdds()
    {
        // The Combat on turn 1 began at 22:18:46, the one on turn 2 at 22:19:46.
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate]), liveFrom: new(2026, 12, 13, 22, 19, 0));

        // A card revealed on a live line doesn't bring odds to a Combat whose first attack is in the past.
        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack(), "D 22:19:01.0 GameState.DebugPrintPower() - SHOW_ENTITY - Updating Entity=50 CardID=SECRET_A");
        Assert.Null(tracker.Game!.CombatOdds);

        await tracker.ReplayWithOdds(CombatStart(turn: 2), FirstAttack(turn: 2));
        Assert.Equal(Odds, tracker.Game.CombatOdds);
    }

    [Fact]
    public async Task DuosOddsAppearOnceAQuarterOfASecondAfterTheFirstAttackAndNeverChange()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate, new(10_000, 10_000, 0, 0, 0, 0, Exact: false, [], [])]));

        // The first attack is logged at 22:18:46.5. A card revealed before the wait is over doesn't bring the odds sooner.
        await tracker.ReplayWithOdds(Lobby("GT_BATTLEGROUNDS_DUO"), CombatStart(turn: 1), FirstAttack(), CardRevealed("22:18:46.74"));
        Assert.Null(tracker.Game!.CombatOdds);

        await tracker.ReplayWithOdds("D 22:18:46.75 PowerTaskList.DebugPrintPower() - BLOCK_END");
        Assert.Equal(Odds, tracker.Game.CombatOdds);

        await tracker.ReplayWithOdds(CardRevealed("22:18:46.8"), CardRevealed("22:18:48.0"), RecruitTurn(2));
        Assert.Equal(Odds, tracker.Game.CombatOdds);

        await tracker.ReplayWithOdds(CombatStart(turn: 2), FirstAttack(turn: 2));
        Assert.Null(tracker.Game.CombatOdds);

        await tracker.ReplayWithOdds(RecruitTurn(3));
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(tracker.Game.CombatOdds).Win);
    }

    [Fact]
    public async Task ADuosCombatWhoseFirstAttackIsBeforeTheTrackerStartedHasNoOdds()
    {
        // The tracker starts between the first attack and the end of the wait.
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate]), liveFrom: new DateTime(2026, 12, 13, 22, 18, 46).AddSeconds(0.6));

        await tracker.ReplayWithOdds(Lobby("GT_BATTLEGROUNDS_DUO"), CombatStart(turn: 1), FirstAttack(), CardRevealed("22:18:46.7"), RecruitTurn(2));

        Assert.Null(tracker.Game!.CombatOdds);
    }

    static string CardRevealed(string time) => $"D {time} GameState.DebugPrintPower() - SHOW_ENTITY - Updating Entity=50 CardID=SECRET_A";

    [Theory]
    [InlineData(499, false)]
    [InlineData(500, true)]
    public async Task FewerThan500CompletedSimulationsAreTooFew(int completed, bool enough)
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([new(completed, completed, 0, 0, 0, 0, Exact: false, [], [])]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());

        Assert.Equal(enough ? new CombatOdds.Odds(100, 0, 0, 0, 0, completed) : new CombatOdds.TooFewSimulations(completed), tracker.Game!.CombatOdds);
    }

    [Fact]
    public async Task ACombatWithoutRandomnessIsCertainAfterASingleSimulation()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([new(1, 0, 0, 1, 0, 1, Exact: true, [], [])]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());

        Assert.Equal(new CombatOdds.Odds(Win: 0, Tie: 0, Loss: 100, KnocksOut: 0, KnockedOut: 100, Simulations: 1), tracker.Game!.CombatOdds);
    }

    [Fact]
    public async Task UnsupportedOddsNameTheCardsToBlameOnceEach()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate with
        {
            Unsupported = [new("Card A"), new("Card A"), new("New Card")],
            Absent = [new("New Card"), new("Card B")],
        }]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());

        Assert.Equal(["Card A", "New Card", "Card B"], Assert.IsType<CombatOdds.Unsupported>(tracker.Game!.CombatOdds).Cards);
    }

    [Fact]
    public async Task ACardThatTheGameHidesIsNotNamed()
    {
        var tracker = TrackerWith(new ScriptedOddsEngine([Estimate with
        {
            Unsupported = [new("Card A"), new("Secret A", "a secret"), new("Secret B", "a secret")],
            Absent = [new("Card B", "a hidden card")],
        }]));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack());

        Assert.Equal(["Card A", "a secret", "a hidden card"], Assert.IsType<CombatOdds.Unsupported>(tracker.Game!.CombatOdds).Cards);
    }

    // What an engine does when something in it breaks: at its creation, on a log line, or in an estimate.
    sealed class BrokenEngine(bool feedFails) : ICombatOddsEngine
    {
        public bool Feed(string line) => feedFails ? throw new InvalidOperationException("Can't read the line.") : line.Contains("BlockType=ATTACK");
        public CombatEstimate Estimate() => throw new InvalidOperationException("Can't simulate the Combat.");
    }

    [Theory]
    [InlineData("creation")]
    [InlineData("feed")]
    [InlineData("estimate")]
    public async Task ABrokenEngineLeavesTheOddsUnknownWhileTheRestOfTheGameIsTracked(string failing)
    {
        var tracker = new Tracker(newOddsEngine: () => failing == "creation"
            ? throw new FileNotFoundException("No card data.") : new BrokenEngine(feedFails: failing == "feed"));

        await tracker.ReplayWithOdds(Lobby(), CombatStart(turn: 1), FirstAttack(), RecruitTurn(2));

        Assert.Null(tracker.Game!.CombatOdds);
        Assert.Equal((2, 1), (tracker.Game.Turn, tracker.Game.Combat!.Turn));
    }

    static Tracker TrackerWith(ICombatOddsEngine engine, DateTime liveFrom = default) =>
        new(launchStart: new(2026, 12, 13, 22, 0, 0), liveFrom: liveFrom, newOddsEngine: () => engine);
}
