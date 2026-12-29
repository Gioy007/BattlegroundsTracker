using System.Net;

namespace BgTracker;

/// <summary>A file of a website kept on disk.</summary>
static class CachedFile
{
    /// <summary>What a file of a website holds, kept up to date as <see cref="Get"/> says; null when there is none, not even an old one.</summary>
    /// <param name="parse">Throws a <see cref="System.Text.Json.JsonException"/> for a file that isn't right.</param>
    public static T? Read<T>(string url, string path, TimeSpan maxAge, HttpClient http, Func<Stream, T> parse) where T : class
    {
        try { return Get(url, path, maxAge, http, json => parse(new MemoryStream(json))) is { } file ? parse(new MemoryStream(File.ReadAllBytes(file))) : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return null; }
    }

    /// <summary>
    /// The path of the file, up to date: once it is older than <paramref name="maxAge"/> the website is asked whether it changed.
    /// The one on disk stays when that can't be told; null when there is none.
    /// </summary>
    /// <param name="check">Throws a <see cref="System.Text.Json.JsonException"/> for a download that must not be kept.</param>
    public static string? Get(string url, string path, TimeSpan maxAge, HttpClient http, Action<byte[]>? check = null)
    {
        try
        {
            var written = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : (DateTime?)null;
            if (DateTime.UtcNow - written < maxAge) return path;
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            // HSReplay turns down a request that doesn't say which program sends it.
            request.Headers.UserAgent.ParseAdd("BgTracker/1.0");
            // HearthstoneJSON's caches can answer with the old file for an hour after a change: look back over the last check too.
            request.Headers.IfModifiedSince = written - TimeSpan.FromHours(2);
            // The panels wait for this: a silent connection gets seconds, a slow download longer.
            using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var response = http.Send(request, HttpCompletionOption.ResponseHeadersRead, patience.Token);
            patience.CancelAfter(TimeSpan.FromSeconds(100));
            if (written is not null && response.StatusCode == HttpStatusCode.NotModified)
            {
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
                return path;
            }
            var bytes = new MemoryStream();
            response.EnsureSuccessStatusCode().Content.CopyToAsync(bytes, patience.Token).GetAwaiter().GetResult();
            check?.Invoke(bytes.ToArray());
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // Written aside and moved in place, so a crash never leaves half a file. The name is this download's own: two may want one file.
            var part = Path.Combine(Path.GetDirectoryName(path)!, $"{Guid.NewGuid():N}.tmp");
            File.WriteAllBytes(part, bytes.ToArray());
            File.Move(part, path, overwrite: true);
            return path;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return File.Exists(path) ? path : null;
        }
    }
}
