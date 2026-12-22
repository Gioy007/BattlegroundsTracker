using BgTracker;

public class PowerLogTests : IDisposable
{
    readonly string logsDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(logsDir, recursive: true);

    /// <summary>A game launch: the game makes its folder as it starts, and its Power.log only at its first game.</summary>
    string Launch(string start, string? log = null)
    {
        var dir = Directory.CreateDirectory(Path.Combine(logsDir, $"Hearthstone_{start}")).FullName;
        var path = Path.Combine(dir, "Power.log");
        Directory.SetCreationTime(dir, PowerLog.LaunchStart(path));
        if (log != null) File.WriteAllText(path, log + "\n");
        return path;
    }

    sealed class LaunchOver : Exception;

    /// <summary>What the follower does until it tells that the log's launch is over.</summary>
    async Task<List<string>> FollowUntilTheLaunchIsOver(Action<string>? onLine = null)
    {
        var seen = new List<string>();
        await Assert.ThrowsAsync<LaunchOver>(() => Task.Run(() => PowerLog.Follow(logsDir, restart: seen.Add,
            feed: line => { seen.Add(line); onLine?.Invoke(line); }, launchOver: () => throw new LaunchOver())).WaitAsync(TimeSpan.FromSeconds(20)));
        return seen;
    }

    [Fact]
    public async Task ALogIsReadToItsEndBeforeANewerLaunchEndsItsOwn()
    {
        // Hearthstone was closed and started again, and no game has begun since: the last log still has Games to save.
        var log = Launch("2026_12_19_16_09_33", "its last line");
        Launch("2026_12_21_21_39_35");

        Assert.Equal([log, "its last line"], await FollowUntilTheLaunchIsOver());
    }

    [Fact]
    public async Task ALogThatGoesAwayEndsItsLaunch()
    {
        // Hearthstone Deck Tracker renames the log when Hearthstone closes.
        var log = Launch("2026_12_21_21_39_35", "its last line");

        Assert.Equal([log, "its last line"], await FollowUntilTheLaunchIsOver(_ => File.Move(log, log.Replace("Power.log", "Power_old.log"))));
    }

    [Fact]
    public void OnlyANewerLaunchEndsALaunch()
    {
        var older = Launch("2026_12_19_16_09_33", "a line");
        var newest = Launch("2026_12_21_21_39_35", "a line");
        Directory.CreateDirectory(Path.Combine(logsDir, "Something else"));

        Assert.True(PowerLog.LaunchIsOver(older));
        Assert.False(PowerLog.LaunchIsOver(newest));
    }
}
