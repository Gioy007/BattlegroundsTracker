namespace BgTracker;

// Lobby tribes: read from memory at hero pick, or else counted from the Tribes of the pool minions the log shows.
public sealed partial class Tracker
{
    bool lobbyTribesRead, lobbyTribesFromMemory;
    readonly HashSet<(int Entity, string Tribe)> tribesSeen = [];
    bool tribesChanged;

    // The Lobby tribes are read at the first live line from hero pick on: the log's take over only if that fails.
    void ReadLobbyTribesFromMemory()
    {
        if (!inGame || ourHero == 0 || lobbyTribesRead || now < liveFrom) return;
        lobbyTribesRead = true;
        if (ReadMemory(r => r.ReadLobbyTribes()) is { Count: > 0 } raceIds && raceIds.All(Tribes.ByRaceId.ContainsKey))
        {
            Game!.LobbyTribes = [.. raceIds.Select(id => Tribes.ByRaceId[id]).Order()];
            LobbyTribesWork = lobbyTribesFromMemory = true;
        }
    }

    // The game may not have filled them in yet at the pick, so they get a second read as the first recruit turn ends.
    void CheckLobbyTribes()
    {
        if (lobbyTribesFromMemory) return;
        lobbyTribesRead = false;
        ReadLobbyTribesFromMemory();
        if (!lobbyTribesFromMemory && MemoryShouldWork) LobbyTribesWork = false;
    }

    // A shop minion loses its BACON_SUBSET_ tag when bought, and may get it before IS_BACON_POOL_MINION: remember tags, count later.
    void SeeTribe(int id, string tag, string value)
    {
        if (!inGame || value != "1") return;
        tribesChanged |= tag == "IS_BACON_POOL_MINION"
            || tag.StartsWith("BACON_SUBSET_") && Tribes.FromSubsetTag(tag["BACON_SUBSET_".Length..]) is { } tribe && tribesSeen.Add((id, tribe));
    }

    // Lobby tribes from the log: the five Tribes most pool minions were tagged with. Only minions with one Tribe count:
    // a dual-tribe minion is in the pool when either of its Tribes is, so its other one may be outside the lobby.
    void CountLobbyTribes()
    {
        tribesChanged = false;
        var top = tribesSeen.GroupBy(s => s.Entity)
            .Where(minion => minion.Count() == 1 && Get(minion.Key).Int("IS_BACON_POOL_MINION") == 1)
            .CountBy(minion => minion.Single().Tribe)
            .OrderByDescending(c => c.Value).Take(5).Select(c => c.Key).Order().ToList();
        if (top.Count == 5 && !lobbyTribesFromMemory && !(Game!.LobbyTribes ?? []).SequenceEqual(top)) Game.LobbyTribes = top;
    }
}
