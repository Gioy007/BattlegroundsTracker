namespace BgTracker;

/// <summary>A hero on screen at hero pick.</summary>
/// <param name="Locked">Whether you see it without being able to pick it, as the outer two without the season's pass.</param>
public sealed record HeroToPick(string Hero, bool Locked);

// Hero pick: the heroes in your hand from when the client lets you pick one until you do.
public sealed partial class Tracker
{
    bool pickOnScreen; // whether the client has got to hero pick, and not past it

    bool Picking => pickOnScreen && Game is { Choosing: true };

    void UpdateHeroesToPick()
    {
        if (Game is null || !Picking && Game.HeroesToPick.Count == 0) return;
        var ours = Player(dummy: false)?.Int("PLAYER_ID");
        Game.HeroesToPick = !Picking ? [] : [.. entities.Values
            .Where(e => e.Tag("CARDTYPE") == "HERO" && e.ZoneOnScreen == "HAND" && e.PositionOnScreen > 0 && e.ControllerOnScreen == ours)
            .OrderBy(e => e.PositionOnScreen)
            .Select(e => new HeroToPick(e.CardOnScreen, e.LockedOnScreen))];
    }
}
