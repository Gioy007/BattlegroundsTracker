using System.Text.RegularExpressions;

namespace BgTracker;

/// <summary>Turns Power.log lines into readable Battlegrounds events.</summary>
public sealed partial class PowerParser(Action<string> emit)
{
    sealed class Entity
    {
        public string CardId = "";
        public string? Name;
        public readonly Dictionary<string, string> Tags = [];
        public string Tag(string tag) => Tags.GetValueOrDefault(tag, "");
        public int Int(string tag) => int.TryParse(Tags.GetValueOrDefault(tag), out var v) ? v : 0;
        public string Label => Name ?? CardId;
    }

    readonly Dictionary<int, Entity> entities = [];
    readonly Dictionary<int, string> playerNames = []; // PlayerID -> name
    int gameEntity, current, ourHero;
    bool inGame, boardShown;

    // Only GameState lines: PowerTaskList repeats the same data later, as the client animates it.
    [GeneratedRegex(@"^D [\d:.]+ GameState\.DebugPrint(Power|Game)\(\) - \s*(.*?)\s*$")] private static partial Regex LineRx();
    [GeneratedRegex(@"^tag=(\S+) value=(\S*)$")] private static partial Regex TagRx();
    [GeneratedRegex(@"^TAG_CHANGE Entity=(.+?) tag=(\S+) value=(\S*)")] private static partial Regex TagChangeRx();
    [GeneratedRegex(@"^FULL_ENTITY - (?:Creating ID=(\d+)|Updating (.+?)) CardID=(\S*)$")] private static partial Regex FullEntityRx();
    [GeneratedRegex(@"^(?:SHOW|CHANGE)_ENTITY - Updating Entity=(.+?) CardID=(\S*)$")] private static partial Regex ShowEntityRx();
    [GeneratedRegex(@"^HIDE_ENTITY - Entity=(.+?) tag=(\S+) value=(\S*)$")] private static partial Regex HideEntityRx();
    [GeneratedRegex(@"^(?:GameEntity|Player) EntityID=(\d+)")] private static partial Regex HeaderRx();
    [GeneratedRegex(@"^PlayerID=(\d+), PlayerName=(.*)$")] private static partial Regex PlayerNameRx();
    [GeneratedRegex(@"^\[entityName=(.*?) id=(\d+) ")] private static partial Regex BracketRx();

    public void Feed(string line)
    {
        var m = LineRx().Match(line);
        if (!m.Success) return;
        var text = m.Groups[2].Value;

        if (m.Groups[1].Value == "Game")
        {
            if (text.StartsWith("GameType="))
            {
                inGame = text.StartsWith("GameType=GT_BATTLEGROUNDS");
                if (inGame) emit($"Partita {text[9..]}");
            }
            else if (PlayerNameRx().Match(text) is { Success: true } p)
                playerNames[int.Parse(p.Groups[1].Value)] = p.Groups[2].Value;
            return;
        }

        if (text == "CREATE_GAME")
        {
            // shortcut: a reconnect also prints CREATE_GAME and loses the picked hero; handle it when reconnects show up in real logs.
            entities.Clear(); playerNames.Clear();
            ourHero = 0; inGame = false;
        }
        else if (TagRx().Match(text) is { Success: true } t)
            Get(current).Tags[t.Groups[1].Value] = t.Groups[2].Value;
        else if (TagChangeRx().Match(text) is { Success: true } tc)
        {
            var id = Resolve(tc.Groups[1].Value);
            Get(id).Tags[tc.Groups[2].Value] = tc.Groups[3].Value;
            if (inGame) OnTagChange(id, tc.Groups[2].Value, tc.Groups[3].Value);
        }
        else if (FullEntityRx().Match(text) is { Success: true } fe)
        {
            current = fe.Groups[1].Success ? int.Parse(fe.Groups[1].Value) : Resolve(fe.Groups[2].Value);
            Get(current).CardId = fe.Groups[3].Value;
        }
        else if (ShowEntityRx().Match(text) is { Success: true } se)
        {
            current = Resolve(se.Groups[1].Value);
            Get(current).CardId = se.Groups[2].Value;
        }
        else if (HideEntityRx().Match(text) is { Success: true } he)
            Get(Resolve(he.Groups[1].Value)).Tags[he.Groups[2].Value] = he.Groups[3].Value;
        else if (HeaderRx().Match(text) is { Success: true } h)
        {
            current = int.Parse(h.Groups[1].Value);
            if (text.StartsWith("GameEntity")) gameEntity = current;
        }
        else if (inGame && !boardShown && text.StartsWith("BLOCK_START BlockType=ATTACK") && Get(gameEntity).Int("BACON_IN_COMBAT_PHASE") == 1)
        {
            boardShown = true;
            var dummy = Player(dummy: true)?.Int("PLAYER_ID");
            var board = entities.Values
                .Where(e => e.Tag("CARDTYPE") == "MINION" && e.Tag("ZONE") == "PLAY" && e.Int("CONTROLLER") == dummy)
                .OrderBy(e => e.Int("ZONE_POSITION"))
                .Select(e => $"{e.Label} {e.Int("ATK")}/{e.Int("HEALTH") - e.Int("DAMAGE")}");
            emit($"  board avversario: {string.Join(", ", board)}");
        }
    }

