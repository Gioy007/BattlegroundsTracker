using BgTracker;
using static GameHistoryTests;

public class RatingTests : IDisposable
{
    readonly string gamesDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(gamesDir, recursive: true);

    [Fact]
    public void YourRatingBeforeAndAfterAGameIsSavedInItsRecord()
    {
        Replay(new ScriptedMemory(solo: 6500, after: 6568), Game(), Complete());

        var game = SavedGame();
        Assert.Equal((6500, 6568), (game.RatingBefore, game.RatingAfter));
    }

    // What the memory reader does when Hearthstone isn't running or an update moved its data.
    sealed class BrokenReader : IMemoryReader
    {
        public int? ReadRating(Mode mode) => throw new InvalidOperationException("Hearthstone is not running.");
        public int? ReadRatingAfterGame() => throw new ArgumentException("Field '_NewRating' does not exist.");
        public IReadOnlyList<int>? ReadLobbyTribes() => throw new InvalidOperationException("Hearthstone is not running.");
        public bool? ReadTeammateOnScreen() => throw new InvalidOperationException("Hearthstone is not running.");
        public string? ReadHoveredHero() => throw new InvalidOperationException("Hearthstone is not running.");
    }

    [Fact]
    public void WhenMemoryCantBeReadTheRatingIsUnknownAndTheGameIsStillSaved()
    {
        Replay(new BrokenReader(), Game(), Complete());

        var game = SavedGame();
        Assert.Equal(("HERO_B", 3, (int?)null, (int?)null), (game.Hero, game.Placement, game.RatingBefore, game.RatingAfter));
    }

    [Fact]
    public void AGameThatEndedBeforeTheTrackerStartedHasAnUnknownRating()
    {
        // Memory shows only the present: read now, it would give the Rating after every Game since.
        Replay(new ScriptedMemory(solo: 6700, after: 6700), liveFrom: new(2026, 12, 13, 22, 30, 0), Game(), Complete());

        var game = SavedGame();
        Assert.Equal(((int?)null, (int?)null), (game.RatingBefore, game.RatingAfter));
    }

    [Fact]
    public void AGameKnowsYourRatingBeforeItFromItsStart()
    {
        // With no Game saved this Session, it is the only Rating the overlay has.
        var tracker = new Tracker(memory: new ScriptedMemory(solo: 6500)).Replay(Game());

        Assert.Equal(6500, tracker.Game!.RatingBefore);
    }

    [Fact]
    public void ATrackerStartedDuringAGameStillReadsYourRatingBeforeIt()
    {
        // The Game began at 21:40 and ends at 22:02; the Rating doesn't change until it ends.
        Replay(new ScriptedMemory(solo: 6500, after: 6568), liveFrom: new(2026, 12, 13, 22, 0, 0), Game(), Complete());

        var game = SavedGame();
        Assert.Equal((6500, 6568), (game.RatingBefore, game.RatingAfter));
    }

    [Fact]
    public void TheSessionShowsPerModeYourRatingAtItsStartAndNow()
    {
        // Game 1 ended more than 12 hours before now: it isn't part of the Session. Memory can't be read now.
        Replay(new ScriptedMemory(solo: 6000, after: 6100), Game("1", start: "21:40:00.0", end: "22:00:00.0"), Complete("22:00:00.0"));
        Replay(new ScriptedMemory(solo: 6400, after: 6450), Game("2", start: "22:40:00.0", end: "23:00:00.0"), Complete("23:00:00.0"));
        Replay(new ScriptedMemory(solo: 6450, duos: 7000, after: 6950), Game("3", "GT_BATTLEGROUNDS_DUO", "23:10:00.0", "23:30:00.0"), Complete("23:30:00.0"));
        Replay(new ScriptedMemory(solo: 6450, after: 6520), Game("4", start: "23:35:00.0", end: "23:55:00.0"), Complete("23:55:00.0"));

        var session = History.Load(gamesDir, now: new(2026, 12, 14, 10, 30, 0)).Session;

        Assert.Equal(new Dictionary<Mode, (int?, int?)> { [Mode.Solo] = (6400, 6520), [Mode.Duos] = (7000, 6950) }, History.Ratings(session, new BrokenReader()));
    }

    [Fact]
    public void YourRatingNowIsTheLatestReadingFromMemory()
    {
        Replay(new ScriptedMemory(solo: 6400, after: 6450), Game("2", start: "22:40:00.0", end: "23:00:00.0"), Complete("23:00:00.0"));
        var session = History.Load(gamesDir, now: new(2026, 12, 14, 10, 30, 0)).Session;

        // The Rating moved on since that Game, say through one the tracker didn't see through.
        Assert.Equal((6400, 6480), History.Ratings(session, new ScriptedMemory(solo: 6480))[Mode.Solo]);
    }

    [Fact]
    public void ASessionWithoutGamesInAModeShowsYourRatingNowAsItsStart()
    {
        // Only Games change your Rating: in a Mode without any, the Session began where it is now.
        Assert.Equal(new Dictionary<Mode, (int?, int?)> { [Mode.Solo] = (6480, 6480), [Mode.Duos] = (7000, 7000) },
            History.Ratings([], new ScriptedMemory(solo: 6480, duos: 7000)));
    }

    [Fact]
    public void TheSessionRatingIsUnknownWhenItsGamesCouldNotReadIt()
    {
        Replay(new BrokenReader(), Game(), Complete());

        Assert.Equal(((int?)null, (int?)null), History.Ratings([SavedGame()], new BrokenReader())[Mode.Solo]);
    }

    GameRecord SavedGame() => Assert.Single(History.Load(gamesDir, now: new(2026, 12, 14, 1, 0, 0)).Session);

    void Replay(IMemoryReader ratings, params string[] excerpts) => Replay(ratings, liveFrom: default, excerpts);

    void Replay(IMemoryReader ratings, DateTime liveFrom, params string[] excerpts) =>
        new Tracker(gamesDir: gamesDir, launchStart: LaunchStart, memory: ratings, liveFrom: liveFrom).Replay(excerpts);
}
