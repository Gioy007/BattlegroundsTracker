using BgTracker;

public class OpenedTests
{
    static readonly Opened Undead = Opened.Nothing.Pick(Tab.Tribes).Pick("Undead");

    [Fact]
    public void OneEntryIsOpenAtATimeAndClickingItAgainClosesIt()
    {
        Assert.Equal(("Undead", null), (Undead.Group, Undead.Keyword));
        Assert.Equal("Beast", Undead.Pick("Beast").Group);
        Assert.Equal(new(null, Tab.Tribes), Undead.Pick("Undead"));
        // Another tab starts with its entries closed.
        Assert.Equal(new(null, Tab.Keywords), Undead.Pick(Tab.Keywords));
        Assert.Equal(Opened.Nothing, Undead.Pick(Tab.Tribes));
    }

    [Fact]
    public void ATierNarrowsTheOpenEntryAndStaysPickedWithoutIt()
    {
        var thirds = Undead.Pick(3);

        Assert.Equal((3, "Undead"), (thirds.Tier, thirds.Group));
        Assert.Equal(Undead, thirds.Pick(3));
        Assert.Equal(new(3), thirds.Pick(Tab.Tribes));
        Assert.Equal((3, "Reborn"), (thirds.Pick(Tab.Keywords).Pick("Reborn").Tier, thirds.Pick(Tab.Keywords).Pick("Reborn").Keyword));
    }

    [Fact]
    public void ATierAloneTakesThePlaceOfATabWithNothingToNarrow()
    {
        Assert.Equal(new(4), Opened.Nothing.Pick(Tab.Tribes).Pick(4));
        Assert.Equal(new(4), Opened.Nothing.Pick(Tab.Comps).Pick("12").Pick(4));
        Assert.Equal(new(null, Tab.Comps), new Opened(4).Pick(Tab.Comps));
        Assert.Equal((new(null, Tab.Hero), new(4)), (new Opened(4).Pick(Tab.Hero), Opened.Nothing.Pick(Tab.Hero).Pick(4)));
    }
}
