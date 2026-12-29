using BgTracker;

public class ShopLayoutTests
{
    // Measured on the client, build 258741, in a window of 1922 by 1050: the Tier flags of the shop's cards, 48 pixels wide, from 294 down to 341.
    [Theory]
    [InlineData(0, 4, 756)]
    [InlineData(1, 4, 893)]
    [InlineData(2, 4, 1029)]
    [InlineData(3, 4, 1165)]
    [InlineData(0, 5, 690)]
    [InlineData(2, 5, 961)]
    [InlineData(4, 5, 1232)]
    public void AFrameGoesRoundTheCardsTierFlag(int index, int count, double centre)
    {
        var (left, top, width, height) = ShopLayout.Frame(index, count, 1922, 1050);

        Assert.InRange(left + width / 2, centre - 2, centre + 2);
        Assert.InRange(left, centre - 30, centre - 24);
        Assert.InRange(top, 288, 294);
        Assert.InRange(top + height, 343, 349); // the flag ends in a point
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(3440, 1440)]
    [InlineData(1440, 1080)]
    public void TheShopIsCentredWhateverTheWindow(double width, double height)
    {
        var (left, _, frameWidth, _) = ShopLayout.Frame(3, 7, width, height);
        Assert.Equal(width / 2, left + frameWidth / 2, 3);

        var (first, _, _, _) = ShopLayout.Frame(0, 7, width, height);
        var (last, _, _, _) = ShopLayout.Frame(6, 7, width, height);
        Assert.Equal(width / 2, (first + last + frameWidth) / 2, 3);
    }
}
