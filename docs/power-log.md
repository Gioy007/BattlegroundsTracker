# Power.log and memory: verified facts

These are facts the real logs proved, from build 258741, Solo and Duos, 13–28 Dec 2026, mostly where they differ from what research or intuition suggests. The code says what the tracker parses; this file says why. Add to it whenever a real log teaches you something.

## Lines

- State comes from `GameState.DebugPrintPower()` and `GameState.DebugPrintGame()` lines.
- `PowerTaskList` lines repeat them, indented four more spaces, as the client plays them out. What the overlay shows of a Game waits for them, because GameState tells how a Combat ends long before the client does (see Combat and Game).
- `GameState.SendOption()` lines are the user's Actions (see Actions).
- Lines carry only the time of day. The date comes from the launch folder name, `Hearthstone_YYYY_MM_DD_HH_MM_SS`, and the time rolls over at midnight. GameState, SendOption and PowerTaskList times never go backwards within a log.
- `BLOCK_START` and `BLOCK_END` don't balance, so block depth can't be counted.

## Players and heroes

- **Player entities:** there are exactly two, ours and Bob's dummy, which has `BACON_DUMMY_PLAYER=1` and `GameAccountId=[hi=0 lo=0]`. The dummy's name changes from Game to Game, so any bare-name reference other than our BattleTag means the dummy.
- **Tier, triples and Placement** change on the **hero entity**: `PLAYER_TECH_LEVEL`, `PLAYER_TRIPLES` and `PLAYER_LEADERBOARD_PLACE`. The research notes say the Player entity; they are wrong.
- **Hero pick:** the first `HERO_ENTITY` on our Player.
  - Later changes are temporary Combat copies, marked `BACON_COMBAT_PHASE_HERO=1`, including the Duos teammate's hero.
  - When the pick is logged, the other offered heroes are already in GRAVEYARD. During the mulligan they are `CARDTYPE=HERO ZONE=HAND CONTROLLER=<us>`.
- **Other players' heroes:** `CONTROLLER=<dummy PlayerID>`, `ZONE=SETASIDE`, each with its own `PLAYER_ID`. A hero that dies gets a copy with the same `PLAYER_ID` and place, so the leaderboard keeps one hero per player.
- **Opponent:** our Player's `NEXT_OPPONENT_PLAYER_ID` matches that hero's `PLAYER_ID`.
- **Battlegrounds turn:** `(TURN + 1) / 2`.

## Game

- **Mode:** `GameType=GT_BATTLEGROUNDS` or `GT_BATTLEGROUNDS_DUO`, on a DebugPrintGame line.
- **Id:** `GAME_SEED` on GameEntity is unique per Game and is the record's id.
- **End:** `STEP=FINAL_GAMEOVER`, then `STATE=COMPLETE` on GameEntity.
  - GameState logs it as soon as the last Combat is computed: within 0.6 s of its first attack in all four real Solo Games.
  - The client shows that Combat for another 33–81 s. PowerTaskList repeats `STATE=COMPLETE` when it is over, before the client leaves the Game.
  - 3 of 18 Games have no client `COMPLETE`: Hearthstone was closed during the last Combat, and the log stops there. No log shows a player leaving the last Combat for the menus.
- **Launches:** the game makes a launch's folder as it starts, but its Power.log only at its first game. In the menus of a new launch, the newest log is still the one before. So a newer folder is the sign that the client has left the last Game of a log.
- **Reconnects:** none seen yet. Each seed had exactly one `CREATE_GAME`.

## Combat

- **Phase:** `BACON_IN_COMBAT_PHASE` goes to 1, then back to 0, on GameEntity. `BG_BATTLE_STARTING` never appears.
  - GameState mostly sets it back to 0 about a second into the Combat, while the client keeps showing the Combat.
  - PowerTaskList's 0 marks when the shop is back on screen.
- **What gives the result away:** within about 2 s of the Combat's start, GameState also moves `TURN` and the heroes' `PLAYER_LEADERBOARD_PLACE` on. PowerTaskList repeats both when the client has shown the Combat, 8–66 s later in 90 real Combats.
- **Last-seen board:** the opponent's hero and board arrive together in one `TB_BaconShop_8P_PlayerE` TRIGGER block.
  - Start of Combat effects (Upper Hand, Runic Arcanist, Mantid Queen, Lock and Load, quest rewards) follow as their own blocks before the first ATTACK.
  - In Duos the opponents' Reserve board enters with a second `HERO_ENTITY` change on the dummy player, a median 21–26 s and at most 55 s before PowerTaskList repeats it. The overlay waits for the repeat.
  - So the board is taken at the first block after the opponent's hero enters. In the real logs, 26 of 158 boards differed from a snapshot taken at the first ATTACK.
