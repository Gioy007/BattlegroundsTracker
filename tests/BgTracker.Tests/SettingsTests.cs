using BgTracker;

public sealed class SettingsTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    string Saved => Path.Combine(dir, "BattlegroundsTracker", "settings.json");

    public void Dispose() => Directory.Delete(dir, recursive: true);

    [Fact]
    public void APanelYouHideStaysHiddenUntilYouShowItAgain()
    {
        Assert.Empty(Settings.Load(Saved).Hidden);

        Settings.Load(Saved).With("Counters", shown: false).Save(Saved);
        Assert.Equal(["Counters"], Settings.Load(Saved).Hidden);

        Settings.Load(Saved).With("Counters", shown: true).Save(Saved);
        Assert.Empty(Settings.Load(Saved).Hidden);
    }

    [Fact]
    public void TheTrackerStartsWithWindowsUntilYouTurnItOff()
    {
        Assert.True(Settings.Load(Saved).StartWithWindows);
        Directory.CreateDirectory(Path.GetDirectoryName(Saved)!);
        File.WriteAllText(Saved, """{"hidden":["Counters"]}"""); // from before there was a choice
        Assert.True(Settings.Load(Saved).StartWithWindows);

        (Settings.Load(Saved) with { StartWithWindows = false }).Save(Saved);
        Settings.Load(Saved).With("Session", shown: false).Save(Saved);
        Assert.False(Settings.Load(Saved).StartWithWindows);
        Assert.Equal(["Counters", "Session"], Settings.Load(Saved).Hidden.Order());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    public void ASettingsFileThatCantBeReadShowsEveryPanel(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Saved)!);
        File.WriteAllText(Saved, content);

        Assert.Empty(Settings.Load(Saved).Hidden);
    }
}
