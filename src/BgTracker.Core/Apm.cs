namespace BgTracker;

// APM: Actions counted over recruit time only.
public sealed partial class Tracker
{
    int actions;
    DateTime? recruitStart; // set while a recruit turn is on screen
    TimeSpan recruitTime; // of the recruit turns already over

    // Every Action (buy, sell, play, refresh, freeze, tier up, hero power, reposition, Activate power, Duos pass) is one option we send.
    void CountAction()
    {
        if (recruitStart != null) actions++;
    }

    // The first recruit turn starts with the Game's first turn, each later one when the client has shown the Combat before it.
    void StartRecruit()
    {
        if (!inGame) return;
        (recruitStart, boardUnknown, hoverUnknown) = (now, false, false);
    }

    // APM changes only as a recruit turn ends, so it doesn't jump around on the first Actions of a turn.
    void EndRecruit()
    {
        if (recruitStart is not { } start) return;
        recruitTime += now - start;
        recruitStart = null;
        if (recruitTime > TimeSpan.Zero) Game!.Apm = (int)Math.Round(actions / recruitTime.TotalMinutes);
    }
}