- **Result:** the hero left with minions strikes the other in the Combat's last ATTACK block. The block says `Target=0`; `PROPOSED_DEFENDER` inside it names the hero struck. Without a hero strike the Combat is a tie.
  - The damage also goes to the opponent's own hero, the one on the leaderboard. In all 52 real Solo Combats it agreed with the strike, except against a player already out of the Game.
  - A player already out can still be the opponent: the hero is Kel'Thuzad (`BACON_IS_KEL_THUZAD=1`) with no Health left, and striking it leaves the leaderboard hero as it was.
- **Hidden cards:** GameState logs a whole Combat in about a second, so whatever the Combat reveals is known right after its first attack. In 22 of 52 real Solo Combats it improved the first-attack snapshot, up to four times, though it never changed the odds.
- **Secrets:** an opponent's secret is created with its card ID, then hidden with `HIDE_ENTITY` and moved to `ZONE=SECRET` with `SECRET=1`. It gets a `SHOW_ENTITY` only when it triggers.
  - The real logs up to 22 Dec 2026 hold three, in two Combats of one Duos Game. Each reveal gave the card ID logged at the start.
  - Deities (`BG_OldGod`), quests and some Tavern spells also sit in `ZONE=SECRET`, with `SECRET=0`. They are shown again right after the `HIDE_ENTITY`, so they are never hidden from the tracker. `BACON_EVOLUTION_CARD_ID` tells which Deity it is.
- **Invisible enchantments:** a card can carry an enchantment that cards.json doesn't have, or marks `ENCHANTMENT_INVISIBLE` and gives an internal name such as "Ruthless Pursuer ench". Unless cinder is told that it does nothing in a Combat, the odds of that Combat are unsupported.
  - Players never see it, so the odds name the minion that carries it, or else the card that made it, from its `CREATOR_DBID`.
  - In both real cases it was `BG37_230e`, made by Ruthless Pursuer. It sat on a Tavern spell played in the recruit turn, and left `ZONE=PLAY` only after the Combat's first attack. It only makes the card cost (1).
- **Effects that grow:** the amount to use is in the script tags, with all improvements so far.
  - Colossus (`BG31_HERO_802pt`) deals `TAG_SCRIPT_DATA_NUM_2` damage to each neighbor of its target, and none to the target. The number is already doubled on the Golden one.
  - Carrier (`BG31_HERO_802pt1`) summons an Interceptor (`…pt1t`, base 5/5) as big as its `TAG_SCRIPT_DATA_NUM_2`: 7 at first, and 7 more after each one. In the one summon logged, a 21/21, it entered just left of the Carrier.
  - Fire-forged Evoker (`BG32_822`) gives Attack `TAG_SCRIPT_DATA_NUM_1` and Health `_2` to every Dragon, itself included.
  - A Battlecruiser's upgrades are enchantments on it, with the amount in `TAG_SCRIPT_DATA_NUM_1`: Yamato Cannon `BG31_HERO_801ptce`, Advanced Ballistics `…ptde`, and Caduceus Reactor `…ptee`, whose Deathrattle goes to the leftmost minion.
  - Tentacular (`BG23_HERO_201p`) has the size of its Tentacle in `TAG_SCRIPT_DATA_NUM_1`, and no `_2`. The Tentacle's `CREATOR` is the hero power.
- **Diremuck Forager** (`BG27_556`): on a full board it waits for space, with `TAG_SCRIPT_DATA_NUM_1=1` until it triggers. It triggered while alive in 7 of 8 logged Combats; in the other it died first, and nothing was summoned when space opened again.
- **Void Ray** (`BG31_HERO_802pt5`): its +5 Attack, for the attacker and for itself, comes before the attacker's Rally. When it attacks it gets both, so +10.
- **Tags left by a magnetized minion:** Transport Reactor (enchantments `BGDUO31_211e` and `BGDUO31_211_Ge`) leaves `AURA=1` on its host, though it gives only stats.
- **Lock and Load** (`BG22_HERO_000p_Alt`): the minion it took is the entity in `TAG_SCRIPT_DATA_ENT_1`, and `TAG_SCRIPT_DATA_NUM_1=1` until it fires. In Duos the log doesn't show a teammate's or an opponent's until it fires, as an entity with the power as its `CREATOR` and `COPIED_FROM_ENTITY_ID` that entity.

