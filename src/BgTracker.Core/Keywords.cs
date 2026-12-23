namespace BgTracker;

/// <summary>The keywords the Tier list filters by: a card has one when it carries it or its text is about it.</summary>
public static class Keywords
{
    // By cards.json's name, in mechanics or referencedTags.
    // shortcut: a keyword new to a patch can't be filtered by until it is here, add it when the game's cards show one this lacks.
    internal static readonly IReadOnlyDictionary<string, string> ByTag = new Dictionary<string, string>
    {
        ["AVENGE"] = "Avenge", ["BACON_ACTIVATE_TOOLTIP"] = "Activate", ["BACON_BLOOD_GEM_TOOLTIP"] = "Blood Gem", ["BACON_PASS_TOOLTIP"] = "Pass",
        ["BACON_RALLY"] = "Rally", ["BACON_REFRESH_TOOLTIP"] = "Refresh", ["BATTLECRY"] = "Battlecry", ["CHOOSE_ONE"] = "Choose One",
        ["DEATHRATTLE"] = "Deathrattle", ["DISCOVER"] = "Discover", ["DIVINE_SHIELD"] = "Divine Shield", ["END_OF_TURN_TRIGGER"] = "End of turn",
        ["MAGNETIC"] = "Magnetic", ["REBORN"] = "Reborn", ["START_OF_COMBAT"] = "Start of Combat", ["TAUNT"] = "Taunt",
        ["VENOMOUS"] = "Venomous", ["WINDFURY"] = "Windfury",
    };

    /// <summary>Every keyword, sorted.</summary>
    public static readonly IReadOnlyList<string> All = [.. ByTag.Values.Order()];
}
