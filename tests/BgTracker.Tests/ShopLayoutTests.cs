using BgTracker;

public class ShopLayoutTests
{
    // Where two other trackers find a shop of four on a client 1080 pixels high: 138 pixels apart, from 319 or 321 down to 492 or 503.
    [Theory]
    [InlineData(0, 753)]
    [InlineData(1, 891)]
    [InlineData(2, 1029)]
    [InlineData(3, 1167)]
    public void ACardIsFramedWhereOtherTrackersFindIt(int index, double centre)
    {
        var (left, top, width, height) = ShopLayout.Card(index, 4, 1920, 1080);

        Assert.InRange(left + width / 2, centre - 2, centre + 2);
        Assert.InRange(top, 316, 321);
        Assert.InRange(top + height, 492, 503);
    }

    // Measured on the client, build 258741, in a window of 1922 by 1050: three minions and a Tavern spell, whose bodies go from 323 down to 467.
    [Theory]
    [InlineData(0, 759)]
    [InlineData(1, 894)]
    [InlineData(2, 1029)]
    [InlineData(3, 1163)]
    public void ACardIsFramedWhereTheClientDrawsIt(int index, double centre)
    {
        var (left, top, width, height) = ShopLayout.Card(index, 4, 1922, 1050);

        Assert.InRange(left + width / 2, centre - 2, centre + 2);
        Assert.InRange(top + height / 2, 393, 397);
        Assert.True(top < 323 && top + height > 467);
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(3440, 1440)]
    [InlineData(1440, 1080)]
    public void TheShopIsCentredWhateverTheWindow(double width, double height)
    {
        var (left, _, cardWidth, _) = ShopLayout.Card(3, 7, width, height);
        Assert.Equal(width / 2, left + cardWidth / 2, 3);

        var (first, _, _, _) = ShopLayout.Card(0, 7, width, height);
        var (last, _, _, _) = ShopLayout.Card(6, 7, width, height);
        Assert.Equal(width / 2, (first + last + cardWidth) / 2, 3);
    }
}