## Duos Combat

Measured on the 139 Combats of three logs, 19–22 Dec 2026. The numbers behind each fact are in `research_notes/Combat odds engine/duos_combat_odds.md`.

- **Who fights first:** `BACON_DUO_PLAYER_FIGHTS_FIRST_NEXT_COMBAT=1` on the hero of one teammate in every team. The client puts that portrait on top of the other on the leaderboard, and moves it when PowerTaskList changes the tag.
- **Teams:** the two heroes of a team have the same `PLAYER_LEADERBOARD_PLACE`, and no one else has it, at the start of all 195 Duos Combats logged up to 29 Dec 2026. Their `PLAYER_ID`s aren't always next to each other.
- **Whose board:** there are still only two Player entities. The `PLAYER_ID` of the hero in play tells whose board is on the field, and `BACON_DUO_TEAMMATE_PLAYER_ID` on our Player tells who our teammate is.
- **Copies:** right after `BACON_IN_COMBAT_PHASE=1`, the log copies the boards of the next opponent, our teammate and the next opponent's teammate, always in this order, into `ZONE=SETASIDE` and under our control.
  - Each copy starts with a hero that has its `PLAYER_ID` and gets `BACON_COMBAT_PHASE_HERO=1`. Its hero powers, trinkets, Deity, secrets and hand follow, then its minions between GameEntity's `1453=1` and `1453=0`, without a `ZONE_POSITION`. The log doesn't name the tags `1453` and `3533`.
  - Cards in the opponents' hands have their card ID there, before `HIDE_ENTITY` hides them.
  - Our own board isn't among them: it is in play as the Combat starts.
- **Entering:** two boards face each other each time `3533` goes back to 0 on GameEntity: first the two Front boards, then once more for each Reserve board, when the board before it is dead. Either teammate can have the Front board.
  - The hero and the minions enter as new entities; the hero powers, trinkets and hand of the copy enter themselves. When our teammate's board is on the field, our hero and minions are set aside.
  - A board can enter with other stats than its copy had, 42 times out of 395.
  - An enchantment on a card in another player's hand stays ours to control.
  - Grave Narrator (`BGDUO_112`) gives its teammate cards during the Combat. They have no card ID until something summons them, such as Sneed's New Shredder.
- **Timing:** everything after the first attack is logged at the same instant, the last Reserve board and the result included.
- **Rules:**
  - A Reserve board gets its Start of Combat when it enters. The survivors keep their Health, effects and attack order. In every pair the side with more minions attacks first.
  - When a team has no board left, the other's hero strikes. If that team's Reserve board never entered, its leftmost minions first fill the free slots, up to seven minions.
  - The damage is the Tier of the striking hero plus those of the minions on the field, up to the cap. Both teammates share one Health.

## Shop, board and Counters

- **Shop:** its minions and Tavern spells are in `ZONE=PLAY` under Bob's dummy player, with `ZONE_POSITION` counting from the left. In Combat the same dummy player holds the opponent's board, so only recruit turns count.
  - GameState leaves the Combat about a second into it and fills the next shop, up to 81 s before the client has shown the Combat (173 of 191 real Combats). So the shop is read from PowerTaskList alone, from its `BACON_IN_COMBAT_PHASE=0` on.
  - A card in the shop can turn into another: the client shows it with a `CHANGE_ENTITY`, and its place doesn't change.
- **Choices**, such as a Discover's, cover the shop from `GameState.DebugPrintEntityChoices` until `GameState.SendChoices`. Each of the 129 in five saved logs has both.
- **Hero pick:** four heroes under your Player in `ZONE=HAND`. PowerTaskList first moves them around, in the same batch of lines that ends with `MULLIGAN_STATE=INPUT` on your Player: only from there on is their `ZONE_POSITION` where you see them, and it lasts until `GameState.SendChoices` with `ChoiceType=MULLIGAN`.
  - `BACON_LOCKED_MULLIGAN_HERO=1` is on the heroes you see but can't pick: the outer two in all 30 picks of fourteen logs.
  - No saved log has a Reroll. The tracker takes it either way: the same entity turned into another card, or another entity in its place.
