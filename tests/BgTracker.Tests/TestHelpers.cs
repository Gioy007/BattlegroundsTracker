using BgTracker;

static class TestHelpers
{
    /// <summary>Feeds log excerpts to the tracker line by line, as the log follower does.</summary>
    public static Tracker Replay(this Tracker tracker, params string[] excerpts)
    {
        foreach (var line in Lines(excerpts)) tracker.Feed(line);
        return tracker;
    }

    /// <summary>The lines of log excerpts, without their line endings.</summary>
    public static IEnumerable<string> Lines(params string[] excerpts) => excerpts.SelectMany(e => e.Split('\n')).Select(line => line.TrimEnd('\r'));

    /// <summary>Feeds log excerpts, then waits for the Combat odds they bring.</summary>
    public static async Task ReplayWithOdds(this Tracker tracker, params string[] excerpts) => await tracker.Replay(excerpts).CombatOddsEstimate;

    /// <summary>The Tier list of the tracker's current Game.</summary>
    public static IReadOnlyList<TierGroup> TierList(this Tracker tracker, int tier) => tracker.Cards.TierList(tracker.Game, tier);

    /// <summary>A few real cards from HearthstoneJSON's enUS cards.json, build 258741.</summary>
    public static Cards CardsFixture()
    {
        using var json = File.OpenRead("cards.json");
        return Cards.Parse(json);
    }
}

/// <summary>
/// Scripted memory readings: your Rating per Mode now, the one the game receives when a Game ends,
/// and the Lobby tribes as the game holds them, a list of race IDs (TAG_RACE).
/// </summary>
sealed class ScriptedMemory(int? solo = null, int? duos = null, int? after = null, Func<IReadOnlyList<int>?>? lobbyTribes = null,
    Func<bool?>? teammate = null, Func<string?>? hovered = null) : IMemoryReader
{
    public int? ReadRating(Mode mode) => mode == Mode.Duos ? duos : solo;
    public int? ReadRatingAfterGame() => after;
    public IReadOnlyList<int>? ReadLobbyTribes() => lobbyTribes?.Invoke();
    public bool? ReadTeammateOnScreen() => teammate?.Invoke();
    public string? ReadHoveredHero() => hovered?.Invoke();
}

/// <summary>
/// A scripted combat odds engine, one estimate per call. Like the real one, it has a new snapshot at a Combat's
/// first attack and a changed one when a card is revealed later in that Combat.
/// <paramref name="beforeEstimate"/> can hold an estimate up.
/// </summary>
sealed class ScriptedOddsEngine(CombatEstimate[] estimates, Action? beforeEstimate = null) : ICombatOddsEngine
{
    int next;
    bool inCombat, attacked;

    public bool Feed(string line)
    {
        if (line.Contains("tag=BACON_IN_COMBAT_PHASE")) (inCombat, attacked) = (line.Contains("value=1"), false);
        if (inCombat && !attacked && line.Contains("BlockType=ATTACK")) return attacked = true;
        return attacked && line.Contains("SHOW_ENTITY");
    }

    public CombatEstimate Estimate()
    {
        beforeEstimate?.Invoke();
        return estimates[next++];
    }
}

/// <summary>
/// HearthstoneJSON: answers with the given file, or with Status for one it doesn't have,
/// or fails like a machine with no network when null.
/// </summary>
sealed class FakeHttp(byte[]? file) : HttpMessageHandler
{
    public readonly List<string> Requests = [];
    public DateTimeOffset? IfModifiedSince; // of the latest request
    public System.Net.HttpStatusCode Status = System.Net.HttpStatusCode.OK;

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!.ToString());
        IfModifiedSince = request.Headers.IfModifiedSince;
        if (file is null) throw new HttpRequestException("No such host is known. (api.hearthstonejson.com:443)");
        return new(Status) { Content = new ByteArrayContent(file) };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(Send(request, cancellationToken));
}
