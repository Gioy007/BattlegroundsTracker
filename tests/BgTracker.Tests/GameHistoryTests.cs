using BgTracker;

public class GameHistoryTests : IDisposable
{
    readonly string gamesDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(gamesDir, recursive: true);

    // A Game up to its last Combat: we pick HERO_B, reach Tier 5 with 2 triples and finish 3rd.
    internal static string Game(string seed = "397376243", string gameType = "GT_BATTLEGROUNDS", string start = "21:40:17.1", string end = "22:02:53.3") => $"""
        D {start} GameState.DebugPrintPower() - CREATE_GAME
        D {start} GameState.DebugPrintPower() -     GameEntity EntityID=7
        D {start} GameState.DebugPrintPower() -         tag=GAME_SEED value={seed}
        D {start} GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D {start} GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D {start} GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D {start} GameState.DebugPrintGame() - BuildNumber=258741
        D {start} GameState.DebugPrintGame() - GameType={gameType}
        D {start} GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D {start} GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=83 CardID=HERO_B
        D {start} GameState.DebugPrintPower() -     tag=CONTROLLER value=3
        D {start} GameState.DebugPrintPower() -     tag=CARDTYPE value=HERO
        D {start} GameState.DebugPrintPower() -     tag=ZONE value=HAND
        D {start} GameState.DebugPrintPower() - TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        D {start} GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TECH_LEVEL value=5
        D {start} GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_TRIPLES value=2
        D {end} GameState.DebugPrintPower() - TAG_CHANGE Entity=[entityName=Hero B id=83 zone=PLAY zonePos=0 cardId=HERO_B player=3] tag=PLAYER_LEADERBOARD_PLACE value=3
        """;

    // The log line that ends a Game; the game writes it with a trailing space.
    internal static string Complete(string end = "22:02:53.3") => $"""
        D {end} GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        D {end} PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=STATE value=COMPLETE
        """;

    internal static readonly DateTime SessionStart = new(2026, 12, 13, 21, 38, 0);

    [Fact]
    public void ACompletedGameIsSavedAsOneJsonFileNamedByItsSeed()
    {
        Replay(Game(), Complete());

        var file = Assert.Single(Directory.GetFiles(gamesDir));
        Assert.Equal("397376243.json", Path.GetFileName(file));
        Assert.Equal(
            """{"id":"397376243","mode":"Solo","start":"2026-12-13T21:40:17.1","end":"2026-12-13T22:02:53.3","build":258741,"hero":"HERO_B","placement":3,"tier":5,"triples":2,"apm":0,"ratingBefore":null,"ratingAfter":null}""",
            File.ReadAllText(file));
    }

    [Fact]
    public void AGameCrossingMidnightEndsOnTheNextDayOfItsSessionFolder()
    {
        var sessionStart = PowerLog.SessionStart(@"D:\Games\Hearthstone\Logs\Hearthstone_2026_12_13_22_42_02\Power.log");

        Replay(sessionStart, Game(start: "23:40:17.1", end: "00:02:53.3"), Complete("00:02:53.3"));

        var game = Assert.Single(History.Load(gamesDir, now: new(2026, 12, 14, 1, 0, 0)).Session);
        Assert.Equal((new DateTime(2026, 12, 13, 23, 40, 17, 100), new DateTime(2026, 12, 14, 0, 2, 53, 300)), (game.Start, game.End));
    }

    [Fact]
    public void TheSessionHoldsTheGamesEndedInTheLast12HoursThenOlderGamesFollowNewestFirst()
    {
        Replay(new DateTime(2026, 12, 13, 8, 0, 0),
            Game("1", start: "08:40:00.0", end: "09:00:00.0"), Complete("09:00:00.0"),
            Game("2", start: "21:40:00.0", end: "21:59:59.0"), Complete("21:59:59.0"),
            Game("3", start: "21:40:00.0", end: "22:00:00.0"), Complete("22:00:00.0"),
            Game("4", start: "23:10:00.0", end: "23:30:00.0"), Complete("23:30:00.0"));

        var (session, older) = History.Load(gamesDir, now: new(2026, 12, 14, 10, 0, 0));

        Assert.Equal(["4", "3"], session.Select(g => g.Id));
        Assert.Equal(["2", "1"], older.Select(g => g.Id));
    }

    [Fact]
    public void AGameTheLogNeverCompletesIsNotSaved()
    {
        // The game was closed mid-way through Game 1; Game 2 is played through to the end.
        Replay(Game("1"), Game("2"), Complete());

        Assert.Equal(["2.json"], Directory.GetFiles(gamesDir).Select(Path.GetFileName));
    }

    [Fact]
    public void AGameWhoseHeroPickWasNotSeenIsNotSaved()
    {
        var withoutPick = string.Join('\n', Game().Split('\n').Where(line => !line.Contains("HERO_ENTITY")));

        Replay(withoutPick, Complete());

        Assert.Empty(Directory.GetFiles(gamesDir));
    }

    [Fact]
    public void ReReadingALogNeitherDuplicatesNorRewritesAGame()
    {
        Replay(Game(), Complete());
        var file = Path.Combine(gamesDir, "397376243.json");
        var saved = (File.ReadAllText(file), File.GetLastWriteTimeUtc(file));

        Replay(Game(), Complete());

        Assert.Single(Directory.GetFiles(gamesDir));
        Assert.Equal(saved, (File.ReadAllText(file), File.GetLastWriteTimeUtc(file)));
    }

    [Fact]
    public void OtherGameTypesAreNotSaved()
    {
        Replay(Game(gameType: "GT_RANKED"), Complete());

        Assert.Empty(Directory.GetFiles(gamesDir));
    }

    [Fact]
    public void SpectatedGamesAreNotSaved()
    {
        Replay("""
            D 21:40:17.0 GameState.DebugPrintPower() - ================== Begin Spectating 1st player ==================
            D 21:40:17.0 GameState.DebugPrintPower() - ================== Start Spectator Game ==================
            """, Game("1"), Complete(), """
            D 22:10:00.0 GameState.DebugPrintPower() - ================== End Spectator Game ==================
            D 22:10:00.0 GameState.DebugPrintPower() - ================== End Spectator Mode ==================
            """, Game("2", start: "22:20:00.0", end: "22:40:00.0"), Complete("22:40:00.0"));

        Assert.Equal(["2.json"], Directory.GetFiles(gamesDir).Select(Path.GetFileName));
    }

    void Replay(params string[] excerpts) => Replay(SessionStart, excerpts);

    void Replay(DateTime sessionStart, params string[] excerpts)
    {
        var tracker = new Tracker(gamesDir: gamesDir, sessionStart: sessionStart);
        foreach (var line in string.Join('\n', excerpts).Split('\n')) tracker.Feed(line.TrimEnd('\r'));
    }
}
