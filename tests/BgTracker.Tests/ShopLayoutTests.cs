using BgTracker;

public class ShopLayoutTests
{
    // Measured on the client, build 258741, in a window of 1922 by 1050: the Tier flags of three minions and a Tavern spell, 48 pixels wide, from 294 down to 341.
    [Theory]
    [InlineData(0, 756)]
    [InlineData(1, 893)]
    [InlineData(2, 1029)]
    [InlineData(3, 1165)]
    public void AFlagHidesTheCardsOwnTierFlag(int index, double centre)
    {
        var (left, top, width, height) = ShopLayout.Flag(index, 4, 1922, 1050);

        Assert.InRange(left + width / 2, centre - 2, centre + 2);
        Assert.InRange(left, centre - 30, centre - 24);
        Assert.InRange(top, 288, 294);
        Assert.InRange(top + height, 341, 347);
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(3440, 1440)]
    [InlineData(1440, 1080)]
    public void TheShopIsCentredWhateverTheWindow(double width, double height)
    {
        var (left, _, flagWidth, _) = ShopLayout.Flag(3, 7, width, height);
        Assert.Equal(width / 2, left + flagWidth / 2, 3);

        var (first, _, _, _) = ShopLayout.Flag(0, 7, width, height);
        var (last, _, _, _) = ShopLayout.Flag(6, 7, width, height);
        Assert.Equal(width / 2, (first + last + flagWidth) / 2, 3);
    }
}
