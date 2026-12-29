using System.Text;
using BgTracker;

public class KeywordsTests
{
    // Made-up texts, in the ways that the real ones name a keyword.
    [Theory]
    [InlineData("Battlecry", true, """ "text": "<b>Battlecry:</b> Get a Coin.", "mechanics": ["BATTLECRY"] """)]
    [InlineData("Battlecry", false, """ "text": "Your <b>Battlecries</b> trigger twice.", "referencedTags": ["BATTLECRY"] """)] // Brann Bronzebeard's
    [InlineData("Reborn", false, """ "text": "Give a minion <b>Reborn</b>." """)] // no tag says so
    [InlineData("Divine Shield", false, """ "text": "[x]Give a minion <b>Divine\nShield</b> and <b>Taunt</b>." """)]
    [InlineData("Taunt", true, """ "text": "<b>Taunt</b>", "mechanics": ["TAUNT"], "referencedTags": ["TAUNT"] """)]
    [InlineData("Activate", true, """ "text": "<b>Activate (2):</b> Get a Coin.", "referencedTags": ["BACON_ACTIVATE_TOOLTIP"] """)]
    [InlineData("Start of Combat", true, """ "text": "<b>Battlecry and Start of Combat:</b> Gain +1/+1.", "mechanics": ["BATTLECRY"] """)]
    [InlineData("Deathrattle", false, """ "text": "Give a minion \"<b>Deathrattle:</b> Get a Coin.\"", "referencedTags": ["DEATHRATTLE"] """)] // it gives one
    [InlineData("End of turn", false, """ "text": "Your end of turn effects trigger twice." """)]
    [InlineData("End of turn", true, """ "text": "At the end of your turn, get a Coin.", "mechanics": ["END_OF_TURN_TRIGGER"] """)]
    [InlineData("Refresh", true, """ "text": "After you <b>Refresh</b>, get a Coin.", "referencedTags": ["BACON_REFRESH_TOOLTIP"] """)] // doing and interacting look the same
    [InlineData("Taunt", null, """ "text": "Attacks past Taunts." """)]
    [InlineData("Venomous", null, "")]
    public void ACardHasAKeywordOrOnlyInteractsWithIt(string keyword, bool? has, string json) =>
        Assert.Equal(has, Card(json).Keywords.TryGetValue(keyword, out var whole) ? whole : null);

    static Card Card(string json) => Cards.Parse(new MemoryStream(Encoding.UTF8.GetBytes($$"""[{ "id": "MADE_UP", "dbfId": 1{{(json.Length > 0 ? "," : "")}} {{json}} }]""")))["MADE_UP"]!;
}
