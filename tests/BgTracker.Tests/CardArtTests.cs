using BgTracker;
using static TestHelpers;

public sealed class CardArtTests : IDisposable
{
    readonly string cacheDir = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(cacheDir, recursive: true);

    [Fact]
    public void APictureIsDownloadedOnceThenComesFromTheCache()
    {
        var http = new FakeHttp([1, 2, 3]);

        var first = CardArt.Load(CardArt.Portrait("BG27_005"), cacheDir, new HttpClient(http));
        var later = CardArt.Load(CardArt.Portrait("BG27_005"), cacheDir, new HttpClient(new FakeHttp(null)));

        Assert.Equal(["https://art.hearthstonejson.com/v1/256x/BG27_005.jpg"], http.Requests);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(first!));
        Assert.Equal(first, later);
    }

    [Fact]
    public void AWholeCardIsAskedForAgainAfterADaySinceItsTextAndStatsChange()
    {
        var card = CardArt.Whole(CardsFixture()["BG27_005"]!, golden: false);
        var path = CardArt.Load(card, cacheDir, new HttpClient(new FakeHttp([1])))!;
        var soon = new FakeHttp([2]);
        CardArt.Load(card, cacheDir, new HttpClient(soon));
        Assert.Empty(soon.Requests);

        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-2));
        CardArt.Load(card, cacheDir, new HttpClient(new FakeHttp([3])));

        Assert.Equal([3], File.ReadAllBytes(path));
    }

    [Fact]
    public void EveryTierListGroupHasAnIcon() =>
        Assert.All(CardsFixture().TierListGroups(null), group => Assert.NotNull(CardArt.Icon(group)));

    [Theory]
    [InlineData("Shop Beasts", "Beast")]
    [InlineData("Undead", "Undead")]
    [InlineData("Shop Naga", "Naga")]
    [InlineData("Shop Mechs", "Mech")]
    public void ACounterOfATribeHasTheTribesIcon(string counter, string tribe) =>
        Assert.Equal(CardArt.Icon(tribe) ?? "none", CardArt.Icon(counter));

    [Fact]
    public void ANameWithoutAPictureHasNoIcon() => Assert.Null(CardArt.Icon("A Tribe of the next patch"));

    [Fact]
    public void AGoldenCardHasAPictureOfItsOwn()
    {
        var hooktail = CardsFixture()["BG27_005"]!;

        Assert.Equal("bgs/latest/enUS/256x/BG27_005.png", CardArt.Whole(hooktail, golden: false));
        Assert.Equal("bgs/latest/enUS/256x/BG27_005_G_triple.png", CardArt.Whole(hooktail.Golden!, golden: true));
    }

    [Fact]
    public void APictureThatCantBeHadIsMissingAndLeavesNothingInTheCache()
    {
        Assert.Null(CardArt.Load(CardArt.Portrait("NOPE"), cacheDir, new HttpClient(new FakeHttp([1]) { Status = System.Net.HttpStatusCode.NotFound })));
        Assert.Null(CardArt.Load(CardArt.Portrait("NOPE"), cacheDir, new HttpClient(new FakeHttp(null))));
        Assert.Empty(Directory.GetFiles(cacheDir));
    }
}