- **Counter tags:** the game keeps your running values on your Player entity.
  - `BACON_BLOODGEMBUFFATKVALUE` and `…HEALTHVALUE` are what your Blood Gems give on top of 1/1.
  - `TAVERN_SPELL_ATTACK_INCREASE` and `…HEALTH_INCREASE` are the bonus of your Tavern spells.
  - `BACON_OLD_GOD_ATTACK` and `…HEALTH` are the size of your Deity, 1/1 at the start of a lobby that has one.
  - `BACON_PLAYER_EXTRA_GOLD_NEXT_TURN` is the extra Gold of your next turn.
  - `BACON_FREE_REFRESH_COUNT` is on the Refresh button, `TB_BaconShop_8p_Reroll_Button`.
  - `MAXRESOURCES` is always 99 in the six saved logs: it is not the Gold limit.
- **Counter enchantments:** the other running values are enchantments `ATTACHED` to your Player, with the numbers in `TAG_SCRIPT_DATA_NUM_1` and `_2`. `Counters.cs` lists them. A card has at most one of them in `ZONE=PLAY` at a time (six logs), and the client sets a new one's numbers in the lines after `FULL_ENTITY` or `SHOW_ENTITY`.
  - `BG35_150pe` holds the Fodder of your next three Refreshes, the next one first.
  - In Duos the game takes them away for a Combat and puts back copies. GameState does it before the client starts the Combat, so their zone comes from PowerTaskList.
- **Gold next turn:** the turn opens with `TEMP_RESOURCES` equal to `BACON_PLAYER_EXTRA_GOLD_NEXT_TURN`, plus what your Accord-o-Trons give, plus 3 for each Overconfidence after a win and 1 after a tie (all 19 turns with any of them in six logs).
  - A magnetized Accord-o-Tron is the enchantment `BG26_147e` on its host, its Gold in `TAG_SCRIPT_DATA_NUM_1`. Overconfidence is `BG28_884e` on your Player.
- **Opponent's Deity:** an opponent's size is set on the dummy player right after their `HERO_ENTITY`, before the first attack, and goes back to 0 when they leave.
- **Counters in a Combat:** the client changes these values as it shows the Combat, while GameState has the ones you are left with about a second into it.
  - A few bonuses end with the Combat, such as Frostwolf Fervor's on Tavern spells, and a value also falls when the minion behind it dies.
  - So what lasts is the highest value the client has shown, capped by GameState's latest. In 231 real Combats that was the value of the next recruit turn every time, enchantments included (Undead grew in 10 of them, Automatons in 12).
- **Duos:** while the teammate's board fights, the client gives your Player their values.
  - Yours go to 0, `HERO_ENTITY` becomes the teammate's hero, and then their values come, one `TAG_CHANGE` each.
  - Theirs go to 0, with the very timestamp of the `HERO_ENTITY` that puts your hero back, so what they had just before is what they keep. A bonus that ends with the Combat is gone earlier. In 172 visits of a teammate's board, none came back with less than that.
  - The hero's `PLAYER_ID`, against your `BACON_DUO_TEAMMATE_PLAYER_ID`, tells whose board it is. The client showed the teammate's in 158 of 186 real Duos Combats.

## Lobby tribes

- **Tags:** pool minions carry `IS_BACON_POOL_MINION=1` and `BACON_SUBSET_<TRIBE>` tags.
  - Heroes, Tavern spells and tokens carry subset tags too, so only pool minions count.
  - Some suffixes differ from cards.json's races: MECH, QUILLBOAR, ELEMENTALS. `Tribes.cs` maps them; ALL and TOTEM are not Tribes.
- **Counting:** a dual-Tribe minion is in the pool if either of its Tribes is, so only single-Tribe minions are counted.
  - Counting dual-Tribe ones made Naga look like a Lobby tribe for turns 2–5 of a real Solo Game.
  - The five Tribes are known by turn 1–4.
- **Timing:** a minion's tags arrive over several lines, so it is counted once all of them are in.
- **At hero pick:** the log says nothing about Tribes yet; memory has them (see Memory).

## Actions (APM)

