using System.Diagnostics;
using HackF5.UnitySpy;

namespace BgTracker;

/// <summary>
/// Reads your Rating, the Lobby tribes and whose board is on screen from Hearthstone's memory with Firestone's UnitySpy fork, strictly read-only (ADR 0002).
/// The object paths are those of Firestone's HearthstoneImage and BattlegroundsInfoReader (unity-spy-.net4.5, MIT, at 71d31783).
/// The field that tells whose board is on screen is named as in the class library of the game's build 258741.
/// Any failure throws: the tracker core then shows the Rating as unknown, takes the Lobby tribes from the log and the board on screen as yours.
/// </summary>
sealed class MemoryReader : IMemoryReader
{
    // The game's Assembly-CSharp, built once per game process: building it walks every loaded class, which takes a while.
    IAssemblyImage? image;
    int processId;

    public int? ReadRating(Mode mode)
    {
        foreach (var value in Service("NetCache")?["m_netCache"]?["valueSlots"] ?? Array.Empty<object>())
            if (value?.TypeDefinition.Name == "NetCacheBaconRatingInfo")
                return mode == Mode.Duos ? value["<DuosRating>k__BackingField"] : value["<Rating>k__BackingField"];
        return null;
    }

    public int? ReadRatingAfterGame()
    {
        // The game receives the new Rating a moment after the Game ends: wait for it like Firestone does, 10 tries 1.5 s apart.
        for (var attempt = 1; ; attempt++)
        {
            int? rating = Image()["GameState"]?["s_instance"]?["m_gameEntity"]?["<RatingChangeData>k__BackingField"]?["_NewRating"];
            if (rating != null || attempt == 10) return rating;
            Thread.Sleep(1500);
        }
    }

    public IReadOnlyList<int>? ReadLobbyTribes()
    {
        var lobbyTribes = Image()["GameState"]?["s_instance"]?["m_availableRacesInBattlegroundsExcludingAmalgam"];
        if (lobbyTribes == null) return null;
        int count = lobbyTribes["_size"];
        var items = lobbyTribes["_items"];
        var tribes = new List<int>();
        for (var i = 0; i < count; i++) tribes.Add(items[i]);
        return tribes;
    }

    public bool? ReadTeammateOnScreen() => Image()["TeammateBoardViewer"]?["s_instance"]?["m_viewingTeammate"];

    // A service from the game's service locator, found by its type name.
    dynamic? Service(string name)
    {
        foreach (var entry in Image()["Hearthstone.HearthstoneJobs"]?["s_dependencyBuilder"]?["_items"]?[0]?["m_serviceLocator"]?["m_services"]?["_entries"] ?? Array.Empty<object>())
            if (entry?["value"]?["<ServiceTypeName>k__BackingField"] == name) return entry["value"]["<Service>k__BackingField"];
        return null;
    }

    dynamic Image()
    {
        using var process = Process.GetProcessesByName("Hearthstone").FirstOrDefault() ?? throw new InvalidOperationException("Hearthstone is not running.");
        if (process.Id != processId)
        {
            image?.Dispose();
            image = null;
            image = AssemblyImageFactory.Create(process.Id, _ => { });
            processId = process.Id;
        }
        return image!;
    }
}
