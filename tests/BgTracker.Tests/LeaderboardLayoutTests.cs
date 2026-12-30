using BgTracker;

public class LeaderboardLayoutTests
{
    // Measured on the Solo client at 1922x1050: portraits 1, 2, 4 and 8, the crown above them, below them, the board, the left margin.
    [Theory]
    [InlineData(318, 200, 0)]
    [InlineData(318, 290, 1)]
    [InlineData(330, 470, 3)]
    [InlineData(330, 835, 7)]
    [InlineData(318, 130, null)]
    [InlineData(318, 900, null)]
    [InlineData(500, 300, null)]
    [InlineData(200, 300, null)]
    public void SoloPortraitsAreFoundWhereTheClientDrawsThem(double x, double y, int? portrait)
    {
        Assert.Equal(portrait, LeaderboardLayout.PortraitAt(x, y, 1922, 1050, Mode.Solo));
    }

    // The second portrait's centre on the 1922x1050 client, moved to other window sizes: the board stays a centred 4:3 area.
    [Theory]
    [InlineData(398, 398, 2560, 1440)]
    [InlineData(199, 199, 1280, 720)]
    [InlineData(59, 298, 1440, 1080)]
    [InlineData(838, 398, 3440, 1440)]
    public void PortraitsScaleWithTheGameWindow(double x, double y, double width, double height)
    {
        Assert.Equal(1, LeaderboardLayout.PortraitAt(x, y, width, height, Mode.Solo));
    }

    // The game knows better than the order in the log which hero is on a portrait.
    [Theory]
    [InlineData(1, null, "HERO_B")]
    [InlineData(1, "HERO_C", "HERO_C")]
    [InlineData(1, "HERO_NOT_THERE", "HERO_B")]
    [InlineData(1, "", null)]
    [InlineData(null, "HERO_C", null)]
    [InlineData(5, null, null)]
    public void TheHeroUnderTheCursorIsTheOneTheGameSaysOrElseTheOneAtThatPlace(int? portrait, string? hovered, string? hero)
    {
        LeaderboardHero[] leaderboard = [new("HERO_A", true, null), new("HERO_B", true, null), new("HERO_C", true, null)];
        Assert.Equal(hero, LeaderboardLayout.HeroUnder(portrait, leaderboard, hovered)?.Hero);
    }

    // Duos draws eight smaller portraits with a gap between teams.
    [Theory]
    [InlineData(290, 200, 0)]
    [InlineData(290, 300, 1)]
    [InlineData(290, 340, null)]
    [InlineData(290, 400, 2)]
    [InlineData(290, 870, 7)]
    [InlineData(290, 920, null)]
    public void DuosPortraitsComeInTeamsOfTwo(double x, double y, int? portrait)
    {
        Assert.Equal(portrait, LeaderboardLayout.PortraitAt(x, y, 1920, 1080, Mode.Duos));
    }
}
