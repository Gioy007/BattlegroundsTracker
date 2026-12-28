using System.Security.Cryptography;
using System.Text.Json;

namespace BgTracker;

/// <summary>A release of the tracker newer than the one that runs, with its installer as GitHub describes it (ADR 0005).</summary>
public sealed record Update(Version Version, string Installer, long Size, string Sha256)
{
    /// <summary>Where the installers go: %LOCALAPPDATA%\BattlegroundsTracker\updates.</summary>
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "updates");

    /// <summary>The latest release of this repo; null when it isn't newer than the running version, or GitHub can't tell.</summary>
    public static Update? Find(Version running, HttpClient http)
    {
        try
        {
            var answer = new MemoryStream();
            Get("https://api.github.com/repos/Gioy007/BattlegroundsTracker/releases/latest", answer, TimeSpan.FromSeconds(30), http);
            var release = JsonSerializer.Deserialize<Release>(answer.ToArray(), Json);
            if (!Version.TryParse(release?.TagName?.TrimStart('v'), out var version) || version <= running) return null;
            var installer = release.Assets?.FirstOrDefault(a => a.Name == "BattlegroundsTracker-Setup.exe");
            return installer is { Size: > 0, Digest: ['s', 'h', 'a', '2', '5', '6', ':', .. { Length: 64 } sha256] }
                && installer.BrowserDownloadUrl?.StartsWith("https://github.com/Gioy007/BattlegroundsTracker/releases/download/") == true
                ? new(version, installer.BrowserDownloadUrl, installer.Size, sha256) : null;
        }
        catch (Exception e) when (IsExpected(e)) { return null; }
    }

    /// <summary>
    /// The path of its installer, downloaded unless it is there already. Null when it can't be had whole, and for a day after this version was tried.
    /// </summary>
    public string? Download(string dir, HttpClient http)
    {
        try
        {
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(Named(dir, "tried")) < TimeSpan.FromDays(1)) return null;
            var installer = Named(dir, "exe");
            if (IsIntact(installer)) return installer;
            Directory.CreateDirectory(dir);
            var part = Named(dir, "part");
            using (var file = File.Create(part)) Get(Installer, file, TimeSpan.FromMinutes(30), http);
            if (IsIntact(part))
            {
                File.Move(part, installer, overwrite: true);
                return installer;
            }
            File.Delete(part);
        }
        catch (Exception e) when (IsExpected(e)) { }
        MarkTried(dir);
        return null;
    }

    /// <summary>Whether a file is the installer GitHub describes, byte for byte.</summary>
    public bool IsIntact(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            return file.Length == Size && Convert.ToHexString(SHA256.HashData(file)).Equals(Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (IsExpected(e)) { return false; }
    }

    /// <summary>Leaves this version alone for a day: one that fails would otherwise be tried again and again.</summary>
    public void MarkTried(string dir)
    {
        try { Directory.CreateDirectory(dir); File.WriteAllText(Named(dir, "tried"), ""); }
        catch (Exception e) when (IsExpected(e)) { }
    }

    /// <summary>Deletes what is left of the updates up to the running version.</summary>
    public static void CleanUp(string dir, Version running)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var file in Directory.GetFiles(dir))
            if (Version.TryParse(Path.GetFileNameWithoutExtension(file), out var version) && version <= running)
                try { File.Delete(file); }
                catch (Exception e) when (IsExpected(e)) { } // its Setup may still be closing: next time
    }

    string Named(string dir, string extension) => Path.Combine(dir, $"{Version}.{extension}");

    static void Get(string url, Stream to, TimeSpan patience, HttpClient http)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("BgTracker/1.0"); // GitHub turns down a request without one
        using var limit = new CancellationTokenSource(patience);
        // Only the headers: the client's own time limit is too short for a whole installer on a slow line.
        using var response = http.Send(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        response.EnsureSuccessStatusCode().Content.CopyToAsync(to, limit.Token).GetAwaiter().GetResult();
    }

    static bool IsExpected(Exception e) => e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException or JsonException;

    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    sealed record Release(string? TagName, Asset[]? Assets);
    sealed record Asset(string? Name, long Size, string? Digest, string? BrowserDownloadUrl);
}
