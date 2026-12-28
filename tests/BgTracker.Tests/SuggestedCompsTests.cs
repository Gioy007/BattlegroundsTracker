using System.Text;
using BgTracker;
using static TestHelpers;

/// <summary>Which Comps are suggested for the cards you have, and which of them lies in front.</summary>
public class SuggestedCompsTests
{
    const string Hooktail = "BG27_005", GoldenHooktail = "BG27_005_G", Parrot = "BG36_763", Ring = "BG28_168", Groundskeeper = "BG27_000",
        BotLauncher = "BG37_180", Mantid = "BG22_402", Conductor = "BGDUO_119", Murloc = "BG37_863";

    // Our player is entity 8, PlayerID 3; Bob's dummy player is entity 9, PlayerID 11. A recruit turn is on.
    const string Start = """
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=9 PlayerID=11 GameAccountId=[hi=0 lo=0]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=11
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
        D 22:17:30.0 GameState.DebugPrintGame() - BuildNumber=258741
        D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        D 22:17:40.0 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=TURN value=1
        D 22:17:45.0 GameState.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=HERO_ENTITY value=83
        """;

    // A card as the game creates it, and as the client then shows it.
    static string Card(int id, string card, string zone = "PLAY", int player = 3) => InLog(id, card, zone, player) + "\n" + OnScreen(id, card, zone, player);

    static string InLog(int id, string card, string zone, int player) => $"""
        D 22:17:50.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:17:50.0 GameState.DebugPrintPower() -         tag=CONTROLLER value={player}
        D 22:17:50.0 GameState.DebugPrintPower() -         tag=CARDTYPE value={(card == Ring ? "BATTLEGROUND_SPELL" : "MINION")}
        D 22:17:50.0 GameState.DebugPrintPower() -         tag=ZONE value={zone}
        """;

    static string OnScreen(int id, string card, string zone, int player) => $"""
        D 22:17:50.0 PowerTaskList.DebugPrintPower() -     FULL_ENTITY - Updating [entityName=Some Card id={id} zone={zone} zonePos=1 cardId={card} player={player}] CardID={card}
        D 22:17:50.0 PowerTaskList.DebugPrintPower() -         tag=CONTROLLER value={player}
        D 22:17:50.0 PowerTaskList.DebugPrintPower() -         tag=ZONE value={zone}
        """;

    static string Client(string entity, string tag, string value) => $"D 22:18:00.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity={entity} tag={tag} value={value}";

    // Pirates, Mechs and no Tribe, of Grades B, A and S.
    static readonly Comps Made = Comps.Parse(new MemoryStream(Encoding.UTF8.GetBytes("""
        [{"id":1,"name":"Pirates","tier":3,"tier_rank":1,"primary_tribe":23,"core_cards":[103676,132987],"addon_cards":[109230,103666]},
         {"id":2,"name":"Mechs","tier":2,"tier_rank":1,"primary_tribe":17,"core_cards":[135699],"addon_cards":[132987,86783]},
         {"id":3,"name":"Anything","tier":1,"tier_rank":2,"primary_tribe":0,"core_cards":[103666,86783],"addon_cards":[109230,105799]},
         {"id":4,"name":"Everything","tier":1,"tier_rank":1,"primary_tribe":0,"core_cards":[103666],"addon_cards":[86783,105799,109230,103676,132987,135473,135699]}]
        """)), CardsFixture());

    // The lobby has Murlocs, Demons, Beasts, Undead and Pirates: no Mechs.
    static Game Play(params string[] excerpts) => new Tracker(CardsFixture, memory: new ScriptedMemory(lobbyTribes: () => [14, 15, 20, 11, 23])).Replay([Start, .. excerpts]).Game!;

    static string Names(Game game) => string.Join(", ", Made.Suggested(game, new Pins()).Select(s => s.Comp.Name));

    [Fact]
    public void TwoOfItsCardsOnYourBoardAndInYourHandSuggestAComp()
    {
        Assert.Equal("Pirates", Names(Play(Card(90, Hooktail), Card(91, Ring, "HAND"))));
        Assert.Equal("Pirates", Names(Play(Card(90, GoldenHooktail), Card(91, Parrot))));
    }

    [Fact]
    public void OneCardOnlySupportCardsAndTheCardsOfOthersSuggestNothing()
    {
        Assert.Equal("", Names(Play(Card(90, Hooktail), Card(91, Hooktail), Card(92, GoldenHooktail))));
        Assert.Equal("", Names(Play(Card(90, Ring, "HAND"), Card(91, Conductor))));
        Assert.Equal("", Names(Play(Card(90, Hooktail), Card(91, Parrot, player: 11))));
    }

    [Fact]
    public void ACompOfATribeOutsideTheLobbyIsNeverSuggested() => Assert.DoesNotContain("Mechs", Names(Play(Card(90, BotLauncher), Card(91, Mantid), Card(92, Parrot))));

    [Fact]
    public void TheClosestCompComesFirstThenTheBetterGrade()
    {
        // Two Core cards beat one, whatever the Grade: 4 against 3.
        Assert.Equal("Anything, Everything", Names(Play(Card(90, Groundskeeper), Card(91, Mantid))));
        // Equal at 3 each, both of Grade S: in HSReplay's order.
        Assert.Equal("Everything, Anything", Names(Play(Card(90, Groundskeeper), Card(91, Ring, "HAND"))));
        // Everything 5, Pirates and Anything 4 each.
        Assert.Equal("Everything, Anything, Pirates", Names(Play(Card(90, Groundskeeper), Card(91, Ring, "HAND"), Card(92, Parrot), Card(93, Conductor))));
    }

