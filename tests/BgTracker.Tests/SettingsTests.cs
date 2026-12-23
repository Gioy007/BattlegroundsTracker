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
