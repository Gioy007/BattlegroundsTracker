namespace BgTracker;

/// <summary>The tabs of the Tier list, each with its entries; your hero's has none.</summary>
public enum Tab { None, Tribes, Comps, Keywords, Hero }

/// <summary>What is open in the Tier list: a Tier, and a tab with at most one entry.</summary>
/// <param name="Entry">The open entry: a Tribe or another group as the Tier list names it, a Comp's number, or a Keyword.</param>
public sealed record Opened(int? Tier = null, Tab Tab = Tab.None, string? Entry = null)
{
    public static readonly Opened Nothing = new();

    /// <summary>The group whose cards are listed; null for all.</summary>
    public string? Group => Tab == Tab.Tribes ? Entry : null;

    /// <summary>The Keyword whose cards are listed; null for all.</summary>
    public string? Keyword => Tab == Tab.Keywords ? Entry : null;

    /// <summary>Picks a Tier or leaves it. A Tribe or a Keyword keeps only its cards; anything else open makes way for the whole Tier.</summary>
    public Opened Pick(int tier) => Tier == tier ? this with { Tier = null } : (Group ?? Keyword) is null ? new(tier) : this with { Tier = tier };

    /// <summary>Opens a tab with its entries closed, or closes it. The Comps and your hero's tip have cards of any Tier, so they leave the one picked.</summary>
    public Opened Pick(Tab tab) => new(tab is Tab.Comps or Tab.Hero ? null : Tier, tab == Tab ? Tab.None : tab);

    /// <summary>Opens an entry in the place of the one that is open, or closes it.</summary>
    public Opened Pick(string entry) => this with { Entry = entry == Entry ? null : entry };
}