    [Fact]
    public void ALineHasTheCoreCardsThenTheSupportCardsYouHaveThenTheOthersSevenInAll()
    {
        var everything = Made.Suggested(Play(Card(90, Groundskeeper), Card(91, Murloc), Card(92, Ring, "HAND")), new Pins()).Single(s => s.Comp.Name == "Everything");

        Assert.Equal([(Groundskeeper, true), (Ring, true), (Murloc, true), (Mantid, false), (Conductor, false), (Hooktail, false), (Parrot, false)],
            everything.Line.Select(c => (c.Card.Id, c.Held)));
    }

    [Fact]
    public void PinnedCompsComeFirstWhateverCardsYouHave()
    {
        var game = Play(Card(90, Hooktail), Card(91, Parrot), Card(92, Groundskeeper), Card(93, Mantid)); // Pirates 5, Anything 4, Everything 5
        var pins = new Pins();
        string Shown() => string.Join(", ", Made.Suggested(game, pins).Select(s => (s.Pinned ? "*" : "") + s.Comp.Name));
        void Toggle(string name) => pins.Toggle(Made.All.Single(c => c.Name == name));

        Assert.Equal("Everything, Pirates, Anything", Shown());
        Toggle("Pirates");
        Assert.Equal("*Pirates, Everything, Anything", Shown());
        Toggle("Mechs"); // none of its Core cards
        Assert.Equal("*Mechs, *Pirates, Everything", Shown());
        Toggle("Pirates");
        Assert.Equal("*Mechs, Everything, Pirates", Shown());

        game = Play();
        Assert.Equal("*Mechs", Shown());
    }

    [Fact]
    public void YourCardsFollowTheClientAndHoldStillDuringACombat()
    {
        var tracker = new Tracker(CardsFixture).Replay(Start, Card(90, Hooktail), InLog(91, Parrot, "PLAY", 3));
        Assert.Equal([Hooktail], tracker.Game!.Held);

        tracker.Replay(OnScreen(91, Parrot, "PLAY", 3), Client("90", "ZONE", "GRAVEYARD"));
        Assert.Equal([Parrot], tracker.Game.Held);

        // A Combat's copy comes and stays; the original comes back as it ends.
        tracker.Replay(Client("GameEntity", "BACON_IN_COMBAT_PHASE", "1"), Client("91", "ZONE", "SETASIDE"), Card(92, Mantid));
        Assert.Equal((true, true), (tracker.Game.InCombat, tracker.Game.Held.SequenceEqual([Parrot])));
        tracker.Replay(Client("92", "ZONE", "REMOVEDFROMGAME"), Client("91", "ZONE", "PLAY"), Card(93, Ring, "HAND"), Client("GameEntity", "BACON_IN_COMBAT_PHASE", "0"));
        Assert.Equal([Ring, Parrot], tracker.Game.Held.Order());
    }

    [Fact]
    public void TheCompsTakeTurnsInFrontEverySixSeconds()
    {
        var turns = new CompsInTurn();
        turns.Follow([5, 6, 7]);
        Assert.Equal(5, turns.Front);
        Assert.False(turns.Wait(TimeSpan.FromSeconds(5.9)));
        Assert.True(turns.Wait(TimeSpan.FromSeconds(0.2)));
        Assert.Equal(6, turns.Front);

        // A clicked one has a whole turn, and the next one after it follows.
        turns.Wait(TimeSpan.FromSeconds(5));
        turns.Bring(7);
        Assert.False(turns.Wait(TimeSpan.FromSeconds(5)));
        Assert.True(turns.Wait(TimeSpan.FromSeconds(1)));
        Assert.Equal(5, turns.Front);
    }

    [Fact]
    public void APinnedCompComesToTheFrontAndNothingTakesTurns()
    {
        var turns = new CompsInTurn();
        turns.Follow([5, 6, 7]);
        turns.Follow([6, 5, 7], pinned: 6);
        Assert.Equal(6, turns.Front);
        Assert.False(turns.Wait(TimeSpan.FromSeconds(60)));

        // Another one can be looked at, until a new pin.
        turns.Bring(7);
        turns.Follow([6, 7, 5], pinned: 6);
        Assert.Equal(7, turns.Front);
        turns.Follow([5, 6, 7], pinned: 5);
        Assert.Equal(5, turns.Front);

        // Without a pin it stays for a turn, and the next one follows.
        turns.Follow([5, 6, 7]);
        Assert.Equal(5, turns.Front);
        Assert.True(turns.Wait(TimeSpan.FromSeconds(6)));
        Assert.Equal(6, turns.Front);
    }

    [Fact]
    public void TheCompInFrontStaysWhileItIsSuggested()
    {
        var turns = new CompsInTurn();
        turns.Follow([5, 6]);
        turns.Bring(6);
        turns.Follow([7, 5, 6]);
        Assert.Equal(6, turns.Front);

        turns.Follow([7, 5]);
        Assert.Equal(7, turns.Front);
        turns.Follow([]);
        Assert.Null(turns.Front);
        Assert.False(turns.Wait(TimeSpan.FromSeconds(60)));

        turns.Follow([5]);
        Assert.False(turns.Wait(TimeSpan.FromSeconds(60)));
        Assert.Equal(5, turns.Front);
    }
}
