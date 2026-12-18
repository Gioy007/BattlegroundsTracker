using System.Globalization;
using System.Text.RegularExpressions;

namespace BgTracker;

/// <summary>The tracker core: reads Power.log lines and keeps the state of the current Battlegrounds Game.</summary>
/// <param name="loadCards">Gives the card data of a game build, read from the log; without it cards show as card IDs.</param>
/// <param name="gamesDir">Where completed Games are saved; without it nothing is saved.</param>
/// <param name="launchStart">When the game launch that wrote the log began, from its launch folder: log lines carry only the time of day.</param>
/// <param name="memory">Reads your Rating and the Lobby tribes from the game's memory; without it the Rating is unknown
/// and the Lobby tribes come from the log.</param>
/// <param name="liveFrom">When the tracker started: lines logged from then on are live, the earlier ones are the log's past.</param>
public sealed partial class Tracker(Func<int, Cards>? loadCards = null, string? gamesDir = null, DateTime launchStart = default,
    IMemoryReader? memory = null, DateTime liveFrom = default)
{
    /// <summary>The current Game, or the last one until the next starts; null outside Battlegrounds.</summary>
    public Game? Game { get; private set; }

    /// <summary>The Game being played; null once it has its Placement, and outside Battlegrounds.</summary>
    public Game? GameInProgress => Game is { Placement: null } game ? game : null;

    /// <summary>True from the start of any game, Battlegrounds or not, until it ends.</summary>
    public bool InAnyGame { get; private set; }

    /// <summary>Card data of the game build in the log.</summary>
    public Cards Cards { get; private set; } = Cards.None;
    int build;

    sealed class Entity
    {
        public string CardId = "";
        public readonly Dictionary<string, string> Tags = [];
        public string Tag(string tag) => Tags.GetValueOrDefault(tag, "");
        public int Int(string tag) => int.TryParse(Tags.GetValueOrDefault(tag), out var v) ? v : 0;
    }

    readonly Dictionary<int, Entity> entities = [];
    readonly Dictionary<int, string> playerNames = []; // PlayerID -> name
    int gameEntity, currentEntity, ourHero, actions;
    int? ratingBefore;
    bool inGame, spectating, ratingBeforeRead, lobbyTribesRead, lobbyTribesFromMemory;
    bool boardPending; // an opponent's hero entered the Combat and their board isn't seen yet
    DateTime now = launchStart, gameStart; // full dates of the latest line and of the current Game's CREATE_GAME
    DateTime? recruitStart; // set while a recruit phase is on screen
    TimeSpan recruitTime; // of the recruit phases already over

    // GameState lines, and the options we send. PowerTaskList repeats GameState's data later, as the client animates it:
    // it is read only for when a Combat ends on screen.
    [GeneratedRegex(@"^D (?<time>[\d:.]+) (?<source>GameState\.DebugPrintPower|GameState\.DebugPrintGame|GameState\.SendOption|PowerTaskList\.DebugPrintPower)\(\) - \s*(?<text>.*?)\s*$")]
    private static partial Regex LineRx();
    [GeneratedRegex(@"^tag=(\S+) value=(\S*)$")] private static partial Regex TagRx();
    [GeneratedRegex(@"^TAG_CHANGE Entity=(.+?) tag=(\S+) value=(\S*)")] private static partial Regex TagChangeRx();
    [GeneratedRegex(@"^FULL_ENTITY - (?:Creating ID=(\d+)|Updating (.+?)) CardID=(\S*)$")] private static partial Regex FullEntityRx();
    [GeneratedRegex(@"^(?:SHOW|CHANGE)_ENTITY - Updating Entity=(.+?) CardID=(\S*)$")] private static partial Regex ShowEntityRx();
    [GeneratedRegex(@"^HIDE_ENTITY - Entity=(.+?) tag=(\S+) value=(\S*)$")] private static partial Regex HideEntityRx();
    [GeneratedRegex(@"^(?:GameEntity|Player) EntityID=(\d+)")] private static partial Regex HeaderRx();
    [GeneratedRegex(@"^PlayerID=(\d+), PlayerName=(.*)$")] private static partial Regex PlayerNameRx();
    [GeneratedRegex(@"^\[entityName=.*? id=(\d+) ")] private static partial Regex BracketRx();

    public void Feed(string line)
    {
        var m = LineRx().Match(line);
        if (!m.Success) return;
        var text = m.Groups["text"].Value;
        // Lines carry only the time of day: a time earlier than the previous line's means midnight has passed.
        if (TimeSpan.TryParse(m.Groups["time"].Value, CultureInfo.InvariantCulture, out var time))
            now = (time < now.TimeOfDay ? now.Date.AddDays(1) : now.Date) + time;

        var source = m.Groups["source"].Value;
        // Every Action (buy, sell, play, refresh, freeze, tier up, hero power, reposition, Activate power, Duos pass) is one option we send.
        if (source == "GameState.SendOption")
        {
            if (recruitStart != null) actions++;
            return;
        }
        // GameState gets a whole Combat from the server at once; the next recruit phase starts when the client has shown it.
        if (source == "PowerTaskList.DebugPrintPower")
        {
            if (inGame && text == "TAG_CHANGE Entity=GameEntity tag=BACON_IN_COMBAT_PHASE value=0") recruitStart = now;
            return;
        }

        // An entity's tags come one per line: count once a minion's Tribes have all arrived.
        if (tribesChanged && !text.StartsWith("tag=")) CountLobbyTribes();
        // The Rating before a Game is read at its first live line: it doesn't change until the Game ends.
        if (inGame && !ratingBeforeRead && now >= liveFrom) (ratingBefore, ratingBeforeRead) = (ReadMemory(r => r.ReadRating(Game!.Mode)), true);
        // The Lobby tribes are read once, at the first live line from hero pick on: the log's take over only if that fails.
        // shortcut: no retry if the game hasn't filled them in yet at that moment, retry each turn if live Games still list every Tribe after the pick.
        if (inGame && ourHero != 0 && !lobbyTribesRead && now >= liveFrom)
        {
            lobbyTribesRead = true;
            if (ReadMemory(r => r.ReadLobbyTribes()) is { Count: > 0 } races && races.All(Races.ContainsKey))
            {
                Game!.LobbyTribes = [.. races.Select(race => Races[race]).Order()];
                lobbyTribesFromMemory = true;
            }
        }

        if (source == "GameState.DebugPrintGame")
        {
            if (text.StartsWith("GameType="))
            {
                inGame = text.StartsWith("GameType=GT_BATTLEGROUNDS");
                if (inGame) Game = new(text.Contains("_DUO") ? Mode.Duos : Mode.Solo);
                (ratingBefore, ratingBeforeRead, lobbyTribesRead, lobbyTribesFromMemory) = (null, false, false, false);
            }
            else if (PlayerNameRx().Match(text) is { Success: true } p)
                playerNames[int.Parse(p.Groups[1].Value)] = p.Groups[2].Value;
            else if (text.StartsWith("BuildNumber=") && int.TryParse(text["BuildNumber=".Length..], out var b))
            {
                build = b;
                // Card data missing or of another build (patch day) is tried again at each Game until it is this build's.
                if (b != Cards.Build) Cards = loadCards?.Invoke(b) ?? Cards.None;
            }
            return;
        }

        if (text == "CREATE_GAME")
        {
            // shortcut: a reconnect also prints CREATE_GAME and loses the picked hero, handle it when reconnects show up in real logs.
            entities.Clear(); playerNames.Clear(); tribesSeen.Clear();
            ourHero = 0; inGame = false; Game = null; gameStart = now; InAnyGame = true;
            actions = 0; recruitStart = null; recruitTime = TimeSpan.Zero;
        }
        // Spectator markers, as in "================== Start Spectator Game ==================".
        else if (text.Contains("Begin Spectating") || text.Contains("Start Spectator")) spectating = true;
        else if (text.Contains("End Spectator Mode")) spectating = false;
        else if (TagRx().Match(text) is { Success: true } t)
        {
            Get(currentEntity).Tags[t.Groups[1].Value] = t.Groups[2].Value;
            SeeTribe(currentEntity, t.Groups[1].Value, t.Groups[2].Value);
        }
        else if (TagChangeRx().Match(text) is { Success: true } tc)
        {
            var id = Resolve(tc.Groups[1].Value);
            var heroChange = InCombat() && tc.Groups[2].Value == "HERO_ENTITY" && Get(id) == Player(dummy: true);
            // No block may come between an opponent's hero entering with an empty board and leaving: see it as it leaves.
            if (heroChange && boardPending) SeeOpponentBoard();
            Get(id).Tags[tc.Groups[2].Value] = tc.Groups[3].Value;
            boardPending |= heroChange;
            SeeTribe(id, tc.Groups[2].Value, tc.Groups[3].Value);
            if (id == gameEntity && tc.Groups[2].Value == "STATE" && tc.Groups[3].Value == "COMPLETE") InAnyGame = false;
            if (inGame) OnTagChange(id, tc.Groups[2].Value, tc.Groups[3].Value);
        }
        else if (FullEntityRx().Match(text) is { Success: true } fe)
        {
            currentEntity = fe.Groups[1].Success ? int.Parse(fe.Groups[1].Value) : Resolve(fe.Groups[2].Value);
            Get(currentEntity).CardId = fe.Groups[3].Value;
        }
        else if (ShowEntityRx().Match(text) is { Success: true } se)
        {
            currentEntity = Resolve(se.Groups[1].Value);
            Get(currentEntity).CardId = se.Groups[2].Value;
        }
        else if (HideEntityRx().Match(text) is { Success: true } he)
            Get(Resolve(he.Groups[1].Value)).Tags[he.Groups[2].Value] = he.Groups[3].Value;
        else if (HeaderRx().Match(text) is { Success: true } h)
        {
            currentEntity = int.Parse(h.Groups[1].Value);
            if (text.StartsWith("GameEntity")) gameEntity = currentEntity;
        }
        // An opponent's hero and board enter the Combat in one block: the next one is the first Start of Combat effect, or the first attack.
        else if (boardPending && InCombat() && text.StartsWith("BLOCK_START"))
        {
            boardPending = false;
            SeeOpponentBoard();
        }
    }

    // Memory shows only the present, so it is read for live lines only, not for the log's past.
    T? ReadMemory<T>(Func<IMemoryReader, T> read) => now < liveFrom ? default : IMemoryReader.TryRead(memory, read);

    bool InCombat() => inGame && Get(gameEntity).Int("BACON_IN_COMBAT_PHASE") == 1;

    readonly HashSet<(int Entity, string Tribe)> tribesSeen = [];
    bool tribesChanged;

    // A shop minion loses its BACON_SUBSET_ tag when bought, and may get it before IS_BACON_POOL_MINION: remember tags, count later.
    void SeeTribe(int id, string tag, string value)
    {
        if (!inGame || value != "1") return;
        tribesChanged |= tag == "IS_BACON_POOL_MINION"
            || tag.StartsWith("BACON_SUBSET_") && Tribe(tag["BACON_SUBSET_".Length..]) is { } tribe && tribesSeen.Add((id, tribe));
    }

    // Lobby tribes from the log: the five Tribes most pool minions were tagged with. Only minions with one Tribe count:
    // a dual-tribe minion is in the pool when either of its Tribes is, so its other one may be outside the lobby.
    void CountLobbyTribes()
    {
        tribesChanged = false;
        var top = tribesSeen.GroupBy(s => s.Entity)
            .Where(minion => minion.Count() == 1 && Get(minion.Key).Int("IS_BACON_POOL_MINION") == 1)
            .CountBy(minion => minion.Single().Tribe)
            .OrderByDescending(c => c.Value).Take(5).Select(c => c.Key).Order().ToList();
        if (top.Count == 5 && !lobbyTribesFromMemory && !(Game!.LobbyTribes ?? []).SequenceEqual(top)) Game.LobbyTribes = top;
    }

    // BACON_SUBSET_ tags name some Tribes differently from cards.json's races; ALL and TOTEM are not Tribes.
    static string? Tribe(string subset) => subset switch
    {
        "MECH" => "MECHANICAL", "QUILLBOAR" => "QUILBOAR", "ELEMENTALS" => "ELEMENTAL", "ALL" or "TOTEM" => null, _ => subset,
    };

    // The game's race IDs (TAG_RACE, as in HearthSim's enums) of the Battlegrounds Tribes, named as in cards.json's races.
    // shortcut: one ID missing here makes the tracker drop memory's Lobby tribes for the log's, add it when a patch brings a new Tribe.
    static readonly Dictionary<int, string> Races = new()
    {
        [11] = "UNDEAD", [14] = "MURLOC", [15] = "DEMON", [17] = "MECHANICAL", [18] = "ELEMENTAL",
        [20] = "BEAST", [23] = "PIRATE", [24] = "DRAGON", [43] = "QUILBOAR", [92] = "NAGA",
    };

    // Records the board of the opponent now fighting, once per Combat, as it entered: before Start of Combat effects and attacks.
    // In Duos each member of the opposing team enters the Combat with a fresh board.
    void SeeOpponentBoard()
    {
        if (Player(dummy: true) is not { } dummy || Game!.Combat is not { } combat) return;
        var hero = Get(dummy.Int("HERO_ENTITY"));
        var playerId = hero.Int("PLAYER_ID");
        // Bob, between opponents, has no PLAYER_ID.
        if (playerId == 0 || Game.LastSeenBoards.GetValueOrDefault(playerId)?.Turn == combat.Turn) return;
        Game.lastSeenBoards[playerId] = new(hero.CardId, combat.Turn, [.. entities.Values
            .Where(e => e.Tag("CARDTYPE") == "MINION" && e.Tag("ZONE") == "PLAY" && e.Int("CONTROLLER") == dummy.Int("PLAYER_ID"))
            .OrderBy(e => e.Int("ZONE_POSITION"))
            .Select(e => new Minion(e.CardId, e.Int("ATK"), e.Int("HEALTH") - e.Int("DAMAGE"), e.Int("PREMIUM") == 1))]);
        UpdateLeaderboard();
    }

    // One portrait per player: the first hero with a place, since a hero that dies gets a copy with its place too.
    // Duos teammates share their team's place, so they end up next to each other.
    // shortcut: teammates keep the order their heroes were created in, unverified on the Duos client, check it there when a hover shows the wrong board.
    void UpdateLeaderboard()
    {
        var us = Player(dummy: false);
        int[] ourTeam = [us?.Int("PLAYER_ID") ?? 0, us?.Int("BACON_DUO_TEAMMATE_PLAYER_ID") ?? 0];
        Game!.Leaderboard = [.. entities.Values
            .Where(e => e.Tag("CARDTYPE") == "HERO" && e.Int("PLAYER_ID") != 0 && e.Int("PLAYER_LEADERBOARD_PLACE") != 0)
            .DistinctBy(e => e.Int("PLAYER_ID"))
            .OrderBy(e => e.Int("PLAYER_LEADERBOARD_PLACE"))
            .Select(e => new LeaderboardHero(e.CardId, !ourTeam.Contains(e.Int("PLAYER_ID")), Game.LastSeenBoards.GetValueOrDefault(e.Int("PLAYER_ID"))))];
    }

    void OnTagChange(int id, string tag, string value)
    {
        if (tag is "PLAYER_LEADERBOARD_PLACE" or "PLAYER_ID") UpdateLeaderboard();
        if (id == gameEntity)
        {
            // In Battlegrounds the game TURN counts recruit and combat phases separately.
            if (tag == "TURN")
            {
                Game!.Turn = (int.Parse(value) + 1) / 2;
                if (value == "1") recruitStart = now;
            }
            else if (tag == "BACON_IN_COMBAT_PHASE" && value == "1")
            {
                EndRecruit();
                var opponentId = Player(dummy: false)?.Int("NEXT_OPPONENT_PLAYER_ID");
                var opponent = entities.Values.FirstOrDefault(e =>
                    e.Tag("CARDTYPE") == "HERO" && e.Int("PLAYER_ID") == opponentId && e.Int("BACON_COMBAT_PHASE_HERO") != 1);
                Game!.Combat = new(Game.Turn, opponent?.CardId);
            }
            else if (tag == "STATE" && value == "COMPLETE")
            {
                EndRecruit(); // a Game conceded during a recruit phase
                Game!.Placement = Get(ourHero).Int("PLAYER_LEADERBOARD_PLACE");
                inGame = false;
                // Saved only when seen from hero pick to end, and played by us.
                if (gamesDir != null && !spectating && Game.Hero is { } hero && Get(gameEntity).Tag("GAME_SEED") is { Length: > 0 } seed)
                    History.Save(gamesDir, new(seed, Game.Mode, gameStart, now, build, hero, Game.Placement.Value, Game.Tier, Game.Triples, Game.Apm,
                        ratingBefore, ReadMemory(r => r.ReadRatingAfterGame())));
            }
        }
        // The first HERO_ENTITY change is the pick; later ones are temporary combat copies (e.g. the Duos teammate).
        else if (tag == "HERO_ENTITY" && ourHero == 0 && Get(id) == Player(dummy: false))
        {
            ourHero = int.Parse(value);
            var ourPlayerId = Get(id).Int("PLAYER_ID");
            // By the time GameState announces the pick, the other offers have already moved from HAND to GRAVEYARD.
            Game!.HeroesOffered = [.. entities
                .Where(kv => kv.Value.Tag("CARDTYPE") == "HERO" && kv.Value.Int("CONTROLLER") == ourPlayerId
                    && (kv.Key == ourHero || kv.Value.Tag("ZONE") is "HAND" or "GRAVEYARD"))
                .Select(kv => kv.Value.CardId)];
            Game.Hero = Get(ourHero).CardId;
        }
        // Tier and triples live on the hero entity, not on the Player entity.
        else if (id == ourHero && tag == "PLAYER_TECH_LEVEL") Game!.Tier = int.Parse(value);
        else if (id == ourHero && tag == "PLAYER_TRIPLES") Game!.Triples = int.Parse(value);
    }

    // APM changes only as a recruit phase ends, so it doesn't jump around on the first Actions of a turn.
    void EndRecruit()
    {
        if (recruitStart is not { } start) return;
        recruitTime += now - start;
        recruitStart = null;
        if (recruitTime > TimeSpan.Zero) Game!.Apm = (int)Math.Round(actions / recruitTime.TotalMinutes);
    }

    Entity Get(int id) => entities.TryGetValue(id, out var e) ? e : entities[id] = new Entity();

    Entity? Player(bool dummy) => entities.Values.FirstOrDefault(e =>
        e.Tag("CARDTYPE") == "PLAYER" && (e.Int("BACON_DUMMY_PLAYER") == 1) == dummy);

    int Resolve(string reference)
    {
        if (int.TryParse(reference, out var id)) return id;
        if (reference == "GameEntity") return gameEntity;
        if (BracketRx().Match(reference) is { Success: true } b) return int.Parse(b.Groups[1].Value);
        // A bare name is a player. Bob's dummy player shows up under changing names, so anything but ours is the dummy.
        var us = Player(dummy: false);
        var ourName = us is null ? null : playerNames.GetValueOrDefault(us.Int("PLAYER_ID"));
        var target = reference == ourName ? us : Player(dummy: true);
        return entities.FirstOrDefault(kv => kv.Value == target).Key;
    }
}
