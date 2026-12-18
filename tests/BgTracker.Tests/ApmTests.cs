using BgTracker;

public class ApmTests : IDisposable
{
    readonly string gamesDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(gamesDir, recursive: true);

    // Hero pick takes a minute, then turn 1's recruit phase lasts 30 seconds with 2 Actions.
    // Each Action is one option the client sends; the hero pick is a choice, not an Action.
    const string Turn1 = """
        D 20:00:00.0 GameState.DebugPrintPower() - CREATE_GAME
        D 20:00:00.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 20:00:00.0 GameState.DebugPrintPower() -         tag=GAME_SEED value=555
        D 20:00:00.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 20:00:00.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 20:00:00.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 20:00:00.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
        D 20:00:00.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 20:00:00.0 GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=HERO_B
        D 20:00:00.0 GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D 20:00:00.0 GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D 20:00:00.0 GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D 20:00:50.0 GameState.SendChoices() - id=1 ChoiceType=MULLIGAN
        D 20:00:59.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D 20:01:00.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=1
        D 20:01:05.0 GameState.SendOption() - selectedOption=4 selectedSubOption=-1 selectedTarget=289 selectedPosition=0
        D 20:01:10.0 GameState.SendOption() - selectedOption=1 selectedSubOption=-1 selectedTarget=0 selectedPosition=1
        D 20:01:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 20:01:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        D 20:01:30.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        """;

    // The server sends the whole Combat at once and ends it a second later; the client shows it until 20:02:00.
    // Turn 2's recruit phase then lasts 30 seconds with 4 Actions.
    const string Turn2 = """
        D 20:01:31.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=3
        D 20:01:31.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 20:02:00.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=3
        D 20:02:00.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0
        D 20:02:05.0 GameState.SendOption() - selectedOption=1 selectedSubOption=-1 selectedTarget=0 selectedPosition=0
        D 20:02:10.0 GameState.SendOption() - selectedOption=13 selectedSubOption=-1 selectedTarget=301 selectedPosition=0
        D 20:02:15.0 GameState.SendOption() - selectedOption=2 selectedSubOption=-1 selectedTarget=0 selectedPosition=0
        D 20:02:20.0 GameState.SendOption() - selectedOption=6 selectedSubOption=-1 selectedTarget=0 selectedPosition=2
        """;

    const string Combat2 = """
        D 20:02:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=TURN value=4
        D 20:02:30.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        """;

    static string Complete(string time) => $"""
        D {time} GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        """;

    [Fact]
    public void ApmCountsActionsOverRecruitTimeOnly()
    {
        // 6 Actions in 60 seconds of recruit time: neither the hero pick nor the Combats count.
        Assert.Equal(6, Replay(Turn1, Turn2, Combat2).Apm);
    }

    [Fact]
    public void ApmIsUnknownBeforeTheFirstCombat()
    {
        // Turn 1's recruit phase, up to its last Action.
        Assert.Null(Replay(string.Join('\n', Turn1.Split('\n').SkipLast(3))).Apm);
    }

    [Fact]
    public void ApmIsKnownFromTheFirstCombat()
    {
        Assert.Equal(4, Replay(Turn1).Apm);
    }

    [Fact]
    public void ASavedGameKeepsItsApm()
    {
        Replay(Turn1, Turn2, Combat2, Complete("20:02:45.0"));

        Assert.Equal(6, Assert.Single(History.Load(gamesDir, new(2026, 12, 18, 21, 0, 0)).Session).Apm);
    }

    [Fact]
    public void AGameEndingDuringRecruitCountsThatRecruitPhaseUpToTheEnd()
    {
        // Conceded 30 seconds into turn 2.
        Replay(Turn1, Turn2, Complete("20:02:30.0"));

        Assert.Equal(6, Assert.Single(History.Load(gamesDir, new(2026, 12, 18, 21, 0, 0)).Session).Apm);
    }

    [Fact]
    public void AGameSavedBeforeApmWasCountedHasNoApm()
    {
        File.WriteAllText(Path.Combine(gamesDir, "1.json"),
            """{"id":"1","mode":"Solo","start":"2026-12-18T20:00:00","end":"2026-12-18T20:20:00","build":258741,"hero":"HERO_B","placement":3,"tier":5,"triples":2}""");

        Assert.Null(Assert.Single(History.Load(gamesDir, new(2026, 12, 18, 21, 0, 0)).Session).Apm);
    }

    Game Replay(params string[] excerpts) => new Tracker(gamesDir: gamesDir, launchStart: new(2026, 12, 18, 19, 55, 0)).Replay(excerpts).Game!;
}
