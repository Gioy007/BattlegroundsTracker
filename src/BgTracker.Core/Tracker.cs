using System.Globalization;
using System.Text.RegularExpressions;

namespace BgTracker;

/// <summary>The tracker core: reads Power.log lines and keeps the state of the current Battlegrounds Game.</summary>
/// <param name="loadCards">Gives the card data, asked for at the log's first Game; without it cards show as card IDs.</param>
/// <param name="gamesDir">Where completed Games are saved; without it nothing is saved.</param>
/// <param name="launchStart">When the game launch that wrote the log began, from its launch folder: log lines carry only the time of day.</param>
/// <param name="memory">Reads your Rating and the Lobby tribes from the game's memory; without it the Rating is unknown
/// and the Lobby tribes come from the log.</param>
/// <param name="liveFrom">When the tracker started: lines logged from then on are live, the earlier ones are the log's past.</param>
/// <param name="newOddsEngine">Creates the combat odds engine; without it there are no Combat odds.</param>
public sealed partial class Tracker(Func<Cards>? loadCards = null, string? gamesDir = null, DateTime launchStart = default,
    IMemoryReader? memory = null, DateTime liveFrom = default, Func<ICombatOddsEngine>? newOddsEngine = null)
{
    /// <summary>The current Game, or the last one until the next starts; null outside Battlegrounds.</summary>
    public Game? Game { get; private set; }

    /// <summary>
    /// The Game the client is showing: it has its Placement as soon as its last Combat is computed, and stays here until the client has shown
    /// that Combat. Null after that and outside Battlegrounds.
    /// </summary>
    public Game? GameOnScreen => InAnyGame ? Game : null;

    /// <summary>True from the start of any game, Battlegrounds or not, until the client has shown its end.</summary>
    // shortcut: leaving a Game's last Combat for the menus without its end being shown would keep it on until the next game, follow the
    // scene changes in LoadingScreen.log when the turn panel stays up in the menus. No real log has it: PowerLog.Follow covers closing Hearthstone.
    public bool InAnyGame { get; private set; }

    /// <summary>Whether the latest read of your new Rating as a Game ended worked; null before one tells. A game update can break it.</summary>
    public bool? RatingWorks { get; private set; }

    /// <summary>Whether the latest read of the Lobby tribes worked; null before one tells. A game update can break it.</summary>
    public bool? LobbyTribesWork { get; private set; }

    /// <summary>The card data.</summary>
    public Cards Cards { get; private set; } = Cards.None;
    int build;

    sealed class Entity
    {
        public string CardId = "";
        public readonly Dictionary<string, string> Tags = [];
        public int PlaceOnScreen; // a hero's place on the leaderboard as the client shows it; 0 for none
        public bool FirstOnScreen; // whether the client shows a hero as the one of their Duos team who fights first in the next Combat
        public bool LockedOnScreen; // whether the client shows a hero at hero pick as one you can't pick
        public string ZoneOnScreen = ""; // its zone as the client shows it; empty until it does
        public string CardOnScreen = ""; // the card it is, its place in that zone, from 1, and the player it belongs to, as the client shows them
        public int PositionOnScreen, ControllerOnScreen;
        public (int First, int Second) NumbersOnScreen; // the numbers a Counter's card holds, as the client shows them
        public string Tag(string tag) => Tags.GetValueOrDefault(tag, "");
        public int Int(string tag) => int.TryParse(Tags.GetValueOrDefault(tag), out var v) ? v : 0;
    }

    readonly Dictionary<int, Entity> entities = [];
    readonly Dictionary<int, string> playerNames = []; // PlayerID -> name
    int gameEntity, currentEntity, clientEntity, ourHero;
    bool inGame, spectating, rated, ratingBeforeRead;
    bool boardUnknown; // memory hasn't told whose board is on screen in this recruit turn
    bool hoverUnknown, hoverTold; // memory hasn't told which portrait the cursor is on this turn; it has told one in this launch
    bool boardPending; // an opponent's hero entered the Combat and their board isn't seen yet
    readonly Dictionary<int, (int PlayerId, LastSeenBoard Board)> boardsToShow = []; // by the hero whose entrance the client has still to show
    DateTime now = launchStart, gameStart; // full dates of the latest line and of the current Game's CREATE_GAME

    // GameState lines, and the options we send. PowerTaskList repeats GameState's data later, as the client animates it: see SeeClientLine.
    [GeneratedRegex(@"^D (?<time>[\d:.]+) (?<source>GameState\.DebugPrintPower|GameState\.DebugPrintGame|GameState\.SendOption|GameState\.DebugPrintEntityChoices|GameState\.SendChoices|GameState\.DebugPrintEntitiesChosen|PowerTaskList\.DebugPrintPower)\(\) - \s*(?<text>.*?)\s*$")]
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
        SeeLine(line);
        FeedOddsEngine(line); // after the tracker has seen the line, so that the engine's snapshot belongs to the Game's latest Combat
    }

    void SeeLine(string line)
    {
        var m = LineRx().Match(line);
        if (!m.Success) return;
        var text = m.Groups["text"].Value;
        // Lines carry only the time of day: a time earlier than the previous line's means midnight has passed.
        if (TimeSpan.TryParse(m.Groups["time"].Value, CultureInfo.InvariantCulture, out var time))
            now = (time < now.TimeOfDay ? now.Date.AddDays(1) : now.Date) + time;

        var source = m.Groups["source"].Value;
        if (source == "GameState.SendOption") { CountAction(); return; }
        if (source == "PowerTaskList.DebugPrintPower") { SeeClientLine(text); return; }
        if (source is "GameState.DebugPrintEntityChoices" or "GameState.SendChoices" or "GameState.DebugPrintEntitiesChosen")
        {
            Game?.Choosing = source == "GameState.DebugPrintEntityChoices";
            UpdateHeroesToPick();
            return;
        }

        // An entity's tags come one per line: count once a minion's Tribes have all arrived.
        if (tribesChanged && !text.StartsWith("tag=")) CountLobbyTribes();
        // The Rating before a Game is read at its first live line: it doesn't change until the Game ends.
        if (inGame && !ratingBeforeRead && now >= liveFrom) (Game!.RatingBefore, ratingBeforeRead) = (ReadMemory(r => r.ReadRating(Game!.Mode)), true);
        ReadLobbyTribesFromMemory();

        if (source == "GameState.DebugPrintGame")
        {
            if (text.StartsWith("GameType="))
            {
                inGame = text.StartsWith("GameType=GT_BATTLEGROUNDS");
                if (inGame) Game = new(text.Contains("_DUO") ? Mode.Duos : Mode.Solo);
                rated = text is "GameType=GT_BATTLEGROUNDS" or "GameType=GT_BATTLEGROUNDS_DUO"; // not one against friends or the computer
                (ratingBeforeRead, lobbyTribesRead, lobbyTribesFromMemory) = (false, false, false);
            }
            else if (PlayerNameRx().Match(text) is { Success: true } p)
                playerNames[int.Parse(p.Groups[1].Value)] = p.Groups[2].Value;
            else if (text.StartsWith("BuildNumber=") && int.TryParse(text["BuildNumber=".Length..], out var b))
            {
                build = b;
                // Missing card data is tried again at each Game.
                if (Cards == Cards.None) (Cards, oddsEngine) = (loadCards?.Invoke() ?? Cards.None, null);
                CreateOddsEngine();
            }
            return;
        }

        if (text == "CREATE_GAME")
        {
            // shortcut: a reconnect also prints CREATE_GAME and loses the picked hero, handle it when reconnects show up in real logs.
            entities.Clear(); playerNames.Clear(); tribesSeen.Clear();
            ourHero = 0; inGame = false; pickOnScreen = false; Game = null; gameStart = now; InAnyGame = true;
            actions = 0; recruitStart = null; recruitTime = TimeSpan.Zero;
            gameHeader = newOddsEngine is null ? null : [];
            shopCards.Clear(); heldCards.Clear(); counterTags.Clear(); lasting.Clear(); nextTurn.Clear(); boardsToShow.Clear();
        }
        // Spectator markers, as in "================== Start Spectator Game ==================".
        else if (text.Contains("Begin Spectating") || text.Contains("Start Spectator")) spectating = true;
        else if (text.Contains("End Spectator Mode")) spectating = false;
        else if (TagRx().Match(text) is { Success: true } t)
        {
            Get(currentEntity).Tags[t.Groups[1].Value] = t.Groups[2].Value;
            // The place a hero is created with, before the first Combat, tells nothing: only its changes wait for the client.
            if (t.Groups[1].Value == "PLAYER_LEADERBOARD_PLACE") Get(currentEntity).PlaceOnScreen = int.Parse(t.Groups[2].Value);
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
        {
            Get(Resolve(he.Groups[1].Value)).Tags[he.Groups[2].Value] = he.Groups[3].Value;
        }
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

    // GameState gets a whole Combat from the server at once, and the client then takes up to a minute to show it. What the overlay shows
    // of the Game waits for the client, so that it never tells how a Combat ends before the client does.
    void SeeClientLine(string text)
    {
        // An entity's first tags come one per line, after the line that shows it.
        if (FullEntityRx().Match(text) is { Success: true } shown)
            SeeClientCard(shown.Groups[1].Success ? int.Parse(shown.Groups[1].Value) : Resolve(shown.Groups[2].Value), shown.Groups[3].Value);
        else if (ShowEntityRx().Match(text) is { Success: true } revealed) SeeClientCard(Resolve(revealed.Groups[1].Value), revealed.Groups[2].Value);
        else if (TagRx().Match(text) is { Success: true } first) SeeClientTag(clientEntity, first.Groups[1].Value, first.Groups[2].Value);
        if (TagChangeRx().Match(text) is not { Success: true } change) return;
        switch (change.Groups[1].Value, change.Groups[2].Value, change.Groups[3].Value)
        {
            case ("GameEntity", "STATE", "COMPLETE"): InAnyGame = false; break;
            case ("GameEntity", "TURN", var turn): Game?.Turn = BattlegroundsTurn(int.Parse(turn)); break;
            case ("GameEntity", "BACON_IN_COMBAT_PHASE", var phase):
                Game?.InCombat = phase == "1";
                if (phase == "1") { EmptyShop(); Game?.LookingAtTeammate = false; }
                else { StartRecruit(); UpdateHeld(); }
                UpdateCounters();
                break;
            case (var hero, "PLAYER_LEADERBOARD_PLACE", var place) when Game is not null:
                Get(Resolve(hero)).PlaceOnScreen = int.Parse(place);
                UpdateLeaderboard();
                break;
            case (_, "HERO_ENTITY", var hero) when boardsToShow.Remove(int.Parse(hero), out var seen): ShowOpponentBoard(seen.PlayerId, seen.Board); break;
            case (var player, "HERO_ENTITY", var hero) when Player(dummy: false) is { } us && Get(Resolve(player)) == us:
                SeeBoardOwner(Get(int.Parse(hero)).Int("PLAYER_ID") is not 0 and var owner && owner == us.Int("BACON_DUO_TEAMMATE_PLAYER_ID"));
                break;
            case (var player, "MULLIGAN_STATE", var state) when Get(Resolve(player)) == Player(dummy: false):
                (pickOnScreen, boardUnknown) = (state == "INPUT", false);
                UpdateHeroesToPick();
                break;
            case (var entity, var tag, var value) when IsCounterTag(tag): SeeCounterTag(Resolve(entity), tag, value); break;
            case (var entity, var tag, var value): SeeClientTag(Resolve(entity), tag, value); break;
        }
    }

    /// <summary>
    /// Sees whose board, or whose heroes to pick, are on screen in a Duos recruit turn or at hero pick. The log doesn't have it, so whoever feeds the tracker calls this now and then between lines.
    /// </summary>
    public void SeeBoardOnScreen()
    {
        if (Game is not { Mode: Mode.Duos } || recruitStart is null && !Picking || boardUnknown || now < liveFrom) return;
        var theirs = ReadMemory(r => r.ReadTeammateOnScreen());
        boardUnknown = theirs is null; // a read that fails can take long: not again before the next turn
        Game.LookingAtTeammate = theirs == true;
    }

    /// <summary>
    /// Sees which portrait of the leaderboard the game has under the cursor. The log doesn't have it, so whoever feeds the tracker calls this between lines.
    /// Until memory has told one, the cursor's place on the screen has to do.
    /// </summary>
    /// <param name="cursorOnPortrait">Whether the cursor is where the game draws the portraits: anywhere else there is nothing to read.</param>
    public void SeeHoveredHero(bool cursorOnPortrait)
    {
        if (Game is not { Leaderboard.Count: > 0 } || now < liveFrom) return;
        var hovered = !cursorOnPortrait ? "" : hoverUnknown ? null : ReadMemory(r => r.ReadHoveredHero());
        hoverUnknown |= hovered is null; // a read that fails can take long: not again before the next turn
        hoverTold |= hovered is { Length: > 0 };
        Game.HoveredHero = hoverTold ? hovered : null;
    }

    // The client shows which card an entity is, or turns it into another.
    void SeeClientCard(int id, string cardId)
    {
        clientEntity = id;
        if (!entities.TryGetValue(id, out var card)) return;
        card.CardOnScreen = cardId;
        SeeShopCard(card);
        SeeHeldCard(card);
        UpdateHeroesToPick();
    }

    // The client shows a tag of a card.
    void SeeClientTag(int id, string tag, string value)
    {
        if (!entities.TryGetValue(id, out var card)) return;
        var number = int.TryParse(value, out var parsed) ? parsed : 0;
        switch (tag)
        {
            case "BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT":
                card.FirstOnScreen = number == 1;
                if (Game is not null) UpdateLeaderboard();
                break;
            case "BACON_LOCKED_MULLIGAN_HERO": card.LockedOnScreen = number == 1; break;
            case "ZONE": card.ZoneOnScreen = value; break;
            case "ZONE_POSITION": card.PositionOnScreen = number; break;
            case "CONTROLLER": card.ControllerOnScreen = number; break;
            case FirstNumber: card.NumbersOnScreen.First = number; break;
            case SecondNumber: card.NumbersOnScreen.Second = number; break;
            default: return;
        }
        if (tag is "ZONE" or "ZONE_POSITION" or "CONTROLLER") SeeShopCard(card);
        if (tag is "ZONE" or "CONTROLLER") SeeHeldCard(card);
        if (tag is "ZONE" or FirstNumber or SecondNumber) SeeCounterCard(card, tag, number);
        if (tag is "ZONE" or "ZONE_POSITION" or "CONTROLLER" or "BACON_LOCKED_MULLIGAN_HERO") UpdateHeroesToPick();
    }

    // The game's TURN counts recruit and combat phases separately.
    static int BattlegroundsTurn(int turn) => (turn + 1) / 2;

    // Memory shows only the present, so it is read for live lines only, not for the log's past.
    T? ReadMemory<T>(Func<IMemoryReader, T> read) => now < liveFrom ? default : IMemoryReader.TryRead(memory, read);

    // A read that fails in a Game of ours, seen live from its start, tells that memory can't be read: in any other it may just come too late.
    bool MemoryShouldWork => memory is not null && !spectating && gameStart >= liveFrom;

    bool InCombat() => inGame && Get(gameEntity).Int("BACON_IN_COMBAT_PHASE") == 1;

    // Records the board of the opponent in the current Combat, once per Combat, as it entered: before Start of Combat effects and attacks.
    // In Duos each member of the opposing team enters the Combat with a fresh board.
    void SeeOpponentBoard()
    {
        if (Player(dummy: true) is not { } dummy || Game!.Combat is not { } combat) return;
        var hero = Get(dummy.Int("HERO_ENTITY"));
        var playerId = hero.Int("PLAYER_ID");
        // Bob, between opponents, has no PLAYER_ID.
        if (playerId == 0 || Game.LastSeenBoards.GetValueOrDefault(playerId)?.Turn == combat.Turn) return;
        var board = new LastSeenBoard(hero.CardId, combat.Turn, Minions(dummy), Deity(dummy.Int("BACON_OLD_GOD_ATTACK"), dummy.Int("BACON_OLD_GOD_HEALTH")));
        // The Combat opens with the first one; the Reserve board, and that it had to enter, wait for the client.
        if (Game.LastSeenBoards.Values.Any(b => b.Turn == combat.Turn)) boardsToShow.TryAdd(dummy.Int("HERO_ENTITY"), (playerId, board));
        else ShowOpponentBoard(playerId, board);
    }

    void ShowOpponentBoard(int playerId, LastSeenBoard board)
    {
        Game!.lastSeenBoards[playerId] = board;
        UpdateLeaderboard();
    }

    static MinionKeywords Keywords(Entity minion)
    {
        var has = MinionKeywords.None;
        foreach (var (tag, keyword) in KeywordTags) if (minion.Int(tag) == 1) has |= keyword;
        return has;
    }

    static readonly (string Tag, MinionKeywords Keyword)[] KeywordTags =
    [
        ("TAUNT", MinionKeywords.Taunt), ("DIVINE_SHIELD", MinionKeywords.DivineShield), ("REBORN", MinionKeywords.Reborn),
        ("WINDFURY", MinionKeywords.Windfury), ("VENOMOUS", MinionKeywords.Venomous), ("STEALTH", MinionKeywords.Stealth),
    ];

    // A player's minions in play, in board order.
    IReadOnlyList<Minion> Minions(Entity player) => [.. entities.Values
        .Where(e => e.Tag("CARDTYPE") == "MINION" && e.Tag("ZONE") == "PLAY" && e.Int("CONTROLLER") == player.Int("PLAYER_ID"))
        .OrderBy(e => e.Int("ZONE_POSITION"))
        .Select(e => new Minion(e.CardId, e.Int("ATK"), e.Int("HEALTH") - e.Int("DAMAGE"), e.Int("PREMIUM") == 1, Keywords(e)))];

    // One portrait per player: the first hero with a place, since a hero that dies gets a copy with its place too.
    // Duos teammates share their team's place, so they end up next to each other: the client puts whoever fights first next on top.
    void UpdateLeaderboard()
    {
        var us = Player(dummy: false);
        int[] ourTeam = [us?.Int("PLAYER_ID") ?? 0, us?.Int("BACON_DUO_TEAMMATE_PLAYER_ID") ?? 0];
        Game!.Leaderboard = [.. entities.Values
            .Where(e => e.Tag("CARDTYPE") == "HERO" && e.Int("PLAYER_ID") != 0 && e.PlaceOnScreen != 0)
            .DistinctBy(e => e.Int("PLAYER_ID"))
            .OrderBy(e => e.PlaceOnScreen).ThenByDescending(e => e.FirstOnScreen)
            .Select(e => new LeaderboardHero(e.CardId, !ourTeam.Contains(e.Int("PLAYER_ID")), Game.LastSeenBoards.GetValueOrDefault(e.Int("PLAYER_ID"))))];
    }

    void OnTagChange(int id, string tag, string value)
    {
        if (tag == "PLAYER_ID") UpdateLeaderboard();
        if (id == gameEntity)
        {
            if (tag == "TURN" && value == "1") StartRecruit();
            else if (tag == "BACON_IN_COMBAT_PHASE" && value == "1")
            {
                EndRecruit();
                var us = Player(dummy: false);
                var heroes = entities.Values.Where(e => e.Tag("CARDTYPE") == "HERO" && e.Int("PLAYER_ID") != 0 && e.Int("BACON_COMBAT_PHASE_HERO") != 1);
                var opponent = heroes.FirstOrDefault(e => e.Int("PLAYER_ID") == us?.Int("NEXT_OPPONENT_PLAYER_ID"));
                var teammate = heroes.FirstOrDefault(e => e.Int("PLAYER_ID") == us?.Int("BACON_DUO_TEAMMATE_PLAYER_ID")); // 0 in Solo, and no hero's
                // In Duos teammates share their team's place, and no one else has it.
                var opponentTeammate = Game!.Mode == Mode.Duos && opponent?.Int("PLAYER_LEADERBOARD_PLACE") is > 0 and var place
                    ? heroes.FirstOrDefault(e => e.Int("PLAYER_LEADERBOARD_PLACE") == place && e.Int("PLAYER_ID") != opponent.Int("PLAYER_ID")) : null;
                Game.Combat = new(BattlegroundsTurn(Get(gameEntity).Int("TURN")), opponent?.CardId, teammate?.CardId, opponentTeammate?.CardId);
                if (us is not null) Game.Board = Minions(us);
                if (Game.Combat.Turn == 1)
                {
                    CheckLobbyTribes();
                    // As the Game starts the client is still loading, and a read can fail.
                    Game.RatingBefore ??= ReadMemory(r => r.ReadRating(Game.Mode));
                }
            }
            else if (tag == "STATE" && value == "COMPLETE")
            {
                EndRecruit(); // a Game conceded during a recruit turn
                Game!.Placement = Get(ourHero).Int("PLAYER_LEADERBOARD_PLACE");
                inGame = false;
                // Saved only when seen from hero pick to end, and played by us.
                if (gamesDir != null && !spectating && Game.Hero is { } hero && Get(gameEntity).Tag("GAME_SEED") is { Length: > 0 } seed)
                {
                    var ratingAfter = ReadMemory(r => r.ReadRatingAfterGame());
                    if (ratingAfter is not null) RatingWorks = true;
                    else if (rated && MemoryShouldWork) RatingWorks = false;
                    History.Save(gamesDir, new(seed, Game.Mode, gameStart, now, build, hero, Game.Placement.Value, Game.Tier, Game.Triples, Game.Apm,
                        Game.RatingBefore, ratingAfter, Game.Board));
                }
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
