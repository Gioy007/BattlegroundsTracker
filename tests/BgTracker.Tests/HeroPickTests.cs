using System.Net;
using System.Text;
using BgTracker;
using static TestHelpers;

public class HeroPickTests : IDisposable
{
    // Hero pick in Duos as the client shows it: three heroes of ours, the first one locked, and one of another player.
    const string Pick = """
        D 22:17:30.0 GameState.DebugPrintPower() - CREATE_GAME
        D 22:17:30.0 GameState.DebugPrintPower() -     GameEntity EntityID=7
        D 22:17:30.0 GameState.DebugPrintPower() -     Player EntityID=8 PlayerID=3 GameAccountId=[hi=1 lo=2]
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=PLAYER
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=PLAYER_ID value=3
        D 22:17:30.0 GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS_DUO
        D 22:17:30.0 GameState.DebugPrintGame() - PlayerID=3, PlayerName=Me#1234
        """;
    const string Offered = "D 22:17:31.0 GameState.DebugPrintEntityChoices() - id=1 Player=Me#1234 TaskList=7 ChoiceType=MULLIGAN CountMin=1 CountMax=1";
    const string Shown = "D 22:17:32.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity=Me#1234 tag=MULLIGAN_STATE value=INPUT ";
    const string Chosen = "D 22:17:45.0 GameState.SendChoices() - id=1 ChoiceType=MULLIGAN";

    static string Hero(int id, string card, int position, int player = 3) => $"""
        D 22:17:30.0 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID={id} CardID={card}
        D 22:17:30.0 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -     FULL_ENTITY - Updating [entityName=A id={id} zone=HAND zonePos={position} cardId={card} player={player}] CardID={card}
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -         tag=CONTROLLER value={player}
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -         tag=ZONE value=HAND
        D 22:17:30.0 PowerTaskList.DebugPrintPower() -         tag=ZONE_POSITION value={position}
        """;

    static string Client(int id, string tag, object value) => $"D 22:17:32.0 PowerTaskList.DebugPrintPower() -     TAG_CHANGE Entity={id} tag={tag} value={value} ";

    static Tracker Picking(IMemoryReader? memory = null) => new Tracker(CardsFixture, memory: memory).Replay(Pick,
        Hero(81, "HERO_A", 2), Hero(82, "HERO_B", 1), Hero(83, "HERO_C", 3), Hero(84, "HERO_D", 1, player: 11), Offered, Client(82, "BACON_LOCKED_MULLIGAN_HERO", 1), Shown);

    [Fact]
    public void TheHeroesToPickAreThoseTheClientShowsUntilYouPickOne()
    {
        var early = new Tracker(CardsFixture).Replay(Pick, Hero(81, "HERO_A", 1), Offered);
        Assert.Empty(early.Game!.HeroesToPick);

        var tracker = Picking();
        Assert.Equal([new("HERO_B", true), new("HERO_A", false), new("HERO_C", false)], tracker.Game!.HeroesToPick);

        tracker.Replay(Chosen);
        Assert.Empty(tracker.Game.HeroesToPick);
    }

    [Fact]
    public void ARerolledHeroTakesThePlaceOfTheOldOne()
    {
        // The same entity turns into another hero, or another entity comes in its place.
        var tracker = Picking().Replay("D 22:17:35.0 PowerTaskList.DebugPrintPower() -     CHANGE_ENTITY - Updating Entity=[entityName=A id=81 zone=HAND zonePos=2 cardId=HERO_A player=3] CardID=HERO_E");
        Assert.Equal(["HERO_B", "HERO_E", "HERO_C"], tracker.Game!.HeroesToPick.Select(h => h.Hero));

        tracker.Replay(Client(83, "ZONE", "SETASIDE"), Hero(85, "HERO_F", 3));
        Assert.Equal(["HERO_B", "HERO_E", "HERO_F"], tracker.Game.HeroesToPick.Select(h => h.Hero));
    }

    [Fact]
    public void AtHeroPickMemoryTellsWhetherYouAreLookingAtYourTeammatesHeroes()
    {
        var tracker = Picking(new ScriptedMemory(teammate: () => true));
        tracker.SeeBoardOnScreen();
        Assert.True(tracker.Game!.TeammateOnScreen);
    }

    // The heroes' centres, 158 apart, and the bottom of their Reroll buttons, on a picture of hero pick 495 high; Confirm goes 35 to each side of the middle.
    [Fact]
    public void ATipIsUnderItsHeroAndClearOfConfirm()
    {
        const double Middle = 1920 / 2.0 + 5, Scale = 1080 / 495.0;
        var tips = Enumerable.Range(0, 4).Select(i => HeroPickLayout.Tip(i, 4, 1920, 1080)).ToList();

        foreach (var (index, (left, top, width)) in tips.Index())
        {
            var hero = Middle + (index - 1.5) * 158 * Scale;
            Assert.InRange(hero, left, left + width);
            Assert.InRange(top, 355 * Scale, 365 * Scale);
            Assert.True(left > Middle + 35 * Scale || left + width < Middle - 35 * Scale);
            if (index > 0) Assert.True(left > tips[index - 1].Left + width);
        }
        // Two heroes are where the middle two of four are.
        Assert.Equal(tips.Skip(1).Take(2), [HeroPickLayout.Tip(0, 2, 1920, 1080), HeroPickLayout.Tip(1, 2, 1920, 1080)]);
    }

    // Made-up Hero tips in HSReplay's format: of Enhance-o Mechano, one that HSReplay hides and one that is empty.
    const string Guides = """
        [
          {"hero":96870,"published_guide":"Buy a [[Shiny Ring||109230]], then a [[Lost Card||999999]]. [[Shiny Ring||109230]]s are good.","last_updated":"2026-08-18T15:48:04.050824Z","hidden":false,"author_name":"Ann"},
          {"hero":59194,"published_guide":"Not ready.","last_updated":"2026-08-18T15:48:04.050824Z","hidden":true,"author_name":"Eve"},
          {"hero":59194,"published_guide":"","last_updated":"2026-08-18T15:48:04.050824Z","hidden":false,"author_name":"Eve"}
        ]
        """;

    readonly string cacheDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(cacheDir, recursive: true);

    HeroTips? Load(string? answer) => HeroTips.Load(cacheDir, CardsFixture(), new HttpClient(new FakeHttp(answer is null ? null : Encoding.UTF8.GetBytes(answer)) { Status = HttpStatusCode.OK }));

    [Fact]
    public void AHeroTipHasItsTextWithTheCardsItNames()
    {
        var tip = Load(Guides)!.For("BG24_HERO_204")!;

        Assert.Equal([("Buy a ", false), ("Shiny Ring", true), (", then a ", false), ("Lost Card", true), (". ", false), ("Shiny Ring", true), ("s are good.", false)], tip.Text);
        Assert.Equal(["Shiny Ring"], tip.Cards.Select(c => c.Name));
        Assert.Equal(("Ann", new DateTime(2026, 8, 18)), (tip.Author, tip.Updated.Date));
    }

    [Fact]
    public void AHeroWithASkinHasItsHerosTipAndOneWithoutATipHasNone()
    {
        var tips = Load(Guides)!;

        Assert.Same(tips.For("BG24_HERO_204"), tips.For("BG24_HERO_204_SKIN_E"));
        Assert.All([null, "TB_BaconShop_HERO_KelThuzad", "HERO_UNKNOWN"], hero => Assert.Null(tips.For(hero)));
    }

    [Fact]
    public void WithoutAnyHeroTipsThereAreNone() => Assert.All([null, "[]", "<html>"], answer => Assert.Null(Load(answer)));
}