Every Action is one `GameState.SendOption()` line, followed at once by a GameState block. Hero pick and Discovers go through `SendChoices` and don't count. All 2,133 SendOption lines in the real logs fall in recruit time.

| Action | Option on | Block that follows |
|---|---|---|
| buy | `TB_BaconShop_DragBuy` (minions), `TB_BaconShop_DragBuy_Spell` (Tavern spells) | `BLOCK_START BlockType=PLAY` |
| sell | `TB_BaconShop_DragSell` | `PLAY` |
| play | a card in HAND | `PLAY` on the card |
| refresh | `TB_BaconShop_8p_Reroll_Button` | `PLAY` |
| freeze | `TB_BaconShopLockAll_Button` | `PLAY` |
| tier up | `TB_BaconShopTechUp0N_Button` | `PLAY` |
| hero power | our HERO_POWER entity | `PLAY` |
| reposition | our minion in PLAY | `MOVE_MINION` |
| Activate power | our minion in PLAY | `PLAY` |
| Duos pass | (not recorded) | `DECK_ACTION`, with `IS_USING_PASS_OPTION=1` |

Recruit time runs from GameState `TURN=1`, or from PowerTaskList `BACON_IN_COMBAT_PHASE=0`, until GameState `BACON_IN_COMBAT_PHASE=1`. Measured on GameState alone, one Game's recruit time grew from 21 to 28 minutes.

## Card data (HearthstoneJSON, enUS)

- **URL:** `https://api.hearthstonejson.com/v1/latest/enUS/cards.json`, not `<build>` with the log's `BuildNumber`: Blizzard also changes cards on its servers, and the client's build stays the same. On 21–22 Dec 2026 the logs still said build 258741, but all 31 changed minions seen had the stats of build 260747, published on 15 Dec.
- **Fields:**
  - `techLevel`: the Tier.
  - `races`: an array; `race` holds only one of the Tribes.
  - `battlegroundsPremiumDbfId`: the Golden version.
  - `isBattlegroundsPoolMinion`.
  - `isBattlegroundsPoolSpell`: can be false on a Tavern spell, whose type is `BATTLEGROUND_SPELL`.
  - `isBattlegroundsDuosExclusive`.

## Memory (read-only, UnitySpy at 71d31783)

The paths follow Firestone's readers. The Rating, before and after a Game, and whose board is on screen are confirmed against the live client (build 258741, 28 Dec 2026). The Lobby tribes and the portrait under the cursor aren't yet.

- **Lobby tribes:** `GameState.s_instance.m_availableRacesInBattlegroundsExcludingAmalgam`, a `List<int>` of TAG_RACE ids. `Tribes.ByRaceId` names them.
- **Whose board is on screen** in a Duos recruit turn: `TeammateBoardViewer.s_instance.m_viewingTeammate`, true while you look at your teammate's.
  - In a real Duos Game it was true 20 times, for 0.2 to 29 seconds, and 17 of them began and ended within one recruit turn.
  - The client sets it back to false itself, within 0.6 seconds of the recruit turn's end.
- **Portrait under the cursor** on the leaderboard: `PlayerLeaderboardManager.s_instance.m_currentlyMousedOverTile.m_playerHeroEntity.m_cardIdInternal`, with no tile when there is none. The names are those in the client's class library of 30 Dec 2026; it was never read from a running game yet.
  - Without it the hero comes from the order of `PLAYER_LEADERBOARD_PLACE`. PowerTaskList has the places after a Combat up to 17 seconds before `BACON_IN_COMBAT_PHASE=0`, with others in between, and the log doesn't say when the client moves the portraits.
- **Rating:** `NetCache` → `m_netCache.valueSlots`, in `<Rating>k__BackingField` and `<DuosRating>k__BackingField`.
- **Rating after a Game:** `GameState.s_instance.m_gameEntity.<RatingChangeData>k__BackingField._NewRating`. The tracker tries up to 10 times, 1.5 s apart.
- **A read as a Game starts can fail.** In two launches of 29–30 Dec 2026 none of the three Games had its Rating before, though the one after was read; in the launches between them every Game had both.
  - An image built later in the second launch read the Rating at once. So the likely cause is the image of the game's classes, which the tracker built at its first read of a launch, while the client was loading, and kept for the whole launch.
  - It now builds a new one whenever a read finds nothing, and reads the Rating again at the first Combat.
