namespace BgTracker;

// APM: Actions counted over recruit time only.
public sealed partial class Tracker
{
    int actions;
    DateTime? recruitStart; // set while a recruit phase is on screen
    TimeSpan recruitTime; // of the recruit phases already over

    // Every Action (buy, sell, play, refresh, freeze, tier up, hero power, reposition, Activate power, Duos pass) is one option we send.
    // GameState gets a whole Combat from the server at once; the next recruit phase starts when the client has shown it.
    void SeeRecruitLine(string source, string text)
    {
        if (source == "GameState.SendOption") { if (recruitStart != null) actions++; }
        else if (inGame && text == "TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0") recruitStart = now;
    }

    // APM changes only as a recruit phase ends, so it doesn't jump around on the first Actions of a turn.
    void EndRecruit()
    {
        if (recruitStart is not { } start) return;
        recruitTime += now - start;
        recruitStart = null;
        if (recruitTime > TimeSpan.Zero) Game!.Apm = (int)Math.Round(actions / recruitTime.TotalMinutes);
    }
}
