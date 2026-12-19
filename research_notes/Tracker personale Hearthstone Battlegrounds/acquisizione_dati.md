# How third-party trackers get live game data from the Hearthstone client (Battlegrounds focus, Windows, state as of Dec 2026)

> Corrected by real logs (Dec 2026): Tier, triples and Placement change on the hero entity. Verified facts live in `docs/power-log.md`.

Method note: almost everything below comes from reading source code on GitHub with the GitHub API, not from blog posts. Firestone's TypeScript, its C# Power.log converter, its UnitySpy-based memory reader, HearthSim's python-hslog and python-hearthstone, and HearthSim's public test logs are all still public. HDT and HSTracker are no longer public (see Q6). For HDT, the most recent public code I could find is an unofficial GitHub fork whose latest commit is labelled "1.60.7" (2026-11-18). It is cited as `beexped7valorant-cmd/Hearthstone-Deck-Tracker`. Treat it as a snapshot of HDT's code before the repo was emptied, not as an official source.

## Q1: Log files: where they are, what log.config must contain, how trackers turn logging on

### Takeaway
There are two places to know about:
- **Config:** `%LOCALAPPDATA%\Blizzard\Hearthstone\log.config`. It needs one `[Section]` per log, with `FilePrinting=true` and `LogLevel=1`, and `Verbose=true` for Power.
- **Output:** a per-session subfolder with a timestamp in its name, under `<Hearthstone install dir>\Logs\`. Trackers pick the newest subfolder.

Both Firestone and HDT write or fix `log.config` themselves. Firestone also writes `client.config` in the install folder with `[Log] FileSizeLimit.Int=-1`.

### Cited Findings
- **Where HDT puts log.config.** The path is `Environment.SpecialFolder.LocalApplicationData` + `Blizzard\Hearthstone` + `log.config`, i.e. `%LOCALAPPDATA%\Blizzard\Hearthstone\log.config`. — [HDT fork, LogConfigConstants.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigConstants.cs)
- **Non-default clients.** HDT handles clients started with `-uid <product>`. These keep their config in `%LOCALAPPDATA%\Blizzard\Hearthstone\<uid>\log.config`, unless the uid is the default `hs_beta`. HDT reads the uid from the process command line with a regex. — [HDT fork, LogConfigConstants.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigConstants.cs)
- **Firestone on pre-release clients.** Firestone uses `<LocalAppData>/Blizzard/Hearthstone/hs_event_1/log.config` when `isPreReleaseBuild` is set. Otherwise it uses `<LocalAppData>/Blizzard/Hearthstone/log.config`. — [Firestone hs-client-config.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/legacy/feature-shell/src/lib/js/services/hs-client-config.service.ts)
- **Sections HDT requires** (`RequiredConfigItems`): `Achievements`, `Arena`, `FullScreenFX`, `LoadingScreen` and `Power`. Only `Power` is flagged verbose (`Verbose => new [] { "Power" }`). A source comment says FullScreenFX "is no longer used as of Hearthstone 25.0.0" but is kept so that existing configs don't need an update. — [HDT fork, LogConfigConstants.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigConstants.cs)
- **How HDT parses log.config.** It parses each `[Name]` block with regexes for `LogLevel=(\d+)`, `FilePrinting=(\w+)`, `ConsolePrinting=(\w+)`, `ScreenPrinting=(\w+)` and `Verbose=(\w+)`. It removes the read-only attribute from log.config if one is set, and the file has an error path "Could not remove read-only from log.config". ConsolePrinting is controlled by the HDT setting `LogConfigConsolePrinting` (default false). — [HDT fork, LogConfigConstants.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigConstants.cs); [LogConfigUpdater.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigUpdater.cs); [Config.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Config.cs)
- **Firestone's target log.config.** Each of the sections below gets `LogLevel=1`, `FilePrinting=true`, `ConsolePrinting=false` and `ScreenPrinting=false`:
  - `[Power]`, with `Verbose=true`
  - `[Achievements]`, with `Verbose=true`
  - `[Net]`, with `Verbose=false`
  - `[FullScreenFX]`, with `Verbose=true`
  - `[Decks]`, with `Verbose=false`
  - `[Arena]`
  - `[LoadingScreen]`

  Firestone parses the existing file and merges in the target config (`updateConfig`). It rewrites the file only if something differs, and it does this on game start (`gameStatus.onGameStart(() => this.writeConfig())`). — [Firestone hs-client-config.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/legacy/feature-shell/src/lib/js/services/hs-client-config.service.ts)
- **Firestone also writes client.config.** It writes `<install dir>\client.config` with the content `[Log]\nFileSizeLimit.Int=-1`, and re-reads the file to check that the write worked. — [Firestone hs-client-config.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/legacy/feature-shell/src/lib/js/services/hs-client-config.service.ts)
- **Logs Firestone actually tails:** `Power.log`, `Net.log` (used for end-of-season rewards and similar) and `Hearthstone.log` (`hsLogsWatcher.receiveLogLine`). — [Firestone log-register.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/legacy/feature-shell/src/lib/js/services/log-register.service.ts)
- **Logs HDT tails:** `Achievements`, `Power`, `Arena` and `LoadingScreen`. The log directory is `Path.Combine(Config.HearthstoneDirectory, Config.HearthstoneLogsDirectoryName)`. The defaults are `C:\Program Files (x86)\Hearthstone` and `"Logs"`. If the directory isn't known, HDT waits for the Hearthstone process and takes the directory from `proc.MainModule.FileName`. — [HDT fork, LogWatcherManager.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/LogWatcherManager.cs); [Config.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Config.cs)
- **How Firestone finds the install directory**, in order:
  1. the Overwolf running-game `executionPath`, cut at `hearthstone.exe` (or `hearthstone beta launcher.exe`)
  2. the Overwolf game DB `LauncherPath`
  3. the user's preference `gameInstallPath`
  4. the fallback `C:\Program Files (x86)\Hearthstone\`

  It then lists `<base>Logs` and picks the subfolder whose name has the newest timestamp matching `(\d{4})_(\d{2})_(\d{2})_(\d{2})_(\d{2})_(\d{2})`. If there are no such subfolders, it uses `Logs` itself. — [Firestone log-utils.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/shared/common/service/src/lib/services/log-utils.service.ts)
- **Log line filters.** HDT's LoadingScreen watcher keeps lines that start with `LoadingScreen.OnSceneLoaded`, `Gameplay`, `LoadingScreen.OnScenePreUnload` or `MulliganManager.HandleGameStart`. — [HDT fork, LogWatcherManager.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/LogWatcherManager.cs)

### Inferences
- **Minimal log.config for a home-made BG tracker:** `[Power]` (verbose), plus `[LoadingScreen]` for scene and menu transitions and game start/end. Add `[Net]` or `[Achievements]` only if you need things outside the game. Write the file before Hearthstone starts. Both trackers rewrite it at game start or tracker start, which suggests the client reads it only at launch: after changing it, the user has to restart Hearthstone. I found no explicit statement of this in the code I read.
- **Why `client.config` matters.** `FileSizeLimit.Int=-1` most likely turns off the client's per-file log size cap. Without it, a long BG game, whose verbose Power.log is easily tens of MB, could be cut off. The HearthSim test log `139963_battlegrounds_perfect_game.power.log` is about 32.9 MB for one game.
- **Install path.** Get it from the running `Hearthstone.exe` process path rather than hard-coding `C:\Program Files (x86)\Hearthstone`. Both trackers do this.

### Gaps
- I couldn't confirm the exact folder-name prefix of the per-session subfolders. Both trackers only rely on the timestamp part or on creation time. Users commonly report `Hearthstone_YYYY_MM_DD_HH_MM_SS`, but I didn't verify that in a primary source.
- I found no official Blizzard documentation of `log.config` or `client.config`. Everything here is reverse-engineered by the trackers.
- I didn't read the full `LogConfigUpdater` logic, for example whether HDT prompts for a Hearthstone restart.

## Q2: Power.log format and how trackers turn it into an entity/tag model

### Takeaway
Power.log is a timestamped text stream. Lines come from `GameState.DebugPrintPower()`, `GameState.DebugPrintGame()`, `GameState.DebugPrintEntityChoices()`, `PowerTaskList.DebugPrintPower()`, `PowerProcessor.EndCurrentTaskList` and others. They describe:
- `CREATE_GAME`, then `GameEntity` and `Player` entries with their initial tags
- `FULL_ENTITY` / `SHOW_ENTITY` / `HIDE_ENTITY` / `CHANGE_ENTITY`, each followed by indented `tag=X value=Y` lines
- `TAG_CHANGE` lines
- `BLOCK_START` / `BLOCK_END` nesting, plus `META_DATA`, choices and options

Trackers keep a dictionary of entity ID to entity, each with a tag dictionary, and apply every packet in order. python-hslog's `EntityTreeExporter` is the clearest public reference.

### Cited Findings
- **python-hslog's model.** It parses Power.log line by line with regexes into a "Packet Tree" of nestable Block packets. Packet types are `CreateGame`, `CreateGame.Player`, `Block`, `FullEntity`, `HideEntity`, `ShowEntity`, `ChangeEntity`, `TagChange`, `MetaData`, `Choices`, `SendChoices`, `ChosenEntities`, `Options`, `Option`, `SendOption`, `ResetGame` and `SubSpell`. `EntityTreeExporter` "simulates each packet" to build a `hearthstone.entities.Game`, whose entities each carry a `tags` dict. `FriendlyPlayerExporter` works out the friendly player, meaning the bottom player whose cards are revealed. The README says behaviour is undefined for a "double-spectate" log. — [python-hslog README](https://github.com/HearthSim/python-hslog)
- **Line grammar,** per the hslog regexes in tokens.py:
  - Line prefix: `^([DWE]) ([\d:.]+) (.+)$`, i.e. level, `HH:MM:SS.fffffff`, then the rest.
  - Method and payload: `([^(]+)\(\) - (.+)$`.
  - Game entity: `GameEntity EntityID=(\d+)`.
  - Player: `Player EntityID=N PlayerID=N GameAccountId=[hi=N lo=N]`.
  - Entity creation: `FULL_ENTITY - Creating ID=N CardID=X`, and `FULL_ENTITY - Updating <entity> CardID=X`.
  - Reveal, hide, transform: `SHOW_ENTITY - Updating Entity=<e> CardID=X`, `HIDE_ENTITY - Entity=<e> tag=T value=V`, `CHANGE_ENTITY - Updating Entity=<e> CardID=X`.
  - Tag change: `TAG_CHANGE Entity=<e> tag=T value=V [DEF CHANGE]`.
  - Blocks: the current form is `BLOCK_START BlockType=T Entity=<e> EffectCardId=X EffectIndex=N Target=<e> SubOption=N [TriggerKeyword=K]`, closed by `BLOCK_END`.
  - Other packets: `META_DATA - Meta=M Data=<e> InfoCount=N`, `RESET_GAME`, `SUB_SPELL_START/END`, `SHUFFLE_DECK PlayerID=N`, `CACHED_TAG_FOR_DORMANT_CHANGE`, `VO_SPELL`.
  - Player names: `PlayerID=(\d+), PlayerName=(.*)`, which comes from `DebugPrintGame`.
  - Choices: `id=N Player=<e> TaskList=N ChoiceType=T CountMin=N CountMax=N`.
  - Entity references are `GameEntity`, a player name, `UNKNOWN HUMAN PLAYER`, a bracketed `[... id=N ...]` descriptor, or a bare integer ID.

  — [python-hslog tokens.py](https://github.com/HearthSim/python-hslog/blob/HEAD/hslog/tokens.py)
- **Real BG excerpt.** From HearthSim's public test log, build 139963, so this is a historical sample. Timestamps, indentation and tag names are as in the log; the player's BattleTag is redacted:
  ```
  D 13:17:54.2795495 GameState.DebugPrintPower() - CREATE_GAME
  D ... GameState.DebugPrintPower() -     Player EntityID=14 PlayerID=5 GameAccountId=[hi=144115198130930503 lo=38593682]
  D ... GameState.DebugPrintPower() -         tag=HERO_ENTITY value=33
  D ... GameState.DebugPrintPower() -         tag=NEXT_OPPONENT_PLAYER_ID value=4
  D ... GameState.DebugPrintPower() -         tag=PLAYER_TECH_LEVEL value=1
  D ... GameState.DebugPrintPower() -     Player EntityID=15 PlayerID=13 GameAccountId=[hi=0 lo=0]
  D ... GameState.DebugPrintPower() -         tag=BACON_DUMMY_PLAYER value=1
  D ... GameState.DebugPrintPower() - FULL_ENTITY - Creating ID=33 CardID=TB_BaconShop_HERO_PH
  D ... GameState.DebugPrintPower() -     TAG_CHANGE Entity=13 tag=BACON_COMBAT_DAMAGE_CAP value=15
  D ... GameState.DebugPrintGame() - BuildNumber=139963
  D ... GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS
  D ... GameState.DebugPrintGame() - FormatType=FT_WILD
  D ... GameState.DebugPrintGame() - PlayerID=5, PlayerName=<BattleTag#1234>
  D ... GameState.DebugPrintGame() - PlayerID=13, PlayerName=The Innkeeper
  D ... GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STEP value=BEGIN_MULLIGAN
  D ... GameState.DebugPrintEntityChoices() - id=1 Player=<BattleTag#1234> TaskList=6 ChoiceType=MULLIGAN CountMin=1 CountMax=1
  ```
  — [hsreplay-test-data 139963_battlegrounds_perfect_game.power.log](https://github.com/HearthSim/hsreplay-test-data/blob/master/hslog-tests/139963_battlegrounds_perfect_game.power.log)
- **GameState vs PowerTaskList in HDT** (v1.60.7-era fork):
  - The Power watcher keeps lines starting with `PowerTaskList.DebugPrintPower`, `GameState.`, `PowerProcessor.EndCurrentTaskList` or `ChoiceCardMgr.`. It also keeps any line containing `Begin Spectating`, `Start Spectator` or `End Spectator`.
  - `GameState.` lines go to `OnPowerGamestateLogLine`.
  - `PowerProcessor.EndCurrentTaskList` is handled separately.
  - The rest feed `OnPowerLogLine` and the main `PowerHandler`.
  - A `RewoundEntityCreationFilter` decides which lines are kept in the game's stored PowerLog.

  — [HDT fork, LogWatcherManager.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/LogWatcherManager.cs)
- **HDT in 2016 (historical).** HDT's Power reader then filtered only `PowerTaskList.DebugPrintPower` lines, plus the spectator markers, and had a separate `GameStatePowerLogReaderInfo` for `GameState.` lines. — [2016 HDT fork, HsLogReaderConstants.cs](https://github.com/ko-vasilev/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/HsLogReaderConstants.cs)
- **Firestone's parser.** Firestone parses Power.log through an Overwolf plugin named `overwolf-replay-converter`, which emits `onGameEvent` callbacks. Zero-to-Heroes also publishes `hs-game-converter-csharp-port`, described as a "Power.log parser in C#". It contains a `HearthstoneReplays.Events.Parsers` namespace with one parser class per game event. — [Firestone game-events-plugin.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/game-state/src/lib/logs/game-events-plugin.service.ts); [hs-game-converter-csharp-port](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port)
- **Tag and enum tables.** python-hearthstone's `enums.py` has the up-to-date GameTag, GameType, BnetGameType, Zone, Step and Race enums, with about 3,000 lines in Dec 2026. This is the table needed to map `tag=NAME` strings and numeric tag IDs. HearthDb is the .NET equivalent; it was last pushed 2026-12-10. — [python-hearthstone enums.py](https://github.com/HearthSim/python-hearthstone/blob/HEAD/hearthstone/enums.py); [HearthSim org repos](https://github.com/HearthSim)

### Inferences
- **Two copies of every action.** `GameState.*` lines are printed when the client receives network packets. `PowerTaskList.*` lines are printed when the client processes or animates the same task list, so the same changes appear twice.
  - A tracker should treat one stream as authoritative. HDT historically used PowerTaskList, and also uses GameState for things like choices and early info.
  - Otherwise it must deduplicate.
  - Firestone's converter comments mention "postponing" some GameState lines so they line up with combat events, which confirms that the two streams' timing matters.
- **Recommended build path.** Write a line tokenizer (regexes like hslog's) and a packet tree with BLOCK nesting. Then apply the packets to a `Dictionary<int, Entity{CardId, Dictionary<GameTag,int>}>`. Resolve player-name references to entity IDs through the `DebugPrintGame` `PlayerID=..., PlayerName=...` lines and the `PLAYER_ID` tag. Map string tag names to enums with HearthDb or python-hearthstone, and keep unknown tags as raw ints or strings so new patches don't break parsing.

### Gaps
- I couldn't read HDT's current `PowerHandler` or `GameEventHandler` because the official source is gone, and I didn't fetch those files from the fork. Exact HDT BG-specific handler logic isn't documented here.
- I found no public spec of the timing difference between GameState and PowerTaskList, only code-level evidence.

## Q3: Battlegrounds information visible in Power.log (tags, entities, mode detection)

### Takeaway
Nearly all in-game BG state is in Power.log as entity tags:
- tavern tier: `PLAYER_TECH_LEVEL`, which real logs change on the hero entity, not the Player entity (see `docs/power-log.md`)
- leaderboard place: `PLAYER_LEADERBOARD_PLACE` on hero entities
- next opponent: `NEXT_OPPONENT_PLAYER_ID`
- triples: `PLAYER_TRIPLES`
- golden: `PREMIUM`
- hero offers: `BACON_HERO_CAN_BE_DRAFTED`
- hero health, damage and armor
- shop minions, owned by Bob's dummy player (`BACON_DUMMY_PLAYER`)
- combat boards: the minions in PLAY for both sides during the combat phase
- duos, anomaly, trinket, quest and buddy tags

Mode detection: `GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS`, or `GT_BATTLEGROUNDS_DUO`, among others. Opponent names, ratings and the lobby's available tribes are what Firestone and HDT read from memory instead.

### Cited Findings
- **GameType values.**

  | GameType | Value | BnetGameType | Value |
  |---|---|---|---|
  | `GT_BATTLEGROUNDS` | 23 | `BGT_BATTLEGROUNDS` | 50 |
  | `GT_BATTLEGROUNDS_FRIENDLY` | 24 | `BGT_BATTLEGROUNDS_FRIENDLY` | 51 |
  | `GT_BATTLEGROUNDS_AI_VS_AI` | 35 | `BGT_BATTLEGROUNDS_AI_VS_AI` | 70 |
  | `GT_BATTLEGROUNDS_PLAYER_VS_AI` | 36 | `BGT_BATTLEGROUNDS_PLAYER_VS_AI` | 62 |
  | `GT_BATTLEGROUNDS_DUO` | 37 | `BGT_BATTLEGROUNDS_DUO` | 65 |
  | `GT_BATTLEGROUNDS_DUO_VS_AI` | 38 | `BGT_BATTLEGROUNDS_DUO_VS_AI` | 66 |
  | `GT_BATTLEGROUNDS_DUO_FRIENDLY` | 39 | `BGT_BATTLEGROUNDS_DUO_FRIENDLY` | 67 |
  | `GT_BATTLEGROUNDS_DUO_AI_VS_AI` | 40 | `BGT_BATTLEGROUNDS_DUO_AI_VS_AI` | 71 |
  | `GT_BATTLEGROUNDS_DUO_1_PLAYER_VS_AI` | 41 | `BGT_BATTLEGROUNDS_DUO_1_PLAYER_VS_AI` | 72 |

  There is also `BGT_HEARTHSTONE_DUOS_RANDOMS = 14` (enum context not verified). — [python-hearthstone enums.py](https://github.com/HearthSim/python-hearthstone/blob/HEAD/hearthstone/enums.py)
- **Mode lines in the log.** The mode appears as `GameState.DebugPrintGame() - GameType=GT_BATTLEGROUNDS`, together with `BuildNumber=`, `FormatType=` and `PlayerID=N, PlayerName=...` lines. Bob appears as `PlayerName=The Innkeeper`. — [hsreplay-test-data BG log](https://github.com/HearthSim/hsreplay-test-data/blob/master/hslog-tests/139963_battlegrounds_perfect_game.power.log)
- **Entities at game creation.**
  - The real player's Player entity carries `HERO_ENTITY`, `NEXT_OPPONENT_PLAYER_ID`, `PLAYER_TECH_LEVEL=1` and `BACON_NUMBER_HERO_REFRESH_AVAILABLE`.
  - Bob's Player entity has `GameAccountId=[hi=0 lo=0]` and `BACON_DUMMY_PLAYER=1`.
  - Other players' heroes start as placeholder cards `TB_BaconShop_HERO_PH`.
  - The Kel'Thuzad "ghost" is `TB_BaconShop_HERO_KelThuzad` with `BACON_IS_KEL_THUZAD=1`.
  - Bob's portrait skin is `TB_BaconShopBob_SKIN_A` with `BACON_BOB_SKIN=1` and `BACON_SKIN_PARENT_ID`.
  - Helper entities include `TB_BaconShop_8P_PlayerE` and `TB_BaconShop_3ofKindChecke`.
  - At start the game entity gets `BACON_COMBAT_DAMAGE_CAP` (value 15 in the sample).

  — [hsreplay-test-data BG log](https://github.com/HearthSim/hsreplay-test-data/blob/master/hslog-tests/139963_battlegrounds_perfect_game.power.log)
- **Hero selection.** When `STEP=BEGIN_MULLIGAN` starts, the offered heroes are created as `FULL_ENTITY - Creating ID=.. CardID=TB_BaconShop_HERO_xx`. Skins look like `TB_BaconShop_HERO_49_SKIN_A` with `BACON_SKIN=1` and `BACON_SKIN_PARENT_ID`. Each offer has `BACON_HERO_CAN_BE_DRAFTED=1` and a `BACON_COMPANION_ID`, which is the buddy dbfId. A `DebugPrintEntityChoices` line with `ChoiceType=MULLIGAN CountMin=1 CountMax=1` is the pick. Heroes revealed later carry `PLAYER_LEADERBOARD_PLACE` and hero powers (`TB_BaconShop_HP_xxx`). — [hsreplay-test-data BG log](https://github.com/HearthSim/hsreplay-test-data/blob/master/hslog-tests/139963_battlegrounds_perfect_game.power.log)
- **Key BG GameTag IDs,** from python-hearthstone enums.py:

  | Area | Tags (ID) |
  |---|---|
  | Generic tags reused in BG | `PREMIUM`=12 (golden), `STEP`=19, `TURN`=20, `HERO_ENTITY`=27, `PLAYER_ID`=30, `DAMAGE`=44, `HEALTH`=45, `ZONE`=49, `CONTROLLER`=50, `LINKED_ENTITY`=262, `ZONE_POSITION`=263, `ARMOR`=292, `BOARD_VISUAL_STATE`=1347 |
  | Players, tier, triples | `BACON_DUMMY_PLAYER`=1349, `NEXT_OPPONENT_PLAYER_ID`=1360, `PLAYER_LEADERBOARD_PLACE`=1373, `PLAYER_TECH_LEVEL`=1377, `TECH_LEVEL`=1440 (minion tier), `PLAYER_TRIPLES`=1447, `IS_BACON_POOL_MINION`=1456, `BACON_TRIPLE_CANDIDATE`=1460, `BACON_TRIPLED_BASE_MINION_ID`=1471, `BACON_HERO_CAN_BE_DRAFTED`=1491, `BACON_MAX_PLAYER_TECH_LEVEL`=1494 |
  | Combat | `BACON_ODD_PLAYER_OUT`=1415, `BACON_WON_LAST_COMBAT`=1422, `BACON_IS_KEL_THUZAD`=1423, `BACON_IN_COMBAT_PHASE`=1522, `BACON_DIED_LAST_COMBAT`=2483, `BACON_COMBAT_DAMAGE_CAP`=2089, `BACON_COMBAT_DAMAGE_CAP_ENABLED`=3403, `BACON_CURRENT_COMBAT_PLAYER_ID`=2989, `BACON_CHOSEN_BOARD_SKIN_ID`=2264 |
  | Minion subsets (card-level) | `BACON_SUBSET_*` (e.g. `_DRAGON`=1591, `_MURLOC`=1592, `_DEMON`=1593, `_BEAST`=1594, `_MECH`=1595, `_PIRATE`=1596, `_ELEMENTALS`=1688, `_QUILLBOAR`=1845, `_NAGA`=2272, `_UNDEAD`=2347, `_ALL`=3436, `_ABERRATION`=4757) |
  | Buddies | `BACON_COMPANION_ID`=2130, `BACON_BUDDY`=2154, `BACON_PLAYER_NUM_HERO_BUDDIES_GAINED`=2346, `BACON_HERO_BUDDY_PROGRESS`=2364, `BACON_BUDDY_ENABLED`=2518 |
  | Quests and rewards | `BACON_QUESTS_ACTIVE`=2468, `BACON_QUEST_COMPLETED`=2633, `BACON_HERO_QUEST_REWARD_DATABASE_ID`=2713, `BACON_HERO_HEROPOWER_QUEST_REWARD_DATABASE_ID`=2714, `BACON_IS_BOB_QUEST`=2732 |
  | Anomalies | `BACON_GLOBAL_ANOMALY_DBID`=2897, `BACON_ANOMALY_ALL_HEROES_ARE_THIS_DBID`=3208 |
  | Duos | `BACON_DUO_TEAMMATE_PLAYER_ID`=2939, `BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT`=2975, `BACON_DUO_TEAM_ID`=3095, `BACON_DUO_PASSABLE`=3178, `IS_BACON_DUOS_EXCLUSIVE`=3166, `DUOS_QUEUED_NOT_ON_TEAM`=3478 |
  | Trinkets | `BACON_TRINKET`=3407, `BACON_IS_POTENTIAL_TRINKET`=3705, `BACON_TRINKETS_ACTIVE`=3740, `BACON_FIRST_TRINKET_DATABASE_ID`=3741, `BACON_SECOND_TRINKET_DATABASE_ID`=3742, `BACON_HEROPOWER_TRINKET_DATABASE_ID`=3743 |
  | Hero rerolls (2025-era) | `BACON_NUM_FREE_REROLLS_USED`=3904, `BACON_NUM_PAID_REROLLS_USED`=3905, `BACON_MULLIGAN_HERO_REROLL_ACTIVE`=3914 |
  | Combat-speed tags | `BG_COMBAT_SPEED_*` (3909–3913) |
  | Timewarped / alt tavern (late-2025/2026 mechanics) | `BACON_TIMEWARPED`=4503, `BACON_ALT_TAVERN_SYSTEM_ACTIVE`=4519, `BACON_TURNS_UNTIL_ALT_TAVERN`=4529, `BACON_FREE_REFRESH_COUNT`=4536, `BACON_TOTAL_TIMEWARPS_FOR_GAME`=4637 |
  | Gold | `BACON_PLAYER_EXTRA_GOLD_NEXT_TURN`=4286 |
  | Dark Gifts / Old Gods | `BACON_DARK_GIFTS_ACTIVE`=4845, `BACON_OLD_GOD`=4744, `BACON_GLOBAL_OLD_GOD_DBID`=4902 |
  | Card types | `BATTLEGROUND_HERO_BUDDY`=24, `BATTLEGROUND_QUEST_REWARD`=40, `BATTLEGROUND_ANOMALY`=43, `BATTLEGROUND_TRINKET`=44 |

  — [python-hearthstone enums.py](https://github.com/HearthSim/python-hearthstone/blob/HEAD/hearthstone/enums.py)
- **Firestone's BG event set.** Firestone's C# converter has one parser per BG event, which is a good checklist of what can be derived from Power.log alone. Parser names (`Battlegrounds…Parser`):
  - Hero phase: HeroSelection, HeroSelected, HeroReroll
  - Players and leaderboard: NextOpponnent, OpponentRevealed, PlayerTechLevelUpdated, PlayerLeaderboardPlaceUpdated, TriplesCountUpdated, HeroKilled
  - Shop actions: MinionsBought, MinionsSold, Reroll, Freeze, ExtraGoldNextTurn
  - Combat: PlayerBoard, ActivePlayerBoard, DuoTeammatePlayerBoard, BattleStarting, BattleOver, AfterPlayerBoardsRevealed, StartOfBattleLegacySnapshot
  - Buddies, quests and rewards: BuddyGained, QuestRevealed, QuestCompleted, QuestRewardEquipped, QuestRewardDestroyed, RewardGained
  - Trinkets: TrinketSelection, TrinketSelected
  - Newer mechanics: TavernPrizes, TimewarpedTavernActive

  It also has a `BgsUtils` class and a `SpectatorHandler`. — [hs-game-converter-csharp-port](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port)
- **How Firestone captures the opponent board at combat.**
  - **Trigger:** a `TagChange` of `GameTag.BG_BATTLE_STARTING`. Commented-out code shows earlier attempts using `BACON_CHOSEN_BOARD_SKIN_ID` or `BOARD_VISUAL_STATE == 1`.
  - **Finding the opponent:** it locates the opponent hero (CARDTYPE=HERO, ZONE=PLAY, matched by `PLAYER_ID`), skipping Kel'Thuzad/ghost and the bartender. As a fallback it resolves the hero through the active player's `NEXT_OPPONENT_PLAYER_ID`.
  - **Board:** the side's ZONE=PLAY minions ordered by `ZONE_POSITION`. For the opponent it also requires `NUM_TURNS_IN_PLAY <= 1`.
  - **Secrets:** ZONE=SECRET entities, excluding `BACON_IS_BOB_QUEST`, `QUEST` and `SIDE_QUEST`.
  - **Output:** a "player board" event for the combat simulator.

  — [Firestone BattlegroundsPlayerBoardParser.cs](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port/blob/HEAD/HearthstoneReplays/Events/Parsers/BattlegroundsPlayerBoardParser.cs)
- **Firestone reads some things from memory even in BG.** Its in-game BG memory model (`MemoryBgGame`) has `Players[]` and `AvailableRaces[]`. Each `MemoryBgPlayer` has `Id`, `EntityId`, `CardId`, `Name`, `MaxHealth`, `Armor`, `Damage`, `LeaderboardPosition`, `TriplesCount`, `TechLevel`, `WinStreak`, `BoardCompositionRace/Count`, `Battles[]` and `Mmr`. A polling service (`BgsMatchMemoryInfoService`, using `getBattlegroundsMatchWithPlayers`) refreshes it on an interval. — [Firestone memory battlegrounds-info.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/memory/src/lib/models/battlegrounds-info.ts); [bgs-match-memory-info.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/game-state/src/lib/services/battlegrounds/bgs-match-memory-info.service.ts)

### Inferences
These are a BG tracker design based on the tags above, not something verified in any single tracker's code.
- **Mode:** read `GameType=` from `DebugPrintGame`. Treat GT 23/24/35/36 as solo BG and 37–41 as Duos.
- **Hero pick:** collect `FULL_ENTITY` heroes with `BACON_HERO_CAN_BE_DRAFTED=1` after `STEP=BEGIN_MULLIGAN`. The chosen one becomes the hero referenced by your Player entity's `HERO_ENTITY`.
- **Tier and triples:** `TAG_CHANGE Entity=<you> tag=PLAYER_TECH_LEVEL` gives the tier; `PLAYER_TRIPLES` gives triples.
- **Golden:** a minion with `PREMIUM=1`. Triple bookkeeping uses `BACON_TRIPLED_BASE_MINION_ID` and `BACON_TRIPLE_CANDIDATE`.
- **Shop:** minions in ZONE=PLAY controlled by Bob's dummy player (`BACON_DUMMY_PLAYER=1`) during the recruit phase. The tier of each minion is `TECH_LEVEL`.
- **Health:** effective health is `HEALTH - DAMAGE`, plus `ARMOR` shown separately, on each hero entity.
- **Placement:** `PLAYER_LEADERBOARD_PLACE` on the hero entities, both live and at game end.
- **Combat:** `BACON_IN_COMBAT_PHASE`, `BG_BATTLE_STARTING` and `NEXT_OPPONENT_PLAYER_ID` frame each combat. `BACON_WON_LAST_COMBAT` / `BACON_DIED_LAST_COMBAT` and the opponent hero's `DAMAGE` change after combat give the result.
- **Game end:** `TAG_CHANGE ... tag=STATE value=COMPLETE`. HDT also uses this as an entry-point marker (Q5).
- **Anomaly:** the global anomaly is probably `BACON_GLOBAL_ANOMALY_DBID` on the GameEntity. This is a guess from the tag name.
- **Tribes:** the available or banned tribes of the lobby don't seem to have a Power.log tag. Firestone reads `AvailableRaces` from memory. A log-only tracker would have to infer tribes from the `IS_BACON_POOL_MINION` minions it sees, which is incomplete early in the game.
- **Not combat events:** opponent hero damage changes during the recruit phase are mostly not combat. Avoid double counting by only taking combat results from inside the combat-phase window.

### Gaps
- I didn't verify which entity carries `BACON_GLOBAL_ANOMALY_DBID`, the trinket tags or `BACON_QUESTS_ACTIVE`, or exact sample lines for Duos games. HearthSim test data has `battlegrounds_duos*.annotated.xml` and `battlegrounds_quests.hsreplay.xml` files that could confirm this, but I didn't open them.
- The sample log I quoted is from build 139963, an older build. Tag names are stable, but newer builds add many tags (IDs up to about 5078).
- `BG_BATTLE_STARTING` is used by Firestone's C# GameTag enum but didn't appear in my grep of python-hearthstone's BG tags. Its numeric value wasn't confirmed.

## Q4: What is not in the logs and needs process memory (HearthMirror, Firestone mind-vision/UnitySpy, HSTracker), and Mono vs IL2CPP

### Takeaway
Ratings and MMR, the post-game rating change, opponent names and BattleTags shown on the leaderboard, the lobby's available tribes, the selected BG mode in the lobby, the teammate board in Duos, collection, quests and reward track all come from reading the Unity/Mono managed heap of `Hearthstone.exe`.
- **HDT** uses HearthSim's closed-source `HearthMirror.dll`, wrapped by its HearthWatcher polling watchers.
- **Firestone** uses its open-source fork of UnitySpy (`unity-spy-.net4.5` + `UnitySpy.HearthstoneLib`), called through its "mind-vision" layer.

Hearthstone is still a Unity **Mono** build. The Mono-structure readers needed offset updates when Hearthstone went 64-bit (Unity 2022.3.62 x64, June 2026) and when it moved to Unity 6000.3 (August 2026).

### Cited Findings
- **HDT's memory reader is a binary.** HDT references a prebuilt `HearthMirror.dll` (`<HintPath>..\lib\HearthMirror.dll</HintPath>`) rather than source. Its `HearthWatcher` project has polling watchers, including `BaconWatcher`, `BattlegroundsLeaderboardWatcher`, `BattlegroundsLobbyInfoWatcher` (a `PollingWatcher` with a default 200 ms delay over an `IBattlegroundsLobbyInfoProvider`), `BattlegroundsTeammateBoardStateWatcher`, `ArenaWatcher`, `ChoicesWatcher` and `DiscoverStateWatcher`. — [HDT fork, Hearthstone Deck Tracker.csproj](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Hearthstone%20Deck%20Tracker.csproj); [HearthWatcher/BattlegroundsLobbyInfoWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/BattlegroundsLobbyInfoWatcher.cs)
- **Firestone's memory library.** `Zero-to-Heroes/unity-spy-.net4.5` describes itself as "a port of UnitySpy to the .NET 4.5 framework version" with "a Hearthstone-specific layer". Per its README:
  - It parses the **Mono** structures from `root_domain` using `MonoLibraryOffsets`.
  - It supports Unity "2022.3.62 x86/x64, 6000.3 x64".
  - New Unity versions usually need only the offsets updated, worked out with the Mono source and a hex editor.

  — [unity-spy-.net4.5 README](https://github.com/Zero-to-Heroes/unity-spy-.net4.5)
- **Readers in `UnitySpy.HearthstoneLib/Detail/`:** AccountInfo, Achievement, ArenaInfo, Battlegrounds (`BattlegroundsInfoReader`, `BattlegroundsDuoInfoReader`, `BattlegroundsPlayerInfoReader`), BlackMarket, CardChoice, Collection (cards, coins, card backs, BG hero skins), Deck/ActiveDeck, Friends, GameDbf, GameMenu, GameState, HistoryInspect, InputManager, Match (`MatchReader`, `BattleTag`, `Rank`), Mercenaries, OpenPacks, PlayerRecords, Quests, RewardTrack, SceneMode and TurnTimer. It also has notifiers `BattlegroundsNewRatingNotifier` and `BattlegroundsSelectedGameModeNotifier`. — [unity-spy-.net4.5 repo](https://github.com/Zero-to-Heroes/unity-spy-.net4.5)
- **Exact managed objects and fields read for BG,** from `BattlegroundsInfoReader.cs`. These are fields in the game's own (obfuscated-free) C# assembly:

  | Data | Path |
  |---|---|
  | Selected BG mode | `BaconLobbyMgr` service → `m_selectedBattlegroundsGameMode` |
  | Leaderboard | `PlayerLeaderboardManager.s_instance`. Each tile's `m_entity`: `m_tags.m_values`, `m_cardIdInternal`, `m_realTimeHealth`, `m_realTimeDamage`, `m_realTimeArmor`, `m_realTimePlayerLeaderboardPlace`, `m_realTimeLinkedEntityId`, `m_realTimePlayerTechLevel`. Plus `m_recentCombatsPanel.m_triplesCount` and per-tile race counts |
  | Combat history | `m_combatHistory` dict of lists with `ownerId`, `opponentId`, `damage`, `isDefeated`, `winStreak` |
  | Player names | `GameMgr.m_lastDisplayedPlayerNames`, plus player-info names. A comment says this is the "same source TB_BaconShop.GetBestNameForPlayer uses" |
  | Rating | `NetCache` service → `m_netCache` entry of type `NetCacheBaconRatingInfo` → `<Rating>k__BackingField` and `<DuosRating>k__BackingField` |
  | Post-game rating | `RatingChangeData._NewRating` |

  — [BattlegroundsInfoReader.cs](https://github.com/Zero-to-Heroes/unity-spy-.net4.5/blob/HEAD/UnitySpy.HearthstoneLib/Detail/Battlegrounds/BattlegroundsInfoReader.cs)
- **Firestone's memory operations.** Firestone's `libs/memory` wraps these as mind-vision operations, for example `get-battlegrounds-info`, `get-battlegrounds-match`, `get-battlegrounds-end-game`, `get-battlegrounds-selected-mode`, `get-bgs-player-board`, `get-bgs-player-teammate-board`, `get-bgs-hero-skin-dbf-ids`, `get-account-info`, `get-active-deck` and `get-arena-info`. They are driven by a `mind-vision-state-machine.service`. There is also an Electron path (`apps/electron-app/.../mind-vision-electron.service.ts`, `libs/electron-edge-libs/mind-vision-edge.js`) alongside Overwolf. — [Firestone repo tree](https://github.com/Zero-to-Heroes/firestone/tree/HEAD/libs/memory/src/lib/services/mind-vision/operations)
- **Firestone's BG memory model.** It exposes `Rating`, `DuosRating`, `NewRating`, and `Game.Players[]` with per-player `Name`, `Mmr` and so on, plus `Game.AvailableRaces[]`. — [Firestone battlegrounds-info.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/memory/src/lib/models/battlegrounds-info.ts)
- **Mono runtime confirmed.** Zero-to-Heroes also maintains BepInEx mods (`firestone-bepinex-card-renderer`, `firestone-bepinex-deck-auto-complete`, `firestone-bepinex-mods-manager`). — [Zero-to-Heroes repos](https://github.com/Zero-to-Heroes)

### Inferences
- **Mono, not IL2CPP.** As of Dec 2026 the client is still Mono. UnitySpy's whole approach (walk `mono_get_root_domain` → assemblies → classes → static fields) works only on Mono builds. It needed only offset updates for the 64-bit and Unity 6.3 clients, not a rewrite for IL2CPP.
- **What Mono means for a home-made tracker.** Managed class and field names like `PlayerLeaderboardManager`, `NetCache` and `BaconLobbyMgr` are readable by reflection-like traversal from outside the process. Two caveats:
  - Every Unity or Mono upgrade or architecture change, as in 2026, breaks offsets.
  - Every Hearthstone patch can rename fields.

  A switch to IL2CPP would need a completely different approach: `global-metadata.dat` plus native struct offsets, as in tools like Il2CppDumper.
- **Minimum memory reading for BG.** If you want rating and MMR, opponent BattleTags, available tribes and the Duos teammate board, the cheapest legal-risk-aware path is to reuse Firestone's open-source `UnitySpy.HearthstoneLib` (check its LICENSE) rather than HearthMirror, which has no public source. Read-only `ReadProcessMemory` matches what both trackers do. The task constraints forbid running it here, so this wasn't tested.
- **Recommended split:** Power.log for everything in-game (state machine), plus a low-frequency memory poll (Firestone polls with an `interval`, HDT's watchers default to 200 ms) for the leaderboard names, rating, tribes and end-of-game rating delta.

### Gaps
- **Undocumented by Blizzard:** I found nothing on whether reading process memory is officially allowed. Trackers like HDT and Firestone have operated for years, but I found no primary policy statement.
- **HSTracker on macOS:** I couldn't find how it reads memory today, because its source repo was emptied in Oct 2026 (Q6). Historically it used a macOS build of HearthMirror, from my background knowledge, not verified here.
- **HearthMirror internals:** its API and whether it is Mono-based aren't publicly documented. Only the DLL reference is visible.
- **Tribes:** I didn't verify the exact memory path for `AvailableRaces` in UnitySpy, only that Firestone's model exposes it.

## Q5: Log rotation and tailing pitfalls (truncation, per-session folders, reconnects, spectator, Duos)

### Takeaway
Since per-session log folders were introduced, a tracker must:
- poll `<install>\Logs\` for the newest subfolder and switch to it when the client restarts
- open files with `FileShare.ReadWrite` and tail by byte offset
- handle the file being moved or recreated, which Firestone treats as "truncated"
- on attach mid-game, seek back to the last game boundary (`tag=STATE value=COMPLETE`, `End Spectator`, `Gameplay.Start`) instead of replaying the whole file
- handle spectator markers, reconnects (`RESET_GAME`, re-sent `FULL_ENTITY` updates) and double-spectate

### Cited Findings
- **HDT's folder switching** (`LogFileWatcher.GetActualLogDir`):
  - Every 5 s it lists subdirectories of the Logs dir and picks the newest by `CreationTime`.
  - It skips a dir it has already marked inactive.
  - It calls `file.MoveTo(file.FullName)` on a file in it, a self-move used as a lock probe.

  — [HDT fork, HearthWatcher/LogReader/LogFileWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- **HDT's tailing loop:**
  - It opens files with `FileMode.Open, FileAccess.Read, FileShare.ReadWrite` and seeks to a stored `_offset`.
  - It sleeps `UpdateDelay` (100 ms) when nothing is new.
  - It advances `_offset` by `Encoding.UTF8.GetByteCount(line + NewLine)`.
  - A source comment says Hearthstone "will only ever append to the log file" and that on restart "it moves the file and creates a new, empty one", so offset > length is not a concern.
  - On start HDT renames an existing log to `*_old.log` (`MoveOrDeleteLogFile`).

  — [HDT fork, LogFileWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs); [HearthWatcher/LogWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogWatcher.cs)
- **HDT's starting point.** HDT computes it with `FindEntryPoint`: for Power.log it searches backwards in 4 KB chunks for `"tag=STATE value=COMPLETE"` or `"End Spectator"`; for LoadingScreen.log, for `"Gameplay.Start"`. Reading then starts after the last finished game. — [HDT fork, HearthWatcher/LogWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogWatcher.cs); [LogFileWatcher.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- **Firestone's listener** (`LogListenerService`):
  - It re-resolves the logs dir whenever `logsDirRoot$$` changes, and emits `'truncated'` to consumers when that happens.
  - If the file doesn't exist yet, it creates it empty.
  - It tails through the Overwolf file listener.
  - On `lineInfo.state === 'truncated'` (comment: "HS probably just overwrote the file") or an error, it restarts listening.
  - It can "catch up" existing content by reading the whole file on attach.

  — [Firestone log-listener.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/shared/common/service/src/lib/services/logs/log-listener.service.ts)
- **Spectator markers** in Power.log: `==================`, `Start Spectator Game`, `Begin Spectating 1st player`, `Begin Spectating 2nd player`, `End Spectator Mode`, `End Spectator Game`. HDT's Power filter explicitly keeps lines containing `Begin Spectating`, `Start Spectator` or `End Spectator`. — [python-hslog tokens.py](https://github.com/HearthSim/python-hslog/blob/HEAD/hslog/tokens.py); [HDT fork, LogWatcherManager.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/LogWatcherManager.cs)
- **Double-spectate.** python-hslog's friendly-player detection is "undefined" for a "double-spectate" log. — [python-hslog README](https://github.com/HearthSim/python-hslog)
- **Reconnect-related code:** `RESET_GAME` is a packet type in hslog. Firestone has a dedicated BG reconnect component (`bgs-reconnector-plugin.service.ts`). HDT has a `RewoundEntityCreationFilter`, with unit tests `RewoundEntityCreationFilterTests.cs`. — [python-hslog tokens.py](https://github.com/HearthSim/python-hslog/blob/HEAD/hslog/tokens.py); [Firestone repo](https://github.com/Zero-to-Heroes/firestone/tree/HEAD/libs/battlegrounds/services/src/lib/services); [HDT fork tree](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/tree/master/Hearthstone%20Deck%20Tracker/LogReader)
- **Duos.** In Duos Firestone has a separate `BattlegroundsDuoTeammatePlayerBoardParser`. The teammate's board also has memory readers: `get-bgs-player-teammate-board-operation` and `BattlegroundsDuoInfoReader`, and HDT has `BattlegroundsTeammateBoardStateWatcher`. — [hs-game-converter-csharp-port](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port); [unity-spy-.net4.5](https://github.com/Zero-to-Heroes/unity-spy-.net4.5); [HDT fork HearthWatcher](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/tree/master/HearthWatcher)

### Inferences
- **Folder switching.** Watch `<install>\Logs\` with polling (every few seconds), not only `FileSystemWatcher`. When a newer session folder appears, reset the entity model, because a new client process means a new game state. The lock-probe trick (try to move or open a file exclusively) tells the live session folder apart from leftovers of crashed sessions.
- **Mid-game attach.** On attach, find the last `CREATE_GAME` after the last `STATE value=COMPLETE` and replay from there. BG games are long, often 20–40 MB of verbose Power.log, so read backwards in chunks as HDT does.
- **Reconnects.** After a disconnect, the server re-sends full state as a new `CREATE_GAME`, or `FULL_ENTITY - Updating ...` for existing IDs. Treat entity creation as an upsert, not an insert, and keep game-level stats such as combat history outside the entity model so they survive a rebuild. HDT's "RewoundEntityCreationFilter" suggests entity re-creation after a rewind or reconnect is a known source of duplicate entities. I didn't read its exact logic.
- **Duos.** Your own Power.log only shows what your client is told about your teammate's board, which seems to be why both trackers also read the teammate board from memory. Expect the duos teammate data in the log to be partial.
- **Encoding.** HDT counts offsets with `Encoding.UTF8`. Player names with non-ASCII characters make character-based offsets wrong, so track byte offsets.

### Gaps
- I didn't confirm exactly when Hearthstone switched to per-session log subfolders, though it predates Dec 2026 since both trackers handle it.
- I didn't read the exact behaviour of `RewoundEntityCreationFilter` or Firestone's `bgs-reconnector-plugin`. The latter may be a feature that triggers a game reconnect to skip combat animations, not a log-handling routine; it wasn't verified.
- I found no source quantifying the default log file size limit that `FileSizeLimit.Int=-1` removes.

## Q6: Significant 2024–2026 changes that affected trackers

### Takeaway
The big 2026 events for tracker builders:
1. **64-bit only.** Hearthstone dropped 32-bit support on 30 June 2026, and Firestone's memory reader added Unity 2022.3.62 **64-bit** support (24 Jun 2026).
2. **Unity 6.3.** The client moved to Unity **6000.3** (Firestone reader update on 4 Aug 2026). Both changes break memory-reader offsets, not log parsing.
3. **HDT and HSTracker are closed source.** HearthSim emptied the public repos: HSTracker on 27 Oct 2026, HDT on 1 Dec 2026, which now has a README with "All Rights Reserved".

Firestone, its C# Power.log converter, its UnitySpy fork, python-hslog and python-hearthstone remain public and actively updated.

### Cited Findings
- **32-bit end date.** HearthSim says: "On June 30th 2026, Hearthstone is ending support for 32-bit devices." HDT also stops working on 32-bit devices from that day. The article is dated Aug 3, 2026. — [HearthSim Help Center](https://help.hearthsim.net/en/articles/15648097-what-does-hearthstone-ending-support-for-32-bit-devices-mean-for-hearthstone-deck-tracker)
- **Related Blizzard announcement.** A Blizzard forum thread is titled "Support Ending for Hearthstone on 32-Bit OS This Summer". A search snippet tied it to patch 36.0; I didn't open the thread, so the patch number is unverified. — [Blizzard forums (US)](https://us.forums.blizzard.com/en/hearthstone/t/161526/1)
- **Firestone memory-reader commit history:**

  | Date | Commit |
  |---|---|
  | 2026-06-24 | "add support for 2022.3.62 64-bits" |
  | 2026-06-25 | "fix 64-bit reads of generic value-type fields" |
  | 2026-06-30 | "fix 64-bit Dictionary<int,int> value reads (BG leaderboard player id)" |
  | 2026-07-24 | "prep for Unity 6.3" |
  | 2026-08-04 | "update for Unity 6000.3" |
  | 2026-08-22 | "have player names populated without mouseover" |
  | 2026-10-01 | "fix local battle tag read returning only #" |
  | 2026-12-02 | "fix m_count changing type" |

  — [unity-spy-.net4.5 commits](https://github.com/Zero-to-Heroes/unity-spy-.net4.5/commits)
- **HDT repository changes.**
  - `HearthSim/Hearthstone-Deck-Tracker` now has only a `docs` branch (the default), with one commit "docs: add README.md" dated 2026-12-01.
  - The tree holds only `.github` issue templates, `README.md` and two screenshots.
  - The README ends with "Copyright © HearthSim. All Rights Reserved."
  - The last GitHub release in that repo is v1.55.6 (2026-08-13). Builds are now distributed through `HDT-Releases` and `HDT-dev-builds`, both pushed in Dec 2026.

  — [HDT repo](https://github.com/HearthSim/Hearthstone-Deck-Tracker); [HearthSim org](https://github.com/HearthSim)
- **Last public HDT snapshot.** An unofficial fork still has the HDT source with a latest commit labelled "1.60.7" (2026-11-18). It is the most recent public snapshot of HDT's log-reading code. — [beexped7valorant-cmd/Hearthstone-Deck-Tracker](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker)
- **HSTracker repository changes.** `HearthSim/HSTracker` now contains only `.github` templates and `README.md`, with latest commit "feat: add docs" on 2026-10-27. Releases continue in `HSTracker-Releases`, pushed 2026-12-11. — [HSTracker repo](https://github.com/HearthSim/HSTracker); [HearthSim org](https://github.com/HearthSim)
- **Libraries still maintained.** python-hslog was last pushed 2026-08-15, python-hearthstone 2026-12-07, HearthDb 2026-12-10, and hsreplay-test-data 2026-12-14. — [HearthSim org](https://github.com/HearthSim)
- **FullScreenFX (historical, 2022-era).** HDT notes that FullScreenFX logging stopped being used as of Hearthstone 25.0.0. — [HDT fork, LogConfigConstants.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/LogConfig/LogConfigConstants.cs)
- **2024–2025 BG mechanics in the enums.** Duos, introduced 2024, added `BACON_DUO_*` tags and GameTypes 37–41. Trinkets added `BACON_TRINKET*`. Later mechanics added the hero reroll tags, the timewarped/alt tavern tags and Dark Gifts/Old Gods (`BACON_DARK_GIFTS_ACTIVE`, `BACON_GLOBAL_OLD_GOD_DBID`). Firestone added matching converter parsers: `BattlegroundsTrinketSelectionParser`, `BattlegroundsHeroRerollParser`, `BattlegroundsTimewarpedTavernActiveParser`, `BattlegroundsDuoTeammatePlayerBoardParser`. — [python-hearthstone enums.py](https://github.com/HearthSim/python-hearthstone/blob/HEAD/hearthstone/enums.py); [hs-game-converter-csharp-port](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port)

### Inferences
- **Log parsing has stayed stable;** most breakage comes from memory reading. The Power.log grammar (hslog regexes, including `BLOCK_START ... SubOption=` and `TriggerKeyword=`) has been stable for years. Each BG season mainly adds new tags and card IDs, which a parser tolerates if it keeps unknown tags as raw values. The 2026 platform changes (x64, Unity 6.3) broke memory readers, which needed offset rewrites, not log parsers.
- **Reference implementation for new code.** HDT and HSTracker source is now proprietary, so the best open references are:
  - Firestone's C# converter, UnitySpy fork and TypeScript log services
  - HearthSim's python-hslog and python-hearthstone
  - the last public HDT fork snapshot, for algorithms only

  Check each project's license before reusing code. The fork's provenance and license status after the HearthSim relicensing are unclear.

### Gaps
- I found no official HearthSim announcement explaining why HDT and HSTracker source was removed, or whether the previous license (historically MIT for HDT) still applies to older commits.
- I found no Blizzard statement on the Unity 6 upgrade. The evidence is indirect, from Firestone's reader commits and README.
- I didn't find specific 2024–2025 Power.log format changes, for example new line types, that broke parsers. If any happened, they didn't surface in the sources I read. The hslog `BLOCK_START` variants (`_12051`, `_20457`) show that format changes are historically rare and tied to build numbers.
- I didn't research HDT and Firestone changelogs for 2024–2026 release-note-level details, such as specific patches that broke the BG overlay. The HDT-Releases and Firestone changelogs would be the next sources.
