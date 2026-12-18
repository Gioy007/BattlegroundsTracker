using BgTracker;

static class TestHelpers
{
    /// <summary>Feeds log excerpts to the tracker line by line, as the log follower does.</summary>
    public static Tracker Replay(this Tracker tracker, params string[] excerpts)
    {
        foreach (var line in string.Join('\n', excerpts).Split('\n')) tracker.Feed(line.TrimEnd('\r'));
        return tracker;
    }

    /// <summary>The Tier list of the tracker's current Game.</summary>
    public static IReadOnlyList<TierGroup> TierList(this Tracker tracker, int tier) => tracker.Cards.TierList(tier, tracker.Game!);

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
sealed class ScriptedMemory(int? solo = null, int? duos = null, int? after = null, Func<IReadOnlyList<int>?>? lobbyTribes = null) : IMemoryReader
{
    public int? ReadRating(Mode mode) => mode == Mode.Duos ? duos : solo;
    public int? ReadRatingAfterGame() => after;
    public IReadOnlyList<int>? ReadLobbyTribes() => lobbyTribes?.Invoke();
}