    void OnTagChange(int id, string tag, string value)
    {
        if (id == gameEntity)
        {
            if (tag == "BACON_IN_COMBAT_PHASE" && value == "1")
            {
                boardShown = false;
                var opponentId = Player(dummy: false)?.Int("NEXT_OPPONENT_PLAYER_ID");
                var opponent = entities.Values.FirstOrDefault(e =>
                    e.Tag("CARDTYPE") == "HERO" && e.Int("PLAYER_ID") == opponentId && e.Int("BACON_COMBAT_PHASE_HERO") != 1);
                // In Battlegrounds the game TURN counts recruit and combat phases separately.
                emit($"Turno {(Get(gameEntity).Int("TURN") + 1) / 2}: combattimento contro {opponent?.Label ?? "?"}");
            }
            else if (tag == "BACON_IN_COMBAT_PHASE" && value == "0" && ourHero != 0)
            {
                var hero = Get(ourHero);
                emit($"Fine combattimento: vita {hero.Int("HEALTH") - hero.Int("DAMAGE")}, armatura {hero.Int("ARMOR")}");
            }
            else if (tag == "STATE" && value == "COMPLETE")
            {
                emit($"Fine partita: posizione {Get(ourHero).Int("PLAYER_LEADERBOARD_PLACE")}");
                inGame = false;
            }
        }
        // The first HERO_ENTITY change is the pick; later ones are temporary combat copies (e.g. the Duos teammate).
        else if (tag == "HERO_ENTITY" && ourHero == 0 && Get(id) == Player(dummy: false))
        {
            ourHero = int.Parse(value);
            var ourPlayerId = Get(id).Int("PLAYER_ID");
            // By the time GameState announces the pick, the other offers have already moved from HAND to GRAVEYARD.
            var offered = entities.Where(kv => kv.Value.Tag("CARDTYPE") == "HERO" && kv.Value.Int("CONTROLLER") == ourPlayerId
                    && (kv.Key == ourHero || kv.Value.Tag("ZONE") is "HAND" or "GRAVEYARD"))
                .Select(kv => kv.Value);
            emit($"Eroi offerti: {string.Join(", ", offered.Select(e => e.Label))}");
            emit($"Eroe scelto: {Get(ourHero).Label}");
        }
        // Tier and triples live on the hero entity, not on the Player entity.
        else if (id == ourHero && tag == "PLAYER_TECH_LEVEL") emit($"Tier {value}");
        else if (id == ourHero && tag == "PLAYER_TRIPLES") emit($"Triple: {value}");
    }

    Entity Get(int id) => entities.TryGetValue(id, out var e) ? e : entities[id] = new Entity();

    Entity? Player(bool dummy) => entities.Values.FirstOrDefault(e =>
        e.Tag("CARDTYPE") == "PLAYER" && (e.Int("BACON_DUMMY_PLAYER") == 1) == dummy);

    int Resolve(string reference)
    {
        if (int.TryParse(reference, out var id)) return id;
        if (reference == "GameEntity") return gameEntity;
        if (BracketRx().Match(reference) is { Success: true } b)
        {
            id = int.Parse(b.Groups[2].Value);
            if (!b.Groups[1].Value.StartsWith("UNKNOWN ENTITY")) Get(id).Name = b.Groups[1].Value;
            return id;
        }
        // A bare name is a player. Bob's dummy player shows up under changing names, so anything but ours is the dummy.
        var us = Player(dummy: false);
        var ourName = us is null ? null : playerNames.GetValueOrDefault(us.Int("PLAYER_ID"));
        var target = reference == ourName ? us : Player(dummy: true);
        return entities.FirstOrDefault(kv => kv.Value == target).Key;
    }
}
