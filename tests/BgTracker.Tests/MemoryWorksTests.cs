using BgTracker;
using static GameHistoryTests;

/// <summary>When the tracker knows that memory can't be read, which the star's menu says.</summary>
public class MemoryWorksTests : IDisposable
{
    readonly string gamesDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(gamesDir, recursive: true);

    const string FirstCombat = """
        D 22:02:53.3 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=2
        D 22:02:53.3 GameState.DebugPrintPower() -     TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=1
        """;

    // Fails, answers nothing or works, as told, and counts the reads of the Lobby tribes.
    sealed class Memory : IMemoryReader
    {
        public string Now = "works";
        public int TribeReads;

        T? Read<T>(T value) => Now switch { "works" => value, "answers nothing" => default, _ => throw new ArgumentException("A field does not exist.") };

        public int? ReadRating(Mode mode) => Read<int?>(6500);
        public int? ReadRatingAfterGame() => Read<int?>(6568);
        public IReadOnlyList<int>? ReadLobbyTribes() { TribeReads++; return Read<IReadOnlyList<int>>([11, 14, 17, 20, 23]); }
        public bool? ReadTeammateOnScreen() => Read<bool?>(false);
        public string? ReadHoveredHero() => Read("");
    }

    [Theory]
    [InlineData("fails")]
    [InlineData("answers nothing")]
    public void MemoryThatCantBeReadIsKnownFromTheFirstCombatAndTheGamesEndUntilItWorksAgain(string reading)
    {
        var memory = new Memory { Now = reading };
        var tracker = Start(memory).Replay(Game());
        Assert.Equal((null, null), (tracker.LobbyTribesWork, tracker.RatingWorks));

        tracker.Replay(FirstCombat);
        Assert.Equal((false, null), (tracker.LobbyTribesWork, tracker.RatingWorks));

        tracker.Replay(Complete());
        Assert.Equal((false, false), (tracker.LobbyTribesWork, tracker.RatingWorks));

        memory.Now = "works";
        tracker.Replay(Game("2", start: "22:10:00.0", end: "22:30:00.0"));
        Assert.Equal((true, false), (tracker.LobbyTribesWork, tracker.RatingWorks));

        tracker.Replay(Complete("22:30:00.0"));
        Assert.Equal((true, true), (tracker.LobbyTribesWork, tracker.RatingWorks));
    }

    [Fact]
    public void ARatingThatCantBeReadAsTheGameStartsIsReadAsTheFirstCombatStarts()
    {
        var memory = new Memory { Now = "fails" };
        var tracker = Start(memory).Replay(Game());
        Assert.Null(tracker.Game!.RatingBefore);

        memory.Now = "works";
        tracker.Replay(FirstCombat);

        Assert.Equal(6500, tracker.Game!.RatingBefore);
    }

    [Fact]
    public void LobbyTribesThatComeAfterThePickAreReadAsTheFirstCombatStarts()
    {
        var memory = new Memory { Now = "answers nothing" };
        var tracker = Start(memory).Replay(Game());
        memory.Now = "works";
        tracker.Replay(FirstCombat);

        Assert.Equal((true, 5, 2), (tracker.LobbyTribesWork, tracker.Game!.LobbyTribes!.Count, memory.TribeReads));
    }

    [Theory]
    [InlineData("21:41:00", false)] // it was under way when the tracker started
    [InlineData("23:00:00", false)] // an old log
    [InlineData("21:38:00", true)] // spectated
    public void AGameThatIsntOursOrLiveFromItsStartRaisesNoAlarm(string liveFrom, bool spectated)
    {
        var tracker = Start(new Memory { Now = "fails" }, DateTime.Parse($"2026-12-13T{liveFrom}"));
        if (spectated) tracker.Replay("D 21:39:00.0 GameState.DebugPrintPower() - ================== Start Spectator Game ==================");
        tracker.Replay(Game(), FirstCombat, Complete());

        Assert.Equal((null, null), (tracker.LobbyTribesWork, tracker.RatingWorks));
    }

    [Fact]
    public void AGameWithoutARatingRaisesNoAlarmAboutIt()
    {
        var tracker = Start(new Memory { Now = "answers nothing" }).Replay(Game(gameType: "GT_BATTLEGROUNDS_FRIENDLY"), FirstCombat, Complete());

        Assert.Null(tracker.RatingWorks);
    }

    [Fact]
    public void WithoutAMemoryReaderThereIsNothingToSay()
    {
        var tracker = Start(null).Replay(Game(), FirstCombat, Complete());

        Assert.Equal((null, null), (tracker.LobbyTribesWork, tracker.RatingWorks));
    }

    Tracker Start(IMemoryReader? memory, DateTime liveFrom = default) => new(gamesDir: gamesDir, launchStart: LaunchStart, memory: memory, liveFrom: liveFrom);
}
