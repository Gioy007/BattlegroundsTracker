# Combat odds engine for a personal Hearthstone Battlegrounds tracker (state as of 19 Dec 2026, build 258741)

Method note: research done 2026-12-19.

- **Repository facts** (language, licence that GitHub detects, last push, size, file trees) come live from the GitHub REST API through `gh api`.
- **Code facts** come from source files read with `gh api .../contents`.
- **npm facts** come from `registry.npmjs.org` metadata. Files inside published npm packages were read as text through `unpkg.com`; nothing was installed or run.
- **Blizzard pages** were read through a fetch tool that summarises the page. The load-bearing ones were fetched a second time to check the wording; the rest are marked "not spot-checked".
- **Log facts** come from the six launch folders under `D:\Games\Hearthstone\Logs\` (13–18 Dec 2026): 103 Solo and 27 Duos Combats, counted with throw-away Node scripts that read only `GameState.DebugPrint*` lines.
- **Card facts** come from the cached `%LOCALAPPDATA%\BattlegroundsTracker\cards\258741.json`.

No third-party binary was downloaded or run. Hearthstone was not touched.

Labels:
- **[OFFICIAL]** Blizzard's own text.
- **[PROJECT]** a tracker's or simulator's own code, package metadata or docs.
- **[LOG]** the real logs on this machine.
- **[DATA]** HearthstoneJSON `cards.json`.
- **[SECONDARY]** wiki text, used only where no Blizzard source exists.
- **[UNVERIFIED]** a claim this research could not check.

HDT's current source is private. HDT code is read from the unofficial fork `beexped7valorant-cmd/Hearthstone-Deck-Tracker` (last push 2026-11-26), as in the earlier notes. It is all rights reserved and was read only to learn what Bob's Buddy is fed and when.

## Takeaways

1. **No simulator is both reusable and current, except under copyleft.**
   - **Closed:** Bob's Buddy and Firestone's current simulator (all rights reserved since 28 Sep 2026).
   - **Current for Season 15:** cinder-hs `bg-sim-core`, a Rust crate under GPL-3.0-or-later, updated 16 Dec 2026.
   - **Permissive but out of date:**
     - Firestone's simulator up to npm 1.1.759 (25 Sep 2026) declares MIT and ships its TypeScript inside source maps, but it predates Season 15.
     - TavernGym (MIT) is a full-game Rust engine at patch 37.0.2.
   - **Not current and AGPL:** Tavern Ledger, which has no Season 15 cards.
2. **Everyone uses plain Monte Carlo:** play the same two starting boards thousands of times with fresh random choices and count wins, ties and losses.
   - Bob's Buddy: up to 10,000 runs within 1.5 s (3 s or 5 s for heavy boards). Below 500 runs it shows "not enough data".
   - Firestone: 8,000 runs within 8 s.
   - cinder: 10,000 runs with no time limit.
   - At 10,000 runs a win chance is known to about ±1 point (95%).
3. **The log gives everything a simulator needs, and more.**
   - Within about one second of Combat start, `GameState` holds the opponent's hero, Hero Power, board (stats, keywords, enchantments), quest reward entities and the damage cap.
   - It also holds the **whole fight and its result**, a median 32 s before the client finishes showing it.
   - So the snapshot can be taken at the first ATTACK, after Start of Combat has already resolved (cinder's design), and every Combat in every log is a free test case.
4. **Card effects exist only as English text.**
   - `cards.json` flags keywords and broad mechanics, but no effect is machine-readable.
   - About 95–99 of the 279 current pool minions need hand-written combat code, plus 16 Hero Powers, the 3 Deities and some quest rewards.
   - Season 15 alone added 17 such pool minions.
5. **Policy:**
   - I found no Blizzard statement about combat odds.
   - The only Blizzard yardstick is the tournament rule that a tracker may show only what the unmodified client shows.
   - The "only after Combat starts" rule is HearthSim's own design choice for Bob's Buddy (2020).
   - Since the log reveals the real outcome early, the tracker should show odds from the snapshot and never the actual result ahead of the client.
6. **Recommendation:** Option A, cinder run as a separate, user-installed process.
   - It gives the best accuracy for the least work, keeps per-patch card work at zero and needs no relicensing.
   - If cinder stalls, the fallback is Option B: relicense this repo GPL-3.0-or-later and port or embed `bg-sim-core`.

## 1. Existing simulators: licence, language, activity, card pool, size, legal fit

### Takeaway
Only two simulators are maintained for the 37.2 pool (build 258741), and both are closed:
- Bob's Buddy, inside HDT;
- Firestone's `@firestone-hs/simulate-bgs-battle` 2.x, published the day of this research.

The open ones that track the current season are copyleft: cinder-hs (GPL-3.0-or-later, Season 15 work on 16 Dec) and JenyaYDN/bg-sim (GPL-3.0, last commit 6 Dec).

The permissive options are a frozen pre-Season-15 snapshot of Firestone's simulator, which declares MIT, and TavernGym (MIT, a full-game engine at 37.0.2). Everything else permissive is years old.

This repo is public with **no licence file**, so it is all rights reserved by default. The owner can still choose any licence, including GPL, because its only vendored code (UnitySpy) is MIT.

### Cited Findings

| Project | Language, build | Licence | Last code activity | Current pool (258741)? | Size | Legal use by this repo |
|---|---|---|---|---|---|---|
| **Bob's Buddy** (HearthSim) | .NET library, namespace `BobsBuddy.Simulation`, shipped as `lib/BobsBuddy.dll` | Closed: `HearthSim/BobsBuddy` returns 404; HDT README: "All Rights Reserved" | Ships with HDT releases | Maintained: HDT refuses odds for cards Bob's Buddy doesn't know | Unknown | Reference only (documented behaviour) |
| **Firestone** `@firestone-hs/simulate-bgs-battle` 2.1.6 | TypeScript, plus a Rust native addon (`bgs-sim.win32-x64.node`, 1.85 MB) and WASM (1.48 MB) | "All rights reserved" (since 1.1.761, 2026-09-28) | Published 2026-12-19 | Yes | 3,184 files; 1,060 JS files (4.2 MB); 955 card files | Reference only |
| **Firestone simulator ≤ 1.1.759** | Compiled JS plus `.d.ts`; source maps embed the original TypeScript (`sourcesContent`) | `package.json` says "MIT" for 755 versions (1.0.0 → 1.1.759); no LICENSE file, empty `author` | 1.1.759 published 2026-09-25 | No: pre-Season 15 | 920 JS files (1.48 MB); 828 card files | Port is plausible under MIT; confirm with the author first |
| **cinder-hs** `bg-sim-core` | Rust crate; CLI `simulate`, `verify-combat`, `sim-audit` | GPL-3.0-or-later | v0.1.0-beta.8, 2026-12-16 (Season 15 card fixes) | Tracks it: a `season_15.rs` module and Season 15 fixes; per-card coverage not measured | About 1.0 MB of non-test Rust in 18 files (`fight/mod.rs` alone 415 KB), plus 290 KB of fight tests and a log corpus | Separate process with no relicensing; dependency or port only if this repo becomes GPL-3.0-or-later |
| **Tavern Ledger** `combat-sim` | Rust crate, plus WASM for the website | AGPL-3.0-only (GitHub shows NOASSERTION) | Last code commit on `main` 2026-11-04; release v0.2.7 2026-10-24 | No: no `BG37_*` id in its card status list | 87 `.rs` files, 939 KB | Separate process, or reference; an AGPL relicence for a port |
| **TavernGym / AutoTavern** (MCG-NJU) | Rust engine with Python bindings; whole 8-player games | MIT | Last push 2026-11-04 | No: targets 37.0.2; the fork `PrentendYan/taverngym-37.2` (MIT) applied 37.2.2 balance on 2026-12-10 | 82 `.rs` files, 1.7 MB src, plus 0.97 MB tests | Dependency, FFI or port are allowed; fit for log snapshots unverified |
| **JenyaYDN/bg-sim** | C++20 engine in one file (`native/bgsim.cpp`, 161 KB), Electron and QML overlay | GPL-3.0 | Created 2026-11-25, last commit 2026-12-06 | Unverified; claims about 99% of real combats are supported | 161 KB engine | Separate process, or GPL |
| **Hearthpulse-Companion** (C#) | C# overlay with BG odds | Proprietary EULA, "All rights reserved" | 2026-12-18 | n/a | n/a | None |
| **bobai-rs** | Rust advisor with a combat lab | No licence file | 2026-12-19 | n/a | n/a | None |
| Old permissive engines: `twanvl/hearthstone-battlegrounds-simulator` (C++), `utilForever/battlegrounds-rs` (Rust), `XBagon/hsbgsim` (Rust) | | MIT | 2020-01, 2022-09, 2023-10 | No: years out of date | 289 KB, 1.6 MB, 2.1 MB repos | Port allowed; card pool useless |
| `Neymarlhl/battlegrounds-simulator` | C++17, "in development" | MIT | 2026-08-05 | No | 87 KB repo | Port allowed; too small to matter |
| No licence: `yossielimelech/BGSimulator` (C#), `LaunchGemini/Neural-BGSimulator` (C#), `Gallo13th/HSBRSIM`, `janvdvegt/Ghastcoiler` (Python) | | None | 2020-01, 2024-09, 2026-12, 2026-04 | — | — | None |
| `debruijn/battlegrounds-simulator` | Python | GPL-3.0 | 2024-06 | No | 42 KB | — |
| `numbereleven-a/HDT-HistoryCombatSimulation` | C# HDT plugin | MIT | 2026-12-12 | — | — | Not a simulator: it reads Bob's Buddy's results |

Sources by row:
- **Bob's Buddy:**
  - The repo 404: [GitHub API](https://api.github.com/repos/HearthSim/BobsBuddy).
  - HDT licence: [HDT README](https://github.com/HearthSim/Hearthstone-Deck-Tracker/blob/docs/README.md).
  - The DLL ships in an HDT fork: [hyc3z/Battlegrounds-Tracker README](https://github.com/hyc3z/Battlegrounds-Tracker).
  - Per-card check: `SupportedCards.VerifyCardIsSupported` in [BobsBuddyInvoker.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyInvoker.cs).
- **Firestone:**
  - Versions, licences and dates: [npm registry metadata](https://registry.npmjs.org/@firestone-hs/simulate-bgs-battle).
  - Licence fields: [2.1.6 package.json](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/package.json) and [1.1.759 package.json](https://unpkg.com/@firestone-hs/simulate-bgs-battle@1.1.759/package.json).
  - File listings: [unpkg 2.1.6](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/?meta) and [unpkg 1.1.759](https://unpkg.com/@firestone-hs/simulate-bgs-battle@1.1.759/?meta).
  - Embedded TypeScript: [attack.js.map in 1.1.759](https://unpkg.com/@firestone-hs/simulate-bgs-battle@1.1.759/dist/simulation/attack.js.map).
  - No public source repo: `Zero-to-Heroes/bgs-simulator` is 404 ([GitHub API](https://api.github.com/repos/Zero-to-Heroes/bgs-simulator)), and the Zero-to-Heroes org lists no simulator repo ([org repos](https://api.github.com/orgs/Zero-to-Heroes/repos)).
- **cinder-hs:**
  - Licence: [LICENSE](https://github.com/megusto0/cinder-hs/blob/main/LICENSE) and the README's licence section ([README](https://github.com/megusto0/cinder-hs)).
  - Activity: [commits](https://api.github.com/repos/megusto0/cinder-hs/commits) and [releases](https://github.com/megusto0/cinder-hs/releases).
  - Size: [tree](https://api.github.com/repos/megusto0/cinder-hs/git/trees/main?recursive=1).
  - CLI: [bg-cli/src/main.rs](https://github.com/megusto0/cinder-hs/blob/main/bg-cli/src/main.rs).
- **Tavern Ledger:**
  - Licence header: [LICENSE](https://github.com/KBroneZ/tavern-ledger/blob/main/LICENSE).
  - Card statuses: [card_status.json](https://github.com/KBroneZ/tavern-ledger/blob/main/crates/combat-sim/data/card_status.json).
  - Activity: [releases](https://github.com/KBroneZ/tavern-ledger/releases).
- **TavernGym:**
  - Overview: [AutoTavern README](https://github.com/MCG-NJU/AutoTavern).
  - Coverage: [docs/CONTENT.md](https://github.com/MCG-NJU/AutoTavern/blob/main/docs/CONTENT.md).
  - 37.2 fork: [taverngym-37.2 commits](https://api.github.com/repos/PrentendYan/taverngym-37.2/commits).
- **JenyaYDN/bg-sim:** [README](https://github.com/JenyaYDN/bg-sim) and [LICENSE](https://github.com/JenyaYDN/bg-sim/blob/main/LICENSE).
- **Hearthpulse:** [LICENSE](https://github.com/Zulut30/Hearthpulse-Companion/blob/main/LICENSE).
- **Everything else:** metadata from GitHub repository searches ([search "battlegrounds simulator"](https://api.github.com/search/repositories?q=battlegrounds+simulator&sort=updated&per_page=30), and searches for "bobs buddy", "battlegrounds language:C#" and "hearthstone battlegrounds language:Rust").

**More detail:**
- **Firestone's pre-Season-15 gap.** I matched card file names in each version against the current pool's combat-relevant minions (the 99 of §4). 1.1.759 has same-name files for 63 of them; 2.1.6 has 82. The 19 found only in 2.1.6 are mostly Season 15 `BG37_*` cards: Land Upheaver, Hammer Hero, Saronite Colossus, Desert Duelist, Merciless Warden and others. The other misses in both versions are keyword-only cards, or cards handled in the engine core (Titus Rivendare, Blade Collector), so this name match undercounts coverage. — [PROJECT] same unpkg listings, [DATA]
- **Firestone's 2.x engine.** 2.x tries the Rust engine first (`runNativeSimulation`) and falls back to the TypeScript engine, recording `nativeRefusal` when the native engine declines. — [simulate-bgs-battle.js 2.1.6](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/dist/simulate-bgs-battle.js)
- **Firestone's own terms.** Firestone's Terms of Service forbid copying or reproducing "the Service" without written permission. The main `firestone` repo has no licence file. — [tos.md](https://github.com/Zero-to-Heroes/firestone/blob/master/tos.md), [GitHub API](https://api.github.com/repos/Zero-to-Heroes/firestone)
- **Tavern Ledger's last accuracy figures.** Its accuracy page reports, measured 19 Oct 2026 on engine 0.16.0:
  - the most likely result was right in 89% of Solo combats (47 of 53) and 83% of Duos combats (324 of 390);
  - 3% of Duos combats got no odds;
  - newest build checked: 254477. — [tavernledger.net/accuracy](https://tavernledger.net/accuracy/)
- **Tavern Ledger and the current pool.** Of the 99 current combat-relevant pool minions, its `card_status.json` marks 50 "exact", 16 "approximate" and 1 "refused", and leaves 32 unlisted. Every Season 15 one is unlisted. What "unlisted" means to the engine is [UNVERIFIED]. — [card_status.json](https://github.com/KBroneZ/tavern-ledger/blob/main/crates/combat-sim/data/card_status.json), [DATA]
- **TavernGym's coverage.** TavernGym lists 244 shop minions (239 scripted), 116 heroes, 70 Tavern spells and 234 trinkets for client 37.0.2.256589. It warns that being listed is coverage, not proof of accuracy. — [CONTENT.md](https://github.com/MCG-NJU/AutoTavern/blob/main/docs/CONTENT.md)
- **This repo's licence status:**
  - It is public, created 2026-12-15, and GitHub detects no licence. — [GitHub API](https://api.github.com/repos/Gioy007/BattlegroundsTracker)
  - The root holds no LICENSE file. The vendored `src/UnitySpy/LICENSE` is MIT. — [LOG: repo checkout]
  - Without a licence, code stays under exclusive copyright. Publishing on GitHub only lets others view and fork it. — [choosealicense.com/no-permission](https://choosealicense.com/no-permission/)
- **What GPL means for each way of using the code.** The GNU GPL FAQ says:
  - Modules linked into one executable or one shared address space form one program.
  - Pipes, sockets and command-line arguments normally connect separate programs, unless they exchange intimate internal data structures. — [GPL FAQ #MereAggregation](https://www.gnu.org/licenses/gpl-faq.html#MereAggregation)
  - A translation to another language is a modified version and must carry the same GPL. — [#TranslateCode](https://www.gnu.org/licenses/gpl-faq.html#TranslateCode)
  - Private, unreleased modifications carry no obligation. — [#GPLRequireSourcePostedPublic](https://www.gnu.org/licenses/gpl-faq.html#GPLRequireSourcePostedPublic)

### Inferences
- **Re-verification of the earlier notes:**
  - Bob's Buddy is closed source: confirmed.
  - cinder is Rust under GPL-3: confirmed. The precise SPDX id is GPL-3.0-or-later.
  - "Firestone's simulator is all rights reserved" holds only for versions **≥ 1.1.761**. The earlier note missed that 755 earlier versions declare MIT.
- **Legal fit for a public, personal repo.** Not legal advice.
  - **Closed code** (Bob's Buddy, current Firestone, Hearthpulse, bobai-rs, unlicensed repos): read for ideas only, never copy.
  - **GPL and AGPL engines:**
    - Calling a user-installed binary through command-line arguments and JSON on stdout keeps this repo under any licence (aggregate).
    - A NuGet-style dependency, FFI into the same process, or a C# port makes this repo a GPL work. Since the repo has no licence yet and its only vendored code is MIT, relicensing it GPL-3.0-or-later is open to the owner.
  - **MIT** (TavernGym, Firestone ≤ 1.1.759): a port is fine with the MIT notice kept.
- **The Firestone MIT snapshot is legally the most interesting and the most awkward.**
  - The grant rests only on a `package.json` field, with no LICENSE text and no named author.
  - The author has since switched to "All rights reserved".
  - It also needs the Season 15 catch-up at once.
  - If used, keep the MIT notice naming Zero to Heroes, pin to 1.1.759, and ask the author first.

### Gaps
- I did not measure cinder's per-card coverage of the current pool. That needs running its `sim-coverage` command, which is a third-party binary.
- I did not check whether TavernGym's saved-state format can express a board taken from the log: enchantment-borne effects, per-game counters such as Undead attack bonus or Blood Gem values, and stats beyond card defaults.
- I did not check whether npm's `license` field alone is a valid MIT grant in the user's jurisdiction.

## 2. How odds are computed: what Bob's Buddy, HDT and Firestone document or show

### Takeaway
All of them use Monte Carlo.
1. Freeze both boards.
2. Play the Combat N times with fresh random choices: first attacker on a tie, targets, random effects.
3. Report the share of wins, ties and losses, often with damage ranges and lethal chances.

What differs between them:
- **Number of runs:** Bob's Buddy 10,000; Firestone 8,000; cinder 10,000.
- **Time budget:** Bob's Buddy 1.5 to 5 s; Firestone 8 s; cinder none.
- **Inputs:** Bob's Buddy and Firestone feed far more than the boards: Hero Powers with their counters, quests, trinkets, secrets, hands, Duos teammates, per-game counters, the damage cap.
- **Unsupported effects:**
  - Bob's Buddy refuses to show odds.
  - Firestone simulates anyway, except two named edge cases.
  - cinder labels every card's support level and audits only fully supported fights.

### Cited Findings
- **Bob's Buddy, public description** [PROJECT, 2020]:
  - It runs upwards of 10,000 combats on both boards.
  - Each change goes through a test suite of thousands of tests, and accuracy is monitored continuously.
  - It re-simulates when non-random information is revealed (Akazamzarak's secrets).
  - Results come only after combat begins, when no decision is left. The policy reading of this is in §5.

  Source: [HSReplay, "Introducing Bob's Buddy" (24 Apr 2020)](https://articles.hsreplay.net/2020/04/24/introducing-bobs-buddy/)
- **Bob's Buddy run limits in HDT's code** [PROJECT, read as documentation]:
  - `Iterations = 10_000`; `MaxTime = 1_500` ms.
  - `MaxTimeForComplexBoards = 3_000` when either side has 6 or more minions.
  - `MaxTimeForLeapfrogger = 5_000` when a side has a Leapfrogger and at least 3 minions.
  - `ThreadCount = ProcessorCount / 2`, through `SimulationRunner().SimulateMultiThreaded`.
  - A 500 ms wait (`StateChangeDelay`) after Combat starts before running.
  - A 2,000 ms wait if a Reborn Rite Hero Power is active.
  - If the time ran out with 500 or fewer runs done, the state is `NotEnoughData`.

  Source: [BobsBuddyInvoker.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyInvoker.cs)
- **Bob's Buddy inputs.** Per player, teammate, opponent and opponent's teammate:
  - `Side` (minions with enchantments built by `EnchantmentFactory`);
  - `HeroPowers`, `Secrets`, `Trinkets`, `Quests`, `Hand`;
  - `Health`, `BackToBackAtk`/`BackToBackHealth`, `ResourcesSpentThisGame`;
  - global `DamageCap` and `isDuos`;
  - attached minions for cards that store one (Lock and Load, Sandy, Flobbidinous Floop, the Summoning Sphere trinket).

  Source: [BobsBuddyInvoker.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyInvoker.cs)
- **When Bob's Buddy starts:**
  - Solo: when GameEntity tag `2022` goes from 1 to 0, and only if the GameEntity `TURN` is past the shopping turn.
  - Duos: when tag `3533` goes from 1 to 0.
  - In Duos it waits for both teammates' boards (`WaitingForTeammates`) and can show a partial result (`CombatPartial`).

  Source: [TagChangeActions.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/LogReader/Handlers/TagChangeActions.cs), [BobsBuddyInvoker.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyInvoker.cs). In the first Combats of one Solo log, both tags are unnamed and flip within about 0.2–0.6 s of `BACON_IN_COMBAT_PHASE=1` — [LOG]
- **Bob's Buddy display states:**
  - `Combat` (current combat), `Shopping` (previous combat's result, shown during the next recruit phase), `CombatWithoutSimulation` and `GameOver`.
  - The Twitch states include `OpponentSecrets` and `TooFewSimulations`.

  Source: [BobsBuddyState.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyState.cs). HearthSim's help page names the settings "Enable combat simulations" and "Show results during combat phase" — [HearthSim help (2 Oct 2020)](https://help.hearthsim.net/en/articles/4106635-how-do-i-get-bob-s-buddy-to-show)
- **Bob's Buddy and unmodelled effects.** The error states are `UpdateRequired`, `NotEnoughData`, `UnknownCards`, `UnsupportedCards` and `UnsupportedInteraction`.
  - A board card unknown to Bob's Buddy, or a card whose text changed while Bob's Buddy has an implementation for it, stops the run with `UnknownCards`.
  - An `UnsupportedInteractionException` thrown during simulation shows an error message and is reported.
  - So Bob's Buddy prefers no odds to wrong odds.

  Source: [BobsBuddyErrorState.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyErrorState.cs), [BobsBuddyInvoker.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyInvoker.cs)
- **Firestone run limits** [PROJECT]:
  - 8,000 simulations and an 8,000 ms limit, both in the in-game board parser and in the preferences `bgsSimulatorNumberOfSims` / `bgsSimulatorMaxDurationInMillis`.
  - Intermediate results every 200 runs.
  - One local worker (`numberOfWorkers = 1`).
  - A remote simulation API, for premium users only.
  - The library's own defaults are the same: `numberOfSimulations || 8000`, `maxAcceptableDuration || 8000`, `intermediateResults ?? 200`, and damage ranges at `damageConfidence` 0.9.
  - It counts won, tied, lost and lethal outcomes and stores sample replays.

  Source: [bgs-player-board-parser.ts](https://github.com/Zero-to-Heroes/firestone/blob/master/libs/game-state/src/lib/services/game-events/event-parser/battlegrounds/bgs-player-board-parser.ts), [preferences.ts](https://github.com/Zero-to-Heroes/firestone/blob/master/libs/shared/common/service/src/lib/models/preferences.ts), [bgs-battle-simulation.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/master/libs/battlegrounds/core/src/lib/services/simulation/bgs-battle-simulation.service.ts), [bgs-battle-simulation-worker.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/master/apps/legacy/src/app/impl/bgs-battle-simulation-worker.service.ts), [simulate-bgs-battle.js 2.1.6](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/dist/simulate-bgs-battle.js)
- **Firestone inputs** (`BgsBattleInfo`):
  - Up to four boards: player, player's teammate, opponent, opponent's teammate.
  - Per player: hero `cardId`, `hpLeft`, `tavernTier`, Hero Powers (with `info`–`info6`, Avenge counters, `used`/`activated`), quest entities and rewards, `hand`, `secrets`, `trinkets`, enchantments.
  - A `globalInfo` block of about 70 per-game counters, for example `UndeadAttackBonus`, `BloodGemAttackBonus`, `SpellsCastThisGame` and `BeastsSummonedThisCombat`.
  - Game state: `currentTurn`, `validTribes`, `anomalies`.
  - Options include `applyDamageCap`.

  Source: [bgs-battle-info.d.ts](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/dist/bgs-battle-info.d.ts), [bgs-player-entity.d.ts](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/dist/bgs-player-entity.d.ts), [bgs-battle-options.d.ts](https://unpkg.com/@firestone-hs/simulate-bgs-battle@2.1.6/dist/bgs-battle-options.d.ts)
- **Firestone and unmodelled effects.** `isSupportedScenario` refuses only two cases: a Deathstalker Rexxar "stitched" enchantment and a Zilliax assembled enchantment. Everything else is simulated. — [bgs-utils.ts](https://github.com/Zero-to-Heroes/firestone/blob/master/libs/game-state/src/lib/services/battlegrounds/bgs-utils.ts)
- **cinder** [PROJECT]:
  - Default `Settings` is 10,000 iterations, no time budget, parallel chunks. — [bg-sim-core/src/lib.rs](https://github.com/megusto0/cinder-hs/blob/main/bg-sim-core/src/lib.rs)
  - Support is judged for a simulation that starts at the first attack. Each card is `Implemented`, `Partial`, `BeforeFirstAttack` (Start of Combat effects already applied on the logged board), `NoCombatEffect` or `Missing`, and only fully covered fights enter its audit. — [support.rs](https://github.com/megusto0/cinder-hs/blob/main/bg-sim-core/src/support.rs)
  - The README claims a 3.8 ms median per fight simulation and benchmarks against HDT and Firestone Standalone. — [README](https://github.com/megusto0/cinder-hs)
- **Tavern Ledger** [PROJECT] gives an early estimate from the boards before Start of Combat, then win/tie/lose from the first attack. It marks every card "exact", "approximate" or "refused". — [README](https://github.com/KBroneZ/tavern-ledger), [card_status.json](https://github.com/KBroneZ/tavern-ledger/blob/main/crates/combat-sim/data/card_status.json)
- **JenyaYDN/bg-sim** [PROJECT] runs hundreds of thousands of fights. When a card is unknown, it says the combat is not supported and names the card. — [README](https://github.com/JenyaYDN/bg-sim)

### Inferences
- **How many runs are enough.** The sampling error of a proportion p after N independent runs is √(p(1−p)/N). At the worst case p = 0.5, the 95% margin is:
  - ±0.98 points at 10,000 runs;
  - ±1.1 at 8,000;
  - ±3.1 at 1,000;
  - ±4.4 at 500, which is Bob's Buddy's cut-off.

  Beyond about 10,000 runs, the model's error dominates, not the sampling error.
- **Time budget for this tracker.** About 1–2 s on a background thread is the established norm. The Combat animation lasts a median of 34 s in our logs (§4), so even 5 s is invisible to the user.
- **Unsupported effects.** Bob's Buddy's "no odds rather than wrong odds" fits a personal tool best. cinder's per-card status table is the cleanest way to implement it.

### Gaps
- I found no published accuracy figures for Bob's Buddy or Firestone after 2020.
- I did not read Bob's Buddy's own engine. It is closed, so its rules ordering is unknown.

## 3. Combat rules a simulator must get right

### Takeaway
Blizzard has never published a full combat rulebook. Its own texts cover:
- left-to-right attack order;
- random targets with Taunt priority;
- Divine Shield and Venomous (per combat), Windfury (Mega-Windfury removed), Resilient;
- Hero Power Start of Combat resolving before minion Start of Combat;
- "when you have space" summons waiting for all Start of Combat effects;
- the damage cap;
- Duos sequential fights.

Who attacks first, Deathrattle and Avenge order, simultaneous deaths, failed summons on a full board and the exact damage formula have **no Blizzard source**. They come from the wiki or from other simulators' code, and must be confirmed against real logs.

### Cited Findings
- **Attack order and targets** [OFFICIAL, Nov 2019]:
  - Minions take turns attacking, starting with each player's left-most minion.
  - The enemy attacked is random unless a Taunt minion is present.
  - Keywords work as in normal Hearthstone.
  - Divine Shield blocks the first source of damage.

  Source: [Introducing Hearthstone Battlegrounds](https://news.blizzard.com/en-us/hearthstone/23156373)
- **Who attacks first** [SECONDARY]: the side with more minions; random on a tie. Summoned minions join the left-to-right order. — [hearthstone.wiki.gg Battlegrounds/Combat (edited 14 Apr 2026)](https://hearthstone.wiki.gg/wiki/Battlegrounds/Combat)
  - [UNVERIFIED] A quick count in our logs at the first ATTACK did not reproduce this cleanly. The attacking side had more minions in 59, equal in 13 and fewer in 22 of 94 Solo Combats. Start of Combat effects change the boards before that point, and my board bookkeeping is unproven, so this is inconclusive rather than a contradiction. — [LOG]
- **Venomous, Poisonous, Windfury, Magnetic** [OFFICIAL]:
  - Patch 26.2 (8 May 2023) removed Poisonous and added Venomous: only the first minion a Venomous minion damages is destroyed.
  - The same patch removed Mega-Windfury: a tripled Windfury minion keeps plain Windfury.
  - It also allowed Magnetizing to a Mech on a full board.

  Source: [26.2 Patch Notes](https://hearthstone.blizzard.com/en-us/news/23935322/26-2-patch-notes). Patch 36.2 (3 Aug 2026) made Venomous destroy the first minion it damages **each combat**, because Fishbait allows attacks in the recruit phase — [36.2 Patch Notes](https://hearthstone.blizzard.com/en-us/news/24290432/36-2-patch-notes)
- **Resilient and summons that wait for space** [OFFICIAL, 23 Nov 2026]:
  - Resilient (new in Season 15): the minion takes half damage, rounded up, when attacked.
  - Effects that summon once there is space in combat now wait until all Start of Combat effects resolve.

  Source: [An Early Look at Patch 37.2](https://hearthstone.blizzard.com/en-us/news/24316976/an-early-look-at-patch-372-battlegrounds-season-15-2v2-tavern-brawl-and-more)
- **Season 15 systems** [OFFICIAL, same article]:
  - Deities each have their own awaken rule: C'Thun and Y'Shaarj after 4 friendly Aberrations die per combat, N'Zoth after 3.
  - Stealth left the Bonus Keyword pool.
  - Trinkets rotated out, except for two heroes.
  - The Timewarped Tavern is back on turns 6 and 9.
- **Start of Combat order** [OFFICIAL, 18 Feb 2025]: deaths caused by Start of Combat Hero Powers resolve before minion Start of Combat effects trigger. — [31.6 Patch Notes](https://hearthstone.blizzard.com/en-us/news/24179332/31-6-patch-notes)
- **Taunt, Reborn and Rally** [OFFICIAL]. The quotes were read through the summarising fetch and not spot-checked.
  - Patch 34.2 changed how Taunt and Reborn are applied and removed. — [34.2 Patch Notes (1 Dec 2025)](https://hearthstone.blizzard.com/en-us/news/24244423/34-2-patch-notes-battlegrounds-arena-and-gameplay-updates)
  - Rally triggers whenever the minion attacks. — [33.2 Patch Notes (1 Aug 2025)](https://hearthstone.blizzard.com/en-us/news/23223019/33-2-patch-notes)
  - Avenge (X) acts after X friendly minions die. — [21.2 Patch Notes (31 Aug 2021)](https://hearthstone.blizzard.com/en-us/news/23712592/21-2-patch-notes)
- **Cleave** is not a keyword. The current pool has one cleave card, Blade Collector, whose text says it also damages the enemies next to its target. — [DATA] `BG26_817`
- **Deathrattle order, Avenge timing relative to Deathrattles, simultaneous deaths, full-board summons, and which player's Start of Combat goes first:** no Blizzard text found. Searches covered Blizzard news, patch notes and US/EU forum threads with no staff replies. — research pass of 2026-12-19, see Gaps
- **Damage to heroes:**
  - [OFFICIAL] The base damage is set by the winner's Tavern Tier. — [Introducing Hearthstone Battlegrounds](https://news.blizzard.com/en-us/hearthstone/23156373)
  - [SECONDARY] The full formula is Tier plus the tiers of surviving minions. No damage when both boards die. — [wiki.gg Combat](https://hearthstone.wiki.gg/wiki/Battlegrounds/Combat)
  - [OFFICIAL, 19 Nov 2024] The Solo damage cap starts at 5, rises to 10 on turn 4 and 15 on turn 8, and is removed in the Top 4. Duos was deliberately left out. — [Announcing Battlegrounds Season 9](https://hearthstone.blizzard.com/en-us/news/24159389)
  - [LOG] Solo logs show GameEntity `BACON_COMBAT_DAMAGE_CAP` going 5 → 10 → 15, then, where a Game got that far, `BACON_COMBAT_DAMAGE_CAP_ENABLED=0`. The Duos log starts at 15 and is later disabled. So the cap needs no rule code: read it.
  - [UNVERIFIED] My log check of Tier + surviving tiers matched 54 of 92 Solo hero attacks. The mismatches I inspected undercounted survivors, which points at my bookkeeping rather than the formula.
- **Duos** [OFFICIAL]:
  - Combat is sequential. One teammate's warband fights first. If it loses, the partner's warband finishes the fight. If it wins outright, the partner's warband adds its damage. Each team shares one life total. — [Introducing Battlegrounds Duos! (4 Nov 2023)](https://hearthstone.blizzard.com/news/24008691)
  - The first fighter no longer always swaps each turn, and the scoreboard shows the order. — [30.0 Patch Notes (15 Jul 2024)](https://hearthstone.blizzard.com/en-us/news/24115553/30-0-patch-notes)
  - [SECONDARY] There is a 75% swap chance, and no one goes first more than 3 times in a row. — [wiki.gg Battlegrounds Duos](https://hearthstone.wiki.gg/wiki/Battlegrounds/Battlegrounds_Duos)
- **Health and armor** [OFFICIAL, not spot-checked]: heroes start at 30 Health, with per-hero armor. — [25.6 Patch Notes (14 Mar 2023)](https://hearthstone.blizzard.com/en-us/news/23921496/25-6-patch-notes). [LOG] The opponent's combat hero carries `HEALTH`, `ARMOR` and `PLAYER_TECH_LEVEL`.

### Inferences
- **Where rules must come from.** The unofficial rules can only be settled empirically. Every Combat in the log is a labelled example, because GameState carries the whole fight (§4). A home-grown engine should be built test-first against real Combats, as cinder's `sim-audit` and Tavern Ledger's accuracy page do.
- **What not to simulate.** The damage cap, armor, health and tiers are read from the log, never derived.

### Gaps
- No Blizzard source exists for: first attacker, Deathrattle and Avenge order, simultaneous deaths, failed summons, Stealth in combat, whether Rally fires before or after damage, or Duos damage arithmetic.
- I read the 37.2 "early look" article, not the full 37.2 and 37.2.2 patch notes.

## 4. Inputs available at Combat start

### Takeaway
**The log is richer than a simulator needs.**

GameState gets the opponent's full board, about **1 s after Combat starts**:
- card ids, ATK and HEALTH, position, golden flag, keyword tags;
- counters, and thousands of enchantments;
- the opponent's hero (Health, Armor, Tier) and Hero Power with its counter;
- quest rewards, secrets and Deity entities;
- the damage cap on GameEntity.

The same timestamp then carries **every attack of the Combat and its result**, a median 32 s before the client finishes showing it.

What is missing:
- the opponent's hand, which some cards read;
- anomalies, which are not in this season;
- any machine-readable card effect.

`cards.json` gives keywords (`mechanics`) and the English text only. About **95–99 of 279** current pool minions need hand-written combat code, and **16 of 125** Hero Powers.

### Cited Findings
**Real logs, GameState lines from `BACON_IN_COMBAT_PHASE=1` to the first `BLOCK_START BlockType=ATTACK`, 130 Combats** [LOG]:
- **Minions:** 696 minions are created in PLAY with a known card id: 4.7 per Combat in Solo (the opponent's board), 7.7 in Duos (more than one board).
  - They are controlled by Bob's dummy player, not the opponent's own Player.
  - Each carries `ATK`, `HEALTH`, `ZONE_POSITION`, `TECH_LEVEL` and `CARDRACE`/`BACON_SUBSET_*`, plus `PREMIUM` when Golden.
  - Keyword tags seen: `TAUNT` (50), `DIVINE_SHIELD` (32), `REBORN` (34), `WINDFURY` (17), `VENOMOUS` (4), `KEYWORD_RESILIENT` (2), `MAGNETIC` (7).
  - Trigger tags seen: `DEATHRATTLE` (174), `BACON_RALLY` (47), `AVENGE` (18), `START_OF_COMBAT` (9).
  - Counters: `TAG_SCRIPT_DATA_NUM_1/2/3` on 338, 201 and 45 minions.
- **Enchantments:** 5,790 entities. Most are created hidden, then revealed by `SHOW_ENTITY` with `ATTACHED`.
- **Hero and Hero Power:**
  - The opponent's hero: `HEALTH`, `ARMOR`, `PLAYER_TECH_LEVEL`, `HERO_POWER`.
  - Its Hero Power entity, with `TAG_SCRIPT_DATA_NUM_1` and similar counters.
- **Other entities:**
  - 5 `BATTLEGROUND_QUEST_REWARD` and 1 `BATTLEGROUND_TRINKET`.
  - 8 `TB_Bacon_Secrets_*` secrets with a **visible card id**.
  - 107 `BG_OldGod` "Secret Deity" spells.
- **Hidden entities:** about 680 SETASIDE entities are never revealed before the first ATTACK. **No opponent entity is created in the HAND zone**, so the opponent's hand is not available.
- **Counters on Player entities:** Blood Gem values are tags on the Player entities (`BACON_BLOODGEMBUFFATKVALUE` / `...HEALTHVALUE`).
- **Game-wide tags:** the Deity is a `BACON_GLOBAL_OLD_GOD_DBID` tag, with one value per Game. No `BACON_GLOBAL_ANOMALY_DBID` appears in any log.

**Timing of a Combat in the log** [LOG, 119–120 Combats]:
- GameState's first ATTACK comes a median of 1.07 s after `BACON_IN_COMBAT_PHASE=1` (range 0.23–6.5 s).
- Every ATTACK block of a Combat carries the same timestamp, so the whole fight arrives at once.
- PowerTaskList's `BACON_IN_COMBAT_PHASE=0` comes a median of 34 s after Combat start, and a median of 32.5 s after the last GameState ATTACK (range 7.7–83 s).
- This extends `docs/power-log.md`, which says GameState ends the phase about a second in.

**Our own side** [LOG]:
- Our board is our existing entities, already tracked through the recruit phase; only the opponent's board is created at Combat start.
- Our hero, Hero Power, quest reward and Blood Gem values are tags we have seen all game.
- The `TB_BaconShop_8P_PlayerE` trigger blocks and Start of Combat blocks run before the first ATTACK, as `docs/power-log.md` already records.

**Duos** [LOG]:
- 7.7 minions are created per Combat before the first ATTACK, against 4.7 in Solo. So in at least some Combats more than one board arrives before the first attack.
- [UNVERIFIED] Which boards, and when the second warband appears.
- Bob's Buddy handles this by waiting for teammates or showing a partial result (§2).

**cards.json, build 258741** [DATA]:
- **Pool size:** 279 pool minions (28 Duos-exclusive), 80 pool spells, 125 `battlegroundsHero` heroes.
- **Keys used:** `mechanics`, `referencedTags`, `text`, `techLevel`, `races`, `battlegroundsPremiumDbfId`.
- **No structured effects:** no key describes an effect.
- **`mechanics` on pool minions:** `TRIGGER_VISUAL` 100, `DEATHRATTLE` 51, `BATTLECRY` 48, `END_OF_TURN_TRIGGER` 25, `BACON_RALLY` 19, `TAUNT` 15, `BACON_MISSION` 13, `START_OF_COMBAT` 11, `AURA` 11, `DIVINE_SHIELD` 11, `MAGNETIC` 7, `REBORN` 5, `AVENGE` 5, `WINDFURY` 4, `KEYWORD_RESILIENT` 3, `VENOMOUS` 2, `STEALTH` 1.
- **Text versus flags:** the text mentions Deathrattle on 55 cards (flag on 51), Rally on 20 (flag on 19) and Start of Combat on 12 (flag on 11).

**How many pool minions need combat code** [DATA, plus cinder's table]:
- **Source of the count:** cinder's hand-reviewed table `combat_relevance.tsv`, joined to the cached cards.json. Its classifier is conservative: when unsure, it marks a card as combat-relevant. — [combat_relevance.tsv](https://github.com/megusto0/cinder-hs/blob/main/bg-sim-core/data/combat_relevance.tsv), [tools/combat_relevance.py](https://github.com/megusto0/cinder-hs/blob/main/tools/combat_relevance.py)
- **The count:** 99 of 279 pool minions can change a fight: 88 "combat" and 11 "start_of_combat".
  - 4 of those are keyword-only (Risen Rider, Crackling Cyclone, Deadly Spore, plus Faceless Necromancer's Reborn), handled by generic code.
  - So **about 95** need per-card code.
  - By Tier: 1: 9, 2: 8, 3: 18, 4: 22, 5: 20, 6: 14, 7: 8.
  - 5 are Duos-exclusive. **17 are Season 15 (`BG37_*`/`BGFYM_*`) cards.**
- **Check against my own heuristic:** a cruder text match flagged 159 as combat or mixed, so 95–159 is the honest range and about 95–99 the best estimate.
- **How useful the flags are:** 94 of the 99 carry a combat-ish flag (`DEATHRATTLE`, `AVENGE`, `START_OF_COMBAT`, `BACON_RALLY`, `AURA` or `TRIGGER_VISUAL`). But 87 of the 180 non-combat minions carry one too, for example a Deathrattle that only gets a card. The flags are a prefilter; deciding needs the text.
- **Beyond minions,** by the same table:
  - Hero Powers of the 125 heroes: 16 (10 combat, 6 Start of Combat);
  - quest rewards: 14 of 73;
  - anomalies: 7 of 112 (none active this season);
  - trinkets: 121 of 420 (rotated out);
  - `BATTLEGROUND_SPELL` cards: 30 of 229;
  - the 3 Deities: Y'Shaarj, C'Thun, N'Zoth.
- **Golden cards:** Golden versions come from `battlegroundsPremiumDbfId`. Their text mostly doubles numbers, so one implementation with a multiplier serves both.

### Inferences
- **Take the snapshot at the first ATTACK.** Start of Combat effects (Hero Powers, minions, quest rewards, Deities waiting to wake) have then resolved and are visible as tags and enchantments. That removes the whole Start of Combat ordering problem from the engine, which is cinder's choice. The cost: odds appear about 1 s later than at Combat start, which is nothing against the 30 s animation.
- **The real result is a test oracle.** Since the log carries every attack and the result, each Combat in a saved log is a regression test. Predicted odds versus the actual outcome measures calibration, as Tavern Ledger's accuracy page and cinder's `sim-audit` do.
- **What the tracker's state would need.** The `Minion` record today holds only card id, ATK, Health and Golden (`src/BgTracker.Core/Game.cs`). A simulator also needs:
  - board position, keyword tags, script-data counters and attached enchantments, for both boards;
  - hero Health, Armor and Tier;
  - the Hero Power and its counters;
  - quest rewards, Deity state and Blood Gem values;
  - the damage cap.

### Gaps
- I did not check how Firestone and HDT obtain the opponent's hand (both take one as input), or whether our logs ever reveal it. Cards such as Diremuck Forager summon from it.
- I did not verify the per-Combat board sequence in Duos (§3 rules, and which boards are in the log when).
- The `TAG_SCRIPT_DATA_NUM_*` meanings are per card. Each needs looking up, for example in the other simulators' code, which can be read but not copied.

## 5. Policy: what Blizzard allows for combat odds

### Takeaway
I found **no Blizzard statement about combat simulators or odds**, and neither did the earlier research.

- **The tournament rule:** the closest official text is Blizzard's tournament handbook. A deck tracker may provide only "information to the player that could otherwise be obtained" from the unaugmented game interface (Handbook §5.10(b)(iv)). That is a tournament rule, but it is the most precise official wording.
- **The EULA:** it forbids, on paper, unauthorized software that reads or "mines" game information. Trackers live in tolerated territory, not licensed territory.
- **"Only after Combat starts":** this is HearthSim's own design for Bob's Buddy, not a published Blizzard rule. Results come when no gameplay decision is left.

### Cited Findings
- **[OFFICIAL] Tournament handbook.** Hearthstone Tournament Player Handbook v2.5, §5.10(b): players may use deck tracking software only if, among other conditions, it shows only information obtainable through the unaugmented client. The text was extracted locally from the PDF; the start of the clause and the words "game interface" were verified. — [Handbook v2.5 PDF](https://assets.blz-contentstack.com/v3/assets/bltc965041283bac56c/blt7180e70eed2edb7c/5f88cab321bd3d0cf67e06d6/Hearthstone_Tournament_Player_Handbook_v2.5.pdf)
- **[OFFICIAL] EULA.** The EULA (last revised 21 March 2024), §1.C.vi, prohibits any unauthorized process or software that intercepts, collects, reads or mines Platform information. §1.C.ii defines cheats as methods not expressly authorized. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[PROJECT, 24 Apr 2020] Bob's Buddy's rule.** Bob's Buddy gives results only after combat has begun, when the player can no longer make gameplay decisions. The article does not attribute this to Blizzard. It mentions Blizzard only as the recipient of bug reports. — [HSReplay](https://articles.hsreplay.net/2020/04/24/introducing-bobs-buddy/)
- **[PROJECT] HDT's code.** HDT starts the simulation only on the combat tags (§2). During the next recruit phase it shows the *previous* Combat's result (`Shopping` state). — [BobsBuddyState.cs](https://github.com/beexped7valorant-cmd/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/BobsBuddy/BobsBuddyState.cs)
- **No Blizzard statement found.** Searches covered:
  - Blizzard news and patch notes ("Bob's Buddy", "simulator", "combat odds");
  - US and EU forum staff posts;
  - general web searches.
  
  Earlier research (`research_notes/Tracker personale Hearthstone Battlegrounds/regole_blizzard.md` §3) found none either.

### Inferences
- **Safe design for this tracker,** matching GLOSSARY's definition of Combat odds:
  1. Compute only once the Combat has started, from the snapshot at the first ATTACK.
  2. Never display or animate the logged real result before the client shows it. The log has it about 30 s early (§4). Showing it would be information the unaugmented client does not give at that moment.
  3. Don't feed the simulator information the UI hides, such as the card identities of opponent secrets, which the log reveals (§4).

  Bob's Buddy does use secrets and the opponent's hand. Its precedent stops at showing odds after Combat starts; it does not cover revealing hidden cards.
- **Previous Combat's odds during recruit.** Showing them, as HDT does, reveals nothing new.

### Gaps
- I did not retrieve Handbook v2.6, which HearthSim cites in 2026. §5.10 is assumed unchanged.
- I found no dated Blizzard request to any tracker about BG features. That remains open, as in the earlier note.

## 6. Options for getting Combat odds into this tracker

### Takeaway
Pick **Option A**: run cinder's simulator as a separate, user-installed process, fed from the log.
- It has the best accuracy per hour of work and zero per-patch card work on our side.
- This repo can keep any licence.

Keep **Option B**, relicensing to GPL and embedding or porting cinder, as the fallback if cinder's CLI changes or the project stalls.

Options C (own engine) and D (port Firestone's MIT snapshot) cost the most, now and at every patch.

### The options
The effort and accuracy figures are inferences from the sizes and counts above, not measurements.

| | A. cinder as a separate process | B. Relicense GPL-3.0-or-later; embed or port cinder `bg-sim-core` | C. Own C# engine, written from rules, text and logs | D. Port Firestone ≤ 1.1.759 (MIT) to C#, then update |
|---|---|---|---|---|
| **How** | Launch cinder's CLI (e.g. `verify-combat <Power.log>`, or `simulate <scenario.json>` with its JSON scenario) and read JSON from stdout. The user installs or builds cinder | (a) Small Rust `cdylib` wrapper plus P/Invoke, or (b) translate about 1.0 MB of Rust to C# | Snapshot at the first ATTACK (§4); Monte Carlo with 10,000 runs on a background thread; per-card effects for about 95 pool minions, 16 Hero Powers, Deities and quest rewards | Translate the TypeScript in the source maps (920 JS files, 828 card files), then add Season 15 and 37.2.x changes |
| **Effort** | Low to medium: about 1–2 weeks. Process wrapper, overlay panel, picking the right Combat. Core needs no new board model if cinder reads the log itself | (a) Medium: 2–3 weeks plus a Rust toolchain in the build. (b) Very high: months | Very high: about 2–4 months to reach decent coverage, plus a log-driven test harness | Very high: 2–3 months to port, plus at least about 20 Season 15 cards |
| **Accuracy** | cinder's own: Season 15 work on 16 Dec 2026; benchmarked against HDT. No published hit rate found | Same as cinder at the time of the port or pin | Low at first, rising with tests. Easy to measure against logged results | Firestone-grade for pre-Season-15 cards, degraded for new ones |
| **Per-patch cost** | None for cards. Update cinder when it releases; risk of CLI or JSON format changes; single maintainer, beta | (a) Bump the pinned crate. (b) Re-port upstream diffs every patch | Highest: every new or changed combat card (17 pool minions in Season 15 alone), plus Hero Powers and Deities | High, and upstream is closed now, so every patch is ours |
| **Licence fit** | Good: separate programs over command-line arguments and stdout. Repo licence unchanged. Don't vendor cinder's code | Repo must become GPL-3.0-or-later. Possible, since it is unlicensed and only vendors MIT | Clean. Others' code read for ideas only | MIT grant only in `package.json`, no LICENSE text; ask the author first |
| **Other risks** | The user must run a third-party binary. `verify-combat`'s exact behaviour (which Combat, live use) is unverified. Needs the live log or a trimmed copy | FFI marshalling of cinder's internal structs is the "intimate data" case. Fine once the repo is GPL | Must rediscover undocumented rules (§3) | The author's change of licence suggests he may object |

TavernGym (MIT, Rust) is an alternative engine for B or C. Its licence is the friendliest. But it simulates whole games at 37.0.2, and nothing shows it can load an arbitrary board taken from the log ([CONTENT.md](https://github.com/MCG-NJU/AutoTavern/blob/main/docs/CONTENT.md)). Treat it as a reference until checked.

### Why A
- **It fits the goal.** The goal is HDT parity for a personal tool, and per-patch upkeep of about 95+ card effects is the dominant cost of every engine. A hands that cost to an active project that already tracks Season 15 (cinder release of 16 Dec).
- **It is honest about failure.** cinder's per-card support status (`Implemented` / `Partial` / `Missing`) matches the Bob's Buddy-style "no odds rather than wrong odds" that suits this tracker (§2).
- **It costs the least to try.** It needs no relicensing and the smallest change to Core.
- **It is easy to verify.** Since every logged Combat carries its result (§4), its accuracy on the user's own games can be checked before trusting it.

If cinder disappears, B(a) keeps the same engine under a GPL relicence, and the log-driven test harness from A carries over to C.

### Gaps
- I did not test any cinder command. Whether `verify-combat` can follow a live log, or needs a per-Combat excerpt, is [UNVERIFIED].
- I did not estimate the work to build cinder's `cards.bin` (`compile-cards` / `sync-cards`) per patch.

## Open questions
1. Is relicensing this repo GPL-3.0-or-later acceptable to the owner? That decides whether B is available.
2. Is the user willing to install and run cinder, a third-party Rust binary, beside the tracker?
3. Does cinder's CLI support a live, per-Combat call (or a stdin scenario built from our log snapshot) with stable JSON? This needs a hands-on test.
4. In Duos, which boards are in GameState before the first ATTACK, and when does the second warband appear?
5. Should odds use the opponent's hidden secrets and hand? Bob's Buddy does; the handbook criterion says no. This needs the owner's decision.
6. Would Zero to Heroes confirm the MIT grant on `@firestone-hs/simulate-bgs-battle` ≤ 1.1.759? Only matters for Option D.
