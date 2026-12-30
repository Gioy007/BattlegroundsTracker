namespace BgTracker;

/// <summary>
/// Every name for a Tribe in one place. A Tribe is named as in cards.json's races, such as MECHANICAL or QUILBOAR;
/// the game's log, its memory and its screen name them otherwise.
/// </summary>
public static class Tribes
{
    // cards.json's race for minions of every Tribe, which are in every lobby.
    public const string All = "ALL";

    // What the game calls minions without a Tribe.
    public const string Neutral = "Neutral";

    // The Tribe of a BACON_SUBSET_ tag's suffix, which names some Tribes otherwise; null for ALL and TOTEM, which are not Tribes.
    public static string? FromSubsetTag(string suffix) => suffix switch
    {
        "MECH" => "MECHANICAL", "QUILLBOAR" => "QUILBOAR", "ELEMENTALS" => "ELEMENTAL", "ALL" or "TOTEM" => null, _ => suffix,
    };

    // The Battlegrounds Tribes by the game's race ID (TAG_RACE, as in HearthSim's enums).
    // shortcut: one ID missing here makes the tracker drop memory's Lobby tribes for the log's, add it when a patch brings a new Tribe.
    public static readonly IReadOnlyDictionary<int, string> ByRaceId = new Dictionary<int, string>
    {
        [11] = "UNDEAD", [14] = "MURLOC", [15] = "DEMON", [17] = "MECHANICAL", [18] = "ELEMENTAL",
        [20] = "BEAST", [23] = "PIRATE", [24] = "DRAGON", [43] = "QUILBOAR", [92] = "NAGA", [126] = "ABERRATION",
    };

    /// <summary>A Tribe as the game shows it, such as Mech or Quilboar.</summary>
    public static string DisplayName(string tribe) => tribe == "MECHANICAL" ? "Mech" : tribe[..1] + tribe[1..].ToLowerInvariant();
}
