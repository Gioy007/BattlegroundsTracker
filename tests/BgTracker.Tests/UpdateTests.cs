using System.Net;
using System.Security.Cryptography;
using System.Text;
using BgTracker;

public sealed class UpdateTests : IDisposable
{
    static readonly byte[] Setup = Encoding.UTF8.GetBytes("a made-up installer");
    static readonly Version Running = new(0, 11, 0, 0);

    readonly string dir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(dir, recursive: true);

    // GitHub's answer about the latest release, with what the tracker reads of it.
    static string Release(string tag = "v0.12.0", string name = "BattlegroundsTracker-Setup.exe", string? digest = null,
        string url = "https://github.com/Gioy007/BattlegroundsTracker/releases/download/v0.12.0/BattlegroundsTracker-Setup.exe") => $$"""
        {"tag_name":"{{tag}}","draft":false,"assets":[
          {"name":"notes.txt","size":3,"digest":null,"browser_download_url":"https://github.com/Gioy007/BattlegroundsTracker/releases/download/v0.12.0/notes.txt"},
          {"name":"{{name}}","size":{{Setup.Length}},"digest":"{{digest ?? "sha256:" + Convert.ToHexString(SHA256.HashData(Setup)).ToLowerInvariant()}}","browser_download_url":"{{url}}"}]}
        """;

    static Update? Find(string? answer, HttpStatusCode status = HttpStatusCode.OK) =>
        Update.Find(Running, new HttpClient(new FakeHttp(answer is null ? null : Encoding.UTF8.GetBytes(answer)) { Status = status }));

    [Fact]
    public void ANewerReleaseIsDownloadedOnce()
    {
        var update = Find(Release())!;
        Assert.Equal(new Version(0, 12, 0), update.Version);

        var http = new FakeHttp(Setup);
        var installer = update.Download(dir, new HttpClient(http))!;
        Assert.Equal(Setup, File.ReadAllBytes(installer));
        Assert.EndsWith(".exe", installer);

        Assert.Equal(installer, update.Download(dir, new HttpClient(http)));
        Assert.Equal(["https://github.com/Gioy007/BattlegroundsTracker/releases/download/v0.12.0/BattlegroundsTracker-Setup.exe"], http.Requests);
    }

    public static TheoryData<string?, HttpStatusCode> NothingToInstall => new()
    {
        { Release(tag: "v0.11.0"), HttpStatusCode.OK },
        { Release(tag: "v0.9.1"), HttpStatusCode.OK },
        { Release(tag: "nightly"), HttpStatusCode.OK },
        { Release(name: "Something-else.exe"), HttpStatusCode.OK },
        { Release(digest: ""), HttpStatusCode.OK },
        { Release(digest: "md5:0123"), HttpStatusCode.OK },
        { Release(url: "https://example.com/BattlegroundsTracker-Setup.exe"), HttpStatusCode.OK },
        { """{"message":"API rate limit exceeded"}""", HttpStatusCode.Forbidden },
        { "{}", HttpStatusCode.OK },
        { "null", HttpStatusCode.OK },
        { "<html>", HttpStatusCode.OK },
        { null, HttpStatusCode.OK },
    };

    [Theory, MemberData(nameof(NothingToInstall))]
    public void OnlyOurInstallerFromANewerReleaseCounts(string? answer, HttpStatusCode status) => Assert.Null(Find(answer, status));

    [Fact]
    public void ADownloadThatDoesntMatchIsThrownAwayAndLeftAloneForADay()
    {
        var update = Find(Release())!;
        Assert.Null(update.Download(dir, new HttpClient(new FakeHttp(Encoding.UTF8.GetBytes("a made-up INSTALLER")))));
        Assert.Empty(Directory.GetFiles(dir, "*.exe"));

        var http = new FakeHttp(Setup);
        Assert.Null(update.Download(dir, new HttpClient(http)));
        Assert.Empty(http.Requests);

        File.SetLastWriteTimeUtc(Assert.Single(Directory.GetFiles(dir)), DateTime.UtcNow.AddHours(-25));
        Assert.NotNull(update.Download(dir, new HttpClient(http)));
    }

    [Fact]
    public void AnInstallerChangedOnDiskIsNotIntact()
    {
        var update = Find(Release())!;
        var installer = update.Download(dir, new HttpClient(new FakeHttp(Setup)))!;
        Assert.True(update.IsIntact(installer));

        File.WriteAllText(installer, "a made-up INSTALLER");
        Assert.False(update.IsIntact(installer));
        File.Delete(installer);
        Assert.False(update.IsIntact(installer));
    }

    [Fact]
    public void AnUpdateThatWasTriedWaitsADayAndGoesOnceItRuns()
    {
        var update = Find(Release())!;
        var installer = update.Download(dir, new HttpClient(new FakeHttp(Setup)))!;
        update.MarkTried(dir);
        Assert.Null(update.Download(dir, new HttpClient(new FakeHttp(Setup))));

        Update.CleanUp(dir, Running);
        Assert.True(File.Exists(installer));
        Update.CleanUp(dir, new Version(0, 12, 0, 0));
        Assert.Empty(Directory.GetFiles(dir));
    }
}
