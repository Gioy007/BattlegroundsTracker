using System.Text.RegularExpressions;

namespace BgTracker;

/// <summary>The keywords the Tier list filters by, and which cards are about them.</summary>
public static partial class Keywords
{
    // By cards.json's name, in mechanics or referencedTags.
    // shortcut: a keyword new to a patch can't be filtered by until it is here, add it when the game's cards show one this lacks.
    static readonly IReadOnlyDictionary<string, string> ByTag = new Dictionary<string, string>
    {
        ["AVENGE"] = "Avenge", ["BACON_ACTIVATE_TOOLTIP"] = "Activate", ["BACON_BLOOD_GEM_TOOLTIP"] = "Blood Gem", ["BACON_MISSION"] = "Mission",
        ["BACON_PASS_TOOLTIP"] = "Pass", ["BACON_RALLY"] = "Rally", ["BACON_REFRESH_TOOLTIP"] = "Refresh", ["BACON_SPELLCRAFT_ID"] = "Spellcraft",
        ["BATTLECRY"] = "Battlecry", ["CHOOSE_ONE"] = "Choose One", ["DEATHRATTLE"] = "Deathrattle", ["DISCOVER"] = "Discover", ["DIVINE_SHIELD"] = "Divine Shield",
        ["END_OF_TURN_TRIGGER"] = "End of turn", ["KEYWORD_RESILIENT"] = "Resilient", ["MAGNETIC"] = "Magnetic", ["REBORN"] = "Reborn",
        ["START_OF_COMBAT"] = "Start of Combat", ["STEALTH"] = "Stealth", ["TAUNT"] = "Taunt", ["VENOMOUS"] = "Venomous", ["WINDFURY"] = "Windfury",
    };

    /// <summary>Every keyword, sorted.</summary>
    public static readonly IReadOnlyList<string> All = [.. ByTag.Values.Order()];

    // What a card does: the data doesn't tell doing it from interacting with it, so all their cards count as having them.
    static readonly string[] Doing = ["Blood Gem", "Discover", "Pass", "Refresh"];

    // How a text names a keyword: in bold, but for End of turn; before a colon, it is the name of an ability of the card.
    static readonly IReadOnlyDictionary<string, (Regex Named, Regex Ability)> InText = All.ToDictionary(k => k, k =>
    {
        var words = k.Replace(" ", @"\s+");
        return (new Regex($@"<b>[^<]*\b{words}(s|es|ed)?\b{(k == "End of turn" ? @"|\bend\s+of\s+(your\s+)?turn" : "")}", RegexOptions.IgnoreCase), new Regex($@"<b>[^<:]*\b{words}( \(\d+\))?:", RegexOptions.IgnoreCase));
    });

    /// <summary>The keywords a card is about, and whether it has each one or only interacts with it.</summary>
    internal static IReadOnlyDictionary<string, bool> Of(Card card)
    {
        // A keyword in quotes is one that the card gives.
        var text = LayoutRx().Replace(card.Text, "").Replace('\u00A0', ' ');
        var own = QuotedRx().Replace(text, "");
        return ByTag.Where(k => card.Mechanics.Contains(k.Key) || card.ReferencedTags.Contains(k.Key) || InText[k.Value].Named.IsMatch(text))
            .ToDictionary(k => k.Value, k => card.Mechanics.Contains(k.Key) || Doing.Contains(k.Value) || InText[k.Value].Ability.IsMatch(own));
    }

    [GeneratedRegex(@"\[x\]|</?i>")] private static partial Regex LayoutRx();
    [GeneratedRegex("[\"“][^\"”]*[\"”]")] private static partial Regex QuotedRx();
}
