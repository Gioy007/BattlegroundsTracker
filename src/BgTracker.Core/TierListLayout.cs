namespace BgTracker;

/// <summary>How the Tier list fills its columns, in rows of one height: a group takes one for its name and one for each card.</summary>
public static class TierListLayout
{
    /// <summary>
    /// The groups column by column. A group goes whole into the next column when it doesn't fit under the ones before,
    /// and is split only when no column could hold it.
    /// </summary>
    /// <param name="first">The rows the first column holds, fewer than the others because of the buttons above it.</param>
    public static IReadOnlyList<IReadOnlyList<TierGroup>> Columns(IReadOnlyList<TierGroup> groups, int first, int others)
    {
        var columns = new List<List<TierGroup>> { new() };
        var free = first;
        foreach (var group in groups)
        {
            var rest = group;
            while (rest.Cards.Count + 1 > free)
            {
                if (rest.Cards.Count + 1 > others && free > 1)
                {
                    columns[^1].Add(rest with { Cards = [.. rest.Cards.Take(free - 1)] });
                    rest = rest with { Cards = [.. rest.Cards.Skip(free - 1)] };
                }
                columns.Add([]);
                free = others;
            }
            columns[^1].Add(rest);
            free -= rest.Cards.Count + 1;
        }
        return columns;
    }
}
