using BgTracker;

public class TierListLayoutTests
{
    static TierGroup Group(string name, int cards) => new(name, [.. Enumerable.Range(1, cards).Select(i => new Card { Id = $"{name}{i}" })]);

    static string[] Describe(IReadOnlyList<IReadOnlyList<TierGroup>> columns) => [.. columns.Select(c => string.Join(", ", c.Select(g => $"{g.Name} {g.Cards.Count}")))];

    [Theory]
    [InlineData(10, "Beast 4, Neutral 4")]    // two names and eight cards fit
    [InlineData(9, "Beast 4", "Neutral 4")]   // the second group moves whole
    [InlineData(4, "", "Beast 4, Neutral 4")] // the space under the buttons is too short for either
    public void AGroupThatDoesntFitGoesWholeIntoTheNextColumn(int first, params string[] expected)
    {
        Assert.Equal(expected, Describe(TierListLayout.Columns([Group("Beast", 4), Group("Neutral", 4)], first, others: 12)));
    }

    [Fact]
    public void AGroupLongerThanAnyColumnIsSplit()
    {
        var columns = TierListLayout.Columns([Group("Tier 1", 2), Group("Tier 2", 12)], first: 6, others: 8);

        Assert.Equal(["Tier 1 2, Tier 2 2", "Tier 2 7", "Tier 2 3"], Describe(columns));
        Assert.Equal(Group("Tier 2", 12).Cards.Select(c => c.Id), columns.SelectMany(c => c).Where(g => g.Name == "Tier 2").SelectMany(g => g.Cards).Select(c => c.Id));
    }
}
