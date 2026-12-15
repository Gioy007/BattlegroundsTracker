# Open-source ecosystem for a personal Hearthstone Battlegrounds tracker (Windows): trackers, libraries, card data, simulators, stats (state as of 15 Dec 2026)

Method note: repository metadata (language, licence detected by GitHub, last push, archived flag, stars) was read live from the GitHub REST API on 2026-12-15 (`api.github.com/repos/...`, `api.github.com/orgs/HearthSim/repos`, `api.github.com/orgs/Zero-to-Heroes/repos`, plus repository searches). npm metadata was read from `registry.npmjs.org`. READMEs and LICENSE files were read from `raw.githubusercontent.com`. "Last push" is the GitHub `pushed_at` date. No code was run. Licence "none/null" means GitHub detected no licence file. Without a licence file the code is all rights reserved by default.

## 1. Existing trackers and their architecture (HDT, HSTracker, Firestone, HSReplay, BG-specific tools). Which are open source, and can their code be reused?

### Takeaway
None of the three big trackers is reusable open source in December 2026. The HDT and HSTracker GitHub repos now contain only a README ("Copyright © HearthSim. All Rights Reserved."). HDT ended plugin support on 30 Nov 2026. Firestone's source is public but has no licence, and its simulator package is "All rights reserved". The only reusable full BG trackers are small 2026 community projects under copyleft licences: cinder-hs (Rust, GPL-3.0) and Tavern Ledger (Rust, AGPL-3.0). There is also a long tail of MIT-licensed hobby overlays.

### Cited Findings
**Hearthstone Deck Tracker (HDT): HearthSim, C#/.NET Framework WPF, Windows**
- The repo `HearthSim/Hearthstone-Deck-Tracker` is still public and not archived (4,935 stars, last push 2026-12-01). GitHub reports language `null` and licence `null`. Its root holds only `.github`, `README.md` and `docs/` (two PNGs), so the source code is no longer in the repo — [GitHub API repo](https://api.github.com/repos/HearthSim/Hearthstone-Deck-Tracker), [repo contents](https://github.com/HearthSim/Hearthstone-Deck-Tracker)
- The current README asks for Windows 10+ and .NET Framework 4.7+. Its "License" section reads: "Copyright © HearthSim. All Rights Reserved." — [HDT README](https://raw.githubusercontent.com/HearthSim/Hearthstone-Deck-Tracker/HEAD/README.md)
- That same "All Rights Reserved" licence text was already in the README when the source was public. It appears in the jsDelivr copy of the master README and in the README of the source fork `hyc3z/Hearthstone-Deck-Tracker-auto`, which has no LICENSE file. So even the historically public HDT code was source-available, not open source — [jsDelivr README snapshot](https://cdn.jsdelivr.net/gh/hearthsim/hearthstone-deck-tracker@master/README.md), [hyc3z fork](https://github.com/hyc3z/Hearthstone-Deck-Tracker-auto). The aggregator awesome.ecosyste.ms instead lists HDT as "Code: AGPL-3". I could not verify this, and it contradicts the README — [ecosyste.ms](https://awesome.ecosyste.ms/projects/github.com/hearthsim/hearthstone-deck-tracker)
- Build and release artefacts live in other repos: `HearthSim/HDT-Releases` (last push 2026-12-14), `HDT-dev-builds` (2026-12-11), and `HDT-Velopack-Releases` (archived 2026-12-03). HDT auto-updates via Velopack — [HearthSim org repo list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100), [HDT-Plugin-Loader README](https://github.com/numbereleven-a/HDT-Plugin-Loader)
- Architecture: HDT reads Hearthstone's log files and also reads game memory through **HearthMirror**. A BG-only fork describes itself as reading "Hearthstone's log (and HearthMirror game state)" and bundling `lib/BobsBuddy.dll` as a binary — [hyc3z/Battlegrounds-Tracker README](https://github.com/hyc3z/Battlegrounds-Tracker). `HearthSim/HearthMirror` returns 404 on the GitHub API, so it is private — [GitHub API](https://api.github.com/repos/HearthSim/HearthMirror)
- HDT "began as open-source software built by players" and describes itself as a "Passive Tool" that only observes the game — [HearthSim help: Why does HDT no longer support plugins?](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins)
- HDT stopped working on 32-bit Windows when Hearthstone dropped 32-bit support on 30 June 2026 — [HearthSim help article](https://help.hearthsim.net/en/articles/15648097-what-does-hearthstone-ending-support-for-32-bit-devices-mean-for-hearthstone-deck-tracker)

**HSTracker: HearthSim, Swift, macOS only**
- `HearthSim/HSTracker` now holds only `README.md` and `.github`: language null, licence null, 0 stars, last push 2026-10-27. It requires macOS 12+, and binaries ship from `HSTracker-Releases` (last push 2026-12-11) — [HSTracker README](https://github.com/HearthSim/HSTracker), [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- Old forks keep the earlier MIT licence ("Copyright (c) 2015 Benjamin Michotte"), so that historical Swift code is MIT-reusable. It is outdated and irrelevant on Windows — [anglol/HSTracker fork](https://github.com/anglol/HSTracker)

**Firestone: Zero to Heroes (Sébastien Tromp), TypeScript/Angular, Overwolf plus a standalone Electron build**
- `Zero-to-Heroes/firestone` is TypeScript, 174 stars, last push 2026-11-16, and **no licence file**: licence null, and the root has no LICENSE — [GitHub API](https://api.github.com/repos/Zero-to-Heroes/firestone), [repo](https://github.com/Zero-to-Heroes/firestone)
- It is an Nx monorepo. `apps/` holds `legacy` (the Overwolf app), `electron-app` and `electron-frontend` (standalone), `web`, `mobile`, `twitch-extension` and `coliseum` (replay viewer). `libs/` holds `battlegrounds/{core,common,services,data-access,simulator}`, `game-state` (event parsers such as `bgs-battle-result-parser.ts` and `bgs-battle-simulation-parser.ts`) and `memory` (memory reading via "mind-vision"; `libs/electron-edge-libs/mind-vision-edge.js`, `bgs-match-memory-info.service.ts`) — [Firestone repo tree](https://github.com/Zero-to-Heroes/firestone)
- Simulation runs in a worker (`bgs-battle-sim-worker`, `bgs-battle-simulation-worker.service.ts`) and calls the npm package `@firestone-hs/simulate-bgs-battle` — [firestone package.json](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/package.json)
- To build for development you need Node 18 and the official Firestone installed from the Overwolf store. You then load `dist/apps/legacy` as an unpacked Overwolf extension — [CONTRIBUTING.md](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/CONTRIBUTING.md)
- "Firestone Standalone (a version of Firestone that doesn't require you to install Overwolf) is in closed beta", distributed via its Discord — [Firestone wiki: Standalone closed beta](https://github.com/Zero-to-Heroes/firestone/wiki/How-to-get-the-Firestone-Standalone-closed-beta)
- Firestone's Terms of Service forbid copying, modifying or scraping the Service without written permission. They also list "Untapped.gg" among the trademarks used with the Service — [tos.md](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/tos.md)
- Zero-to-Heroes also publishes C# helpers. `unity-spy-.net4.5` (MIT, last push 2026-12-02) is the Unity memory reader. `hs-game-converter-csharp-port` (MIT, last push 2026-03-25) is a "Power.log parser in C#". There are also several BepInEx mods, which modify the client — [Zero-to-Heroes org list](https://api.github.com/orgs/Zero-to-Heroes/repos?sort=pushed&per_page=100)

**HSReplay.net / HearthSim**
- HSReplay.net pages are branded "HSReplay.net developed by Untapped.gg", with a HearthSim, LLC copyright footer — [hsreplay.net/battlegrounds](https://hsreplay.net/battlegrounds/). The HearthSim org has a repo `untapped-dev-proxy`: "A small helper to proxy the Untapped.gg APIs for local development" (last push 2026-10-07) — [HearthSim/untapped-dev-proxy](https://github.com/HearthSim/untapped-dev-proxy)
- The HSReplay.net backend is not public: `HearthSim/HSReplay.net` returns 404 — [GitHub API](https://api.github.com/repos/HearthSim/HSReplay.net)

**BG-specific community trackers and overlays (2026)**
- **cinder-hs** (`megusto0/cinder-hs`): Rust, **GPL-3.0-or-later**, last push 2026-12-13, v0.1.0-beta.1. It is a Windows BG tracker, overlay and combat simulator that "reads Hearthstone's built-in game log only. Never reads or touches game memory". Claims: ~37 ms startup, ~230 MB RAM, simulation median 3.8 ms, plus a best-order finder and tech tester. It is split into crates: `bg-log-watcher`, `bg-state-engine`, `bg-card-db`, `bg-sim-core`, `bg-storage`, `bg-overlay-ui`, `bg-plugin-host`, `bg-bench` and `bg-cli` — [cinder-hs](https://github.com/megusto0/cinder-hs)
- **Tavern Ledger** (`KBroneZ/tavern-ledger`): Rust desktop app plus a website, **AGPL-3.0-only**, last push 2026-12-15, v0.2.7 beta, also on the Microsoft Store. It reads the log only and covers Solo and Duos. It offers game recaps, combat replays from the log, stats, an overlay with the last board per opponent, combat odds from its own simulator, and a public simulator accuracy page — [tavern-ledger README](https://github.com/KBroneZ/tavern-ledger), [accuracy page](https://tavernledger.net/accuracy/)
- Other 2026 open projects (small, 0–4 stars):
  - `AlexanderKempes/openbg`: Rust, MIT, "ultra-light BG overlay for Windows", last push 2026-09-03
  - `Oliviu-nbx/open-battlegrounds-overlay`: Python, MIT, macOS and Windows, 2026-10-06
  - `ElGrandeNono/bg-tracker`: TypeScript, licence NOASSERTION, Power.log overlay, pool and simulator, 2026-10-22
  - `Zulut30/Hearthpulse-Companion`: C#, NOASSERTION, Windows/macOS/Linux, 2026-12-10
  - `atilyucesoy/penguinstone`: Rust/GTK4, MIT, Linux, 2026-12-15
  - `GreyGoose01/Hearthwatch`: Python, MIT, Linux, 2026-11-04
  - `Dimus99/hsbg-overlay`: Python, MIT, macOS, 2026-12-02
  - `WSED0412/bg_advisor_web`: JS, MIT, post-game review in the browser, 2026-12-12
  - `beeblebrox/battlestream`: Go, BG stat tracker backend (gRPC/REST/WebSocket), 2026-06-11

  Source: [GitHub search "hearthstone battlegrounds tracker"](https://api.github.com/search/repositories?q=hearthstone+battlegrounds+tracker&sort=updated&per_page=40) and [search "hearthstone power.log"](https://api.github.com/search/repositories?q=hearthstone+power.log&sort=updated&per_page=40)
- Closed or binary-only BG trackers seen in 2026: BattleBytes Deck Tracker (`akivasolutions/battlebytes-releases`, releases only) and BenTracker (`spoonofjustice/BenTracker-releases`, "displays combat replays and stats") — [same search](https://api.github.com/search/repositories?q=hearthstone+battlegrounds+tracker&sort=updated&per_page=40)
- **bgknowhow** (`O-Nemet/bgknowhow`) was a BG knowledge site that ran for about 2.5 years. It was **discontinued at the end of Season 10 (July 2025)**. The source is on GitHub with licence "Unknown", and a demo remains with data frozen at BG patch 31.6.2 — [O-Nemet/bgknowhow](https://github.com/O-Nemet/bgknowhow)
- `HearthSim/Arcane-Tracker` (Android, Kotlin) was archived in 2021 — [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)

### Inferences
- **Reuse:** you cannot legally copy code from HDT (all rights reserved, source removed), from current HSTracker, or from Firestone (no licence, ToS forbids it). Reading Firestone's public code to understand log semantics, such as which tags and events mark combat start, is practical. Copying it is not.
- **Copyleft trade-off:** cinder-hs (GPL-3.0) and Tavern Ledger (AGPL-3.0) are the closest working references for a log-only Windows BG tracker with a simulator. Reusing their crates forces your project under GPL or AGPL. For a personal, non-distributed tool that is usually acceptable. Both are very young (betas, 2–4 stars, single maintainers), so expect churn.
- **Log-only vs memory reading:** cinder and Tavern Ledger are log-only and derive almost all BG state from Power.log. HDT (HearthMirror) and Firestone (mind-vision) also read memory, mostly for data the log lacks, such as lobby MMR and some UI state. A personal tracker can stay log-only. Lobby MMR can come from the official leaderboard endpoint instead (see section 5).
- **Ownership:** HSReplay is branded "developed by Untapped.gg", and Untapped.gg appears in Firestone's ToS trademark list. This suggests both major trackers' backends are now tied to Untapped.gg. I found no announcement confirming the corporate relationship.

### Gaps
- I could not find the exact date or announcement of HDT's and HSTracker's source code being removed from GitHub. The commit history page showed no commits, and the GitHub API rate limit was hit before I could query commits.
- HSGuru (d0nkey) and other web companions such as HSReplay's BG pages were not researched in depth. `hsreplay.net/battlegrounds/overlay/` returned HTTP 403 to automated fetching.
- I did not verify which data cinder-hs and Tavern Ledger cannot obtain without memory reading. Tavern Ledger says each value is labelled as "from the log, inferred, entered by you or unknown".

## 2. Reusable libraries: HearthDb, python-hearthstone/hslog, deckstrings, JS/TS/Rust Power.log parsers, HDT plugin API

### Takeaway
The healthy, permissively licensed (MIT/ISC) building blocks are all HearthSim data and parsing libraries, all updated in late 2026:
- HearthDb (C#, card DB)
- python-hearthstone (enums, CardDefs, DBF, deckstrings)
- python-hslog (Power.log parser)
- hearthstonejson-client (TypeScript)
- deckstrings libraries

Zero-to-Heroes adds hs-game-converter-csharp-port (C# Power.log parser, MIT) and the reference-data npm package (MIT). The HDT plugin route is effectively closed: official plugin loading ended on 30 Nov 2026 and survives only through a community loader shim.

### Cited Findings
- **HearthDb** (`HearthSim/HearthDb`): C#, **MIT**, last push 2026-12-10, 81 stars.
  - `HearthDb.Cards` embeds `CardDefs.base.xml` from `api.hearthstonejson.com` at build time. It loads enUS and zhCN by default, and other locales via `Cards.LoadLocaleData(...)` from e.g. `https://api.hearthstonejson.com/v1/latest/CardDefs.deDE.xml`.
  - It also provides `HearthDb.CardIds` (generated constants), `HearthDb.Enums` (generated GameTag and related enums) and `HearthDb.Deckstrings.DeckSerializer`.

  Source: [HearthDb README](https://github.com/HearthSim/HearthDb)
- **python-hearthstone** (`HearthSim/python-hearthstone`, PyPI `hearthstone`): **MIT**, last push 2026-12-07, 279 stars. Contents: CardDefs.xml parser (`hearthstone.cardxml`), DbfXml parser, deckstrings, IntEnum enums. Requires lxml. CardDefs data comes from `hearthstone_data` or is downloaded at runtime — [python-hearthstone](https://github.com/HearthSim/python-hearthstone). The data package `python-hearthstone-data` was last pushed 2026-12-01 — [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- **python-hslog** (`HearthSim/python-hslog`, PyPI `hslog`): **MIT**, last push 2026-08-15, 87 stars.
  - It parses Power.log line by line with regexes into packets and builds a nestable "Packet Tree" from BLOCK_START/BLOCK_END.
  - The exporter system dispatches packets (`CreateGame`, `FullEntity`, `ShowEntity`, `TagChange`, `Choices`, ...) to handlers.
  - `EntityTreeExporter` replays every packet into a `hearthstone.entities.Game`. `FriendlyPlayerExporter` works out which player is the local one.

  Source: [python-hslog README](https://github.com/HearthSim/python-hslog)
- **python-hsreplay**: MIT, last push 2025-11-10. Creates and parses HSReplay XML. The `hsreplay-xml` spec is CC0 (last push 2020) — [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- **hearthstonejson-client** (TypeScript, **ISC**, npm v1.19.0, last push 2026-12-07): a HearthstoneJSON client for browsers and Node — [npm registry](https://registry.npmjs.org/hearthstonejson-client/latest), [repo](https://github.com/HearthSim/hearthstonejson-client)
- **Deckstrings**: npm `deckstrings` v3.1.2, **ISC**. `HearthSim/hearthstone-deckstrings` (JS, ISC) was last pushed 2024-04-02, so it is stable but quiet. The fork `@firestone-hs/deckstrings` is v2.2.9, ISC — [npm deckstrings](https://registry.npmjs.org/deckstrings/latest), [repo](https://github.com/HearthSim/hearthstone-deckstrings). Deck codes are mostly irrelevant for BG.
- **Zero-to-Heroes/hs-game-converter-csharp-port**: C#, **MIT**, last push 2026-03-25. A "Power.log parser in C#", ported from Zero-to-Heroes' `hs-game-converter` for their Overwolf replay app — [repo](https://github.com/Zero-to-Heroes/hs-game-converter-csharp-port)
- **@firestone-hs npm packages**:
  - `@firestone-hs/reference-data`: **MIT**, v3.0.226, modified 2026-12-04. Card/reference data and helpers; the data is also hosted at `static.zerotoheroes.com/hearthstone/jsoncards/` and `static.firestoneapp.com/data/cards/`.
  - `@firestone-hs/hs-replay-xml-parser`: MIT, v1.0.12.
  - `@firestone-hs/replay-parser`: v2.0.4, no licence field.

  Source: [npm reference-data](https://registry.npmjs.org/@firestone-hs/reference-data/latest), [hs-reference-data README](https://github.com/Zero-to-Heroes/hs-reference-data), [npm hs-replay-xml-parser](https://registry.npmjs.org/@firestone-hs/hs-replay-xml-parser/latest)
- **Rust:** I found no standalone Power.log parser crate from HearthSim or Zero-to-Heroes. The Rust options are crates inside apps: cinder-hs `bg-log-watcher` and `bg-state-engine` (GPL-3.0), and Tavern Ledger `crates/` (AGPL-3.0). Rust Linux overlays such as penguinstone (MIT) and `jmarlett93/battlegrounds-companion` (no licence) also exist — [cinder-hs](https://github.com/megusto0/cinder-hs), [tavern-ledger](https://github.com/KBroneZ/tavern-ledger), [GitHub search Rust](https://api.github.com/search/repositories?q=hearthstone+language:rust&sort=updated&per_page=30)
- **Other parsers:** `HearthSim/kotlin-hslog` was last pushed 2019-02, so it is stale — [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- **Other HearthSim assets:**
  - `hs-icons`: CC0, 2021
  - `Sunwell` (canvas card renderer): archived 2022, "no longer maintained"
  - `hs-card-tiles`: archived 2024
  - `UnityPack`: MIT, last push 2022
  - `proto-extractor`: 2024

  Source: [org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- **HDT plugin API (closed off):**
  - The HDT wiki says: "Hearthstone Deck Tracker stopped supporting plugins on November 30th, 2026." The plugin how-to and list were removed — [HDT wiki Creating-Plugins](https://github.com/HearthSim/Hearthstone-Deck-Tracker/wiki/Creating-Plugins)
  - HearthSim's reasons: some plugins were "Active Tools" that modify game files or hook into the game, and the team could not review every plugin.
  - HDT now builds in the most-used plugin features: Pack Tracking, Squelch, Tavern Tier and most-used Minion Type of lobby players, BG Rating (MMR) of lobby players from official leaderboards, a BG APM indicator, and Streamer Decks.

    Source: [HearthSim help](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins)
- The surviving API reference lists `GameEvents` hooks such as `OnPlayerDraw`, `OnPlayerPlay`, `OnPlayerMinionAttack`, `OnOpponentPlay` and `OnEntityWillTakeDamage` — [HDT wiki API Reference](https://github.com/HearthSim/Hearthstone-Deck-Tracker/wiki/API-Reference)
- **Community workaround:** `numbereleven-a/HDT-Plugin-Loader` is a portable launcher that "restores plugin support on HDT 1.61+". It restores `IPlugin`, `API.Core`, `API.GameEvents`, `PredamageInfo` and `ActionList` "via a runtime compatibility shim and cached assembly rewrite", and re-attaches after Velopack updates — [HDT-Plugin-Loader](https://github.com/numbereleven-a/HDT-Plugin-Loader), [HDT-Show-CardStats README](https://github.com/numbereleven-a/HDT-Show-CardStats)
- Many BG plugins (MIT unless noted) were still being updated in Dec 2026:
  - `IBM5100o/HDT_BGrank` (opponent MMR, 72 stars)
  - `RTantrumR/Tantrums-Battlegrounds-Toolkit` (GPL-3.0)
  - `lowerman/MMRadar_HDT_BG`
  - `numbereleven-a/HDT-OpponentMemory`
  - `numbereleven-a/HDT-HistoryCombatSimulation`
  - `kumatch/hdt-plugin-hsbg-kansousen` (one JSON log per BG game)

  Source: [GitHub search "hdt plugin battlegrounds"](https://api.github.com/search/repositories?q=hdt+plugin+battlegrounds&sort=updated&per_page=30)

### Inferences
- **"Just write an HDT plugin" is no longer a sound strategy.** It now depends on an unofficial loader that patches HDT assemblies, against HearthSim's stated intent, and any HDT update could break it. HDT plugin code examples are still useful as documentation of which game events matter in BG.
- **Language fit for a Windows tracker:**
  - C#/.NET: HearthDb (card DB, enums, CardIds) plus your own Power.log parser. hs-game-converter-csharp-port (MIT) is a starting point or reference.
  - TypeScript/Electron or Tauri: hearthstonejson-client plus `@firestone-hs/reference-data` (both permissive), with your own parser.
  - Python: python-hslog plus python-hearthstone give the most complete permissive parse-to-entity-tree pipeline. Python is weaker for a native overlay.
  - Rust: no permissive parser exists. Write one, or accept GPL/AGPL from cinder or Tavern Ledger.
- python-hslog's design (packet tree to entity-tree exporter) is the best-documented model to imitate in any language.

### Gaps
- I did not check whether python-hslog handles all current BG-specific log quirks, such as Duos and the separate combat "game" sub-entities, or how complete hs-game-converter-csharp-port is for BG.
- I found no maintained, permissively licensed JS/TS Power.log parser on npm. I did not exhaustively search npm (e.g. old packages like `hearthstone-log-watcher`).

## 3. Card data: HearthstoneJSON, the Blizzard Game Data API, CardDefs.xml/HearthDb; card art licensing

### Takeaway
HearthstoneJSON (api.hearthstonejson.com) is the de facto source. It was refreshed on 15 Dec 2026 for client 37.2.2, is free with no authentication, and exposes rich BG fields (`techLevel`, `isBattlegroundsPoolMinion`, `battlegroundsPremiumDbfId`, ...) plus BG-specific card renders. The raw XML (CardDefs.xml, CardDefs.Bacon.xml) is in HearthSim/hsdata. Blizzard's official API needs OAuth client credentials and supports `gameMode=battlegrounds`, but it is thinner and historically buggy for BG. All card text and art remain © Blizzard: the site's own content is CC0, but that does not cover the data.

### Cited Findings
- **HearthstoneJSON URL pattern:** `https://api.hearthstonejson.com/v1/latest/enUS/cards.json`, where `latest` can be replaced by a build number. `cards.json` holds every card, including heroes, hero powers and enchantments. `cards.collectible.json` holds only collectible cards — [HearthstoneJSON docs](https://hearthstonejson.com/docs/cards.html)
- **Licence:** "The site is licensed CC0", but "The JSON files contain data that is Copyright © Blizzard Entertainment - All Rights Reserved". The site is not affiliated with Blizzard — [HearthstoneJSON docs](https://hearthstonejson.com/docs/cards.html)
- **Live checks on 2026-12-15 (enUS cards.json):**
  - Size 10,035,095 bytes; `Last-Modified: Tue, 15 Dec 2026 20:41:18 GMT`; `cache-control: public, max-age=60, stale-while-revalidate=1800`.
  - 36,803 card objects.
  - 281 cards with `isBattlegroundsPoolMinion: true`. By `techLevel`: tier 1 = 23, 2 = 38, 3 = 51, 4 = 65, 5 = 58, 6 = 33, 7 = 13.
  - 81 with `isBattlegroundsPoolSpell`; 125 with `battlegroundsHero`.

  Source: [api.hearthstonejson.com cards.json](https://api.hearthstonejson.com/v1/latest/enUS/cards.json)
- **Keys present in the live file** (the docs page is outdated and lists none of the BG keys):
  - BG keys: `techLevel`, `isBattlegroundsPoolMinion`, `isBattlegroundsPoolSpell`, `isBattlegroundsBuddy`, `isBattlegroundsDarkGift`, `isBattlegroundsDuosExclusive`, `battlegroundsHero`, `battlegroundsPremiumDbfId` (golden version), `battlegroundsNormalDbfId`, `battlegroundsBuddyDbfId`, `battlegroundsSkinParentId`, `battlegroundsAssociatedRaces`, `battlegroundsRelatedCard`, `battlegroundsTimewarpCard`, `battlegroundsDarkmoonPrizeTurn`, `battlegroundsMysteryAttack/Health`
  - Other useful keys: `races` (multi-tribe), `race`, `heroPowerDbfId`, `mechanics`, `referencedTags`, `spellSchool`, `armor`

  Source: [cards.json](https://api.hearthstonejson.com/v1/latest/enUS/cards.json); [docs page](https://hearthstonejson.com/docs/cards.html)
- **Example entry:** `BG24_500` "Amber Guardian": `techLevel: 3`, `races: ["DRAGON"]`, `battlegroundsPremiumDbfId: 95010`, `mechanics: ["START_OF_COMBAT","TAUNT",...]`, `set: "BATTLEGROUNDS"` — [cards.json](https://api.hearthstonejson.com/v1/latest/enUS/cards.json)
- **Art endpoints:** all of these returned HTTP 200 for a BG card id (BG21_036), and a nonexistent id returned 404:
  - `https://art.hearthstonejson.com/v1/render/latest/enUS/256x/{id}.png` (full card render)
  - `https://art.hearthstonejson.com/v1/bgs/latest/enUS/256x/{id}.png` (BG-style render)
  - `https://art.hearthstonejson.com/v1/tiles/{id}.png` (deck-list tile)
  - `https://art.hearthstonejson.com/v1/orig/{id}.png` and `https://art.hearthstonejson.com/v1/256x/{id}.jpg` (portrait art)

  Only the `render` pattern is documented — [HearthstoneJSON docs](https://hearthstonejson.com/docs/cards.html), [art endpoint](https://art.hearthstonejson.com/v1/bgs/latest/enUS/256x/BG21_036.png)
- **hsdata** (`HearthSim/hsdata`): raw client extracts `CardDefs.xml`, **`CardDefs.Bacon.xml`** ("Bacon" is the internal codename for Battlegrounds), `RaceTagMap.xml`, `CardDefs.Lettuce.xml` (Mercenaries), `Strings/`. README version **37.2.2.260747**, last push 2026-12-15, no licence — [hsdata](https://github.com/HearthSim/hsdata)
- HearthDb embeds CardDefs at build time and can download locales from HearthstoneJSON at runtime — [HearthDb README](https://github.com/HearthSim/HearthDb)
- **Blizzard Hearthstone Game Data API:**
  - Hosts: `us.api.blizzard.com`, `eu.api.blizzard.com`, `apac.api.blizzard.com`.
  - Auth: OAuth 2.0 **client credentials**.
  - Endpoints: `GET /hearthstone/cards` and `/hearthstone/cards/{idOrSlug}`.
  - Parameters: `set`, `class`, `manaCost`, `attack`, `health`, `collectible`, `rarity`, `type`, `minionType`, `keyword`, `textFilter` (needs `locale`), **`gameMode` (enum `constructed` | `battlegrounds`)**, `page`, `pageSize` (max 500), `sort`, `order`, `locale`.

  This comes from a third-party OpenAPI reconstruction on apis.io; the official docs page is JS-rendered and could not be fetched — [apis.io OpenAPI spec](https://artifacts.apis.io/battle-net/openapi/battle-net-cards-api-openapi.yml), [official docs](https://community.developer.battle.net/documentation/hearthstone/game-data-apis)
- **Blizzard API BG reports (forums):**
  - A 2020 forum post says `tier=all` returns BG info, with the image under `cards.battlegrounds.image` rather than `cards.image`. Early BG data had missing minions and wrong images. "The APIs only contains data for live patches/expansions" — [Blizzard forum: Hearthstone API - Battlegrounds](https://us.forums.blizzard.com/en/blizzard/t/hearthstone-api-battlegrounds/2792)
  - Golden BG cards linked via `upgradeId` were reported missing — [Blizzard forum: API missing Hearthstone cards](https://us.forums.blizzard.com/en/blizzard/t/api-missing-hearthstone-cards/49877)
  - `/hearthstone/metadata?gameMode=battlegrounds` was reported to return inconsistent results — [Blizzard forum](https://us.forums.blizzard.com/en/blizzard/t/hearthstone-metadata-api-gives-inconsistent-results/49776)
- **Card art licensing:**
  - Blizzard's Legal FAQ lets fan sites use in-game screenshots if they "include all copyright, trademark and other notices as appropriate". Blizzard does not license to individuals for merchandise — [Blizzard Legal FAQ](https://blizzard.com/legal/28d5ebbf-c245-4408-8ba9-043dd5f056bf/faq-prawny)
  - Open trackers handle this with a notice. Tavern Ledger: "Card art © Blizzard Entertainment, from HearthstoneJSON". cinder: "card names, mechanics, and artwork are trademarks and/or copyrights of Blizzard" — [tavern-ledger](https://github.com/KBroneZ/tavern-ledger), [cinder-hs](https://github.com/megusto0/cinder-hs)

### Inferences
- **Recommended source:** HearthstoneJSON `cards.json`, filtered by `isBattlegroundsPoolMinion` / `isBattlegroundsPoolSpell` / `battlegroundsHero`, cached locally and refreshed on client build change. The client build appears in the Power.log / CreateGame data and in hsdata's version string.
- **Linking golden and normal:** use `battlegroundsPremiumDbfId` / `battlegroundsNormalDbfId`. Tribe filters need `races`, not `race`, because of dual-tribe minions.
- **Keep CardDefs.Bacon.xml as a fallback.** It exposes raw GameTags that the JSON may not flatten.
- **When to use the Blizzard API:** only if you want official localized BG card images or tier metadata. It adds OAuth and has had gaps, so it is not worth it for an MVP.
- **Art for a personal, non-distributed app:** loading HearthstoneJSON art at runtime with a Blizzard copyright notice matches what the open trackers do. Redistributing bundled art packs is riskier. This is not legal advice.

### Gaps
- I did not find official documentation of how quickly HearthstoneJSON updates after a patch. The empirical signal is the 15 Dec 2026 Last-Modified, matching hsdata's 37.2.2 push the same day.
- I could not read the official Blizzard docs page to confirm the BG-specific parameter (`tier`) and response object fields (`battlegrounds.tier`, `hero`, `upgradeId`, `imageGold`). Only forum anecdotes support them.
- I did not confirm how trinkets, anomalies and Dark Gifts are represented in HearthstoneJSON. No key containing "trinket" exists. `isBattlegroundsDarkGift` exists.

## 4. Combat simulators: BobsBuddy, the Firestone simulator, others; inputs, accuracy, maintenance burden

### Takeaway
The two production-grade simulators are both proprietary:
- HDT's Bob's Buddy: a closed .NET DLL.
- Firestone's `@firestone-hs/simulate-bgs-battle`: an npm package marked "All rights reserved", published continuously (last 14 Dec 2026).

Open alternatives are cinder-hs `bg-sim-core` (Rust, GPL-3.0), Tavern Ledger's simulator (Rust, AGPL-3.0, with a public accuracy page) and AutoTavern/TavernGym (Rust + Python, MIT; a full-game research simulator pinned to patch 37.0.2). Older hobby simulators (twanvl C++ 2020, battlegrounds-rs 2022) are abandoned. Keeping a simulator current is the single largest ongoing cost of a BG tracker.

### Cited Findings
- **Bob's Buddy (HDT):**
  - Takes "your and your opponent's board" and "simulates upwards of 10,000 combats", "in the blink of an eye".
  - Accuracy is described as "Extremely". Patches can ship "within hours of a new Hearthstone update", validated by "a test suite of thousands of tests", and the team monitors "hundreds of thousands of combat rounds happening each day".
  - For Akazamzarak's secrets it resimulates once a secret is revealed.

  Source: [HSReplay: Introducing Bob's Buddy (2020)](https://articles.hsreplay.net/2020/04/24/introducing-bobs-buddy/)
- Bob's Buddy ships as a binary `lib/BobsBuddy.dll` reused by an unofficial BG-only HDT fork, and `HearthSim/BobsBuddy` is 404 (private) — [hyc3z/Battlegrounds-Tracker](https://github.com/hyc3z/Battlegrounds-Tracker), [GitHub API](https://api.github.com/repos/HearthSim/BobsBuddy)
- **Firestone simulator:**
  - npm `@firestone-hs/simulate-bgs-battle`: latest **2.1.3**, licence **"All rights reserved"**, no repository field, created 2020-03-26, last modified **2026-12-14** — [npm registry](https://registry.npmjs.org/@firestone-hs/simulate-bgs-battle/latest), [npm package page](https://www.npmjs.com/package/@firestone-hs/simulate-bgs-battle)
  - Firestone's package.json pins `^1.1.682`, which suggests hundreds of releases — [firestone package.json](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/package.json)
  - `Zero-to-Heroes/bgs-simulator` returns 404 — [GitHub API](https://api.github.com/repos/Zero-to-Heroes/bgs-simulator)
  - Firestone runs it in a local worker and offers a premium "remote battle simulator" for slow machines. Features include battle odds, a positioning optimizer, board import/export codes and resimulating past battles — [Firestone wiki Premium features](https://github.com/Zero-to-Heroes/firestone/wiki/Premium-features), [Firestone features](https://github.com/Zero-to-Heroes/firestone/wiki/Firestone-features)
- **cinder-hs** `bg-sim-core`: Rust, GPL-3.0-or-later. 3.8 ms median per fight simulation, lethal odds, damage ranges, board editor, best-order finder, tech tester; benchmarked against HDT and Firestone Standalone — [cinder-hs](https://github.com/megusto0/cinder-hs)
- **Tavern Ledger simulator** (AGPL-3.0):
  - Gives an early estimate from boards before start of combat, then win/tie/lose "from the first attack", covering hero powers and trinkets. It runs in Solo and Duos and in the browser.
  - The accuracy page reports how often the most likely result matched reality, the share of combats it could not play, and "per game version, how many cards were proven on real combats".

  Source: [tavern-ledger](https://github.com/KBroneZ/tavern-ledger), [tavernledger.net/accuracy](https://tavernledger.net/accuracy/)
- **AutoTavern / TavernGym** (`MCG-NJU/AutoTavern`): Rust engine with Python bindings, **MIT**, 383 stars, last push 2026-11-04.
  - A "deterministic simulator for complete eight-player games" for client 37.0.2.256589, with seeded save and restore and the player-visible state.
  - Built for AI research, with the TavernBench benchmark; its paper is arXiv 2610.33845.
  - A fork updates it to patch 37.2: `PrentendYan/taverngym-37.2`, MIT, last push 2026-12-14.

  Source: [AutoTavern README](https://github.com/MCG-NJU/AutoTavern), [GitHub search Rust](https://api.github.com/search/repositories?q=hearthstone+language:rust&sort=updated&per_page=30)
- **Older or abandoned simulators:**
  - `twanvl/hearthstone-battlegrounds-simulator`: C++, MIT, 57 stars, last push 2020-01-22
  - `utilForever/battlegrounds-rs`: Rust, MIT, 2022-09
  - `XBagon/hsbgsim`: Rust, MIT, 2023-10
  - `yossielimelech/BGSimulator`: C#, 2020-01
  - `janvdvegt/Ghastcoiler`: Python, no licence, 2026-04
  - `Gallo13th/HSBRSIM`: Python, no licence, 2026-12
  - `debruijn/battlegrounds-simulator`: GPL-3.0, "Old project ... from before this idea was integrated" in trackers, 2024-06
  - Many 2020–2021 Python projects

  Source: [GitHub search "battlegrounds simulator"](https://api.github.com/search/repositories?q=battlegrounds+simulator&sort=updated&per_page=40)
- **Inputs:**
  - Firestone parses the battle from game events (`bgs-battle-simulation-parser.ts`) and passes it to the simulation service and worker — [Firestone repo tree](https://github.com/Zero-to-Heroes/firestone)
  - Tavern Ledger records "both boards at each combat" from the log and plays start of combat, hero powers and trinkets — [tavern-ledger](https://github.com/KBroneZ/tavern-ledger)

### Inferences
- **Two realistic paths for a personal project:**
  1. Adopt an open simulator: cinder `bg-sim-core` or Tavern Ledger's, accepting GPL/AGPL. TavernGym is MIT but lags a patch and is research-oriented, built for full games rather than tracker-style "snapshot of two boards". Then track their updates.
  2. Write your own combat simulator and accept per-patch work. Every new or changed minion with start-of-combat, deathrattle, avenge or aura effects, plus hero powers, trinkets, anomalies and quest rewards, must be implemented and regression-tested. Bob's Buddy needed "thousands of tests" and same-day patches to stay accurate.
- **Hidden information:** opponent hero power state, secrets, Duos partner and some enchantments mean any simulator is an estimate. Tavern Ledger's early-vs-first-attack two-stage estimate is a good pattern.
- **What to build first:** a tracker MVP can ship without a simulator (board history, minion list, tribes, stats) and add one later. The simulator is the component most likely to break each patch.

### Gaps
- I found no published accuracy figures for Bob's Buddy or Firestone's simulator after 2020. Tavern Ledger publishes its own, but I did not read the actual numbers.
- I did not confirm the language of Bob's Buddy beyond its shipping as a .NET DLL inside a .NET Framework app.
- I did not assess how much current-patch card coverage cinder's `bg-sim-core` has.

## 5. Battlegrounds stats and analytics sources: HSReplay, Firestone, public APIs

### Takeaway
There is no official public API for global BG hero or comp winrates:
- HSReplay's BG stats are behind its Tier7 subscription, and its documented API (2021) excludes aggregated stats.
- Firestone's app pulls public, unauthenticated gzipped JSON from static.zerotoheroes.com, but its ToS forbids scraping or reuse without permission.

The one useful official-ish source is Blizzard's community leaderboard JSON, which gives BG ratings for MMR lookup.

### Cited Findings
- **HSReplay.net:**
  - Offers BG hero performance, tier lists and comps through its paid **Tier7** subscription — [hsreplay.net/battlegrounds/tier7](https://hsreplay.net/battlegrounds/tier7)
  - Its API docs repo (`HearthSim/hsreplaynet-api-docs`, last push 2021-06) covers account-level endpoints (replays, collection). It states there is no public API for global or aggregated statistics — [ecosyste.ms summary of hsreplaynet-api-docs](https://awesome.ecosyste.ms/projects/github.com%2Fhearthsim%2Fhsreplaynet-api-docs), [HearthSim org list](https://api.github.com/orgs/HearthSim/repos?sort=pushed&per_page=100)
- **Firestone endpoints:** the app fetches `https://static.zerotoheroes.com/api/bgs/hero-stats/%mmr-folder%/%timeSuffix%/%anomaly%overview-from-hourly.gz.json`, Duos equivalents under `/api/bgs/duo/hero-stats/...`, MMR percentiles (`.../mmr-percentiles.gz.json`) and comp strategies (`https://static.zerotoheroes.com/hearthstone/data/battlegrounds-strategies/bgs-comps-strategies.gz.json`) — [bgs-meta-hero-stats-access.service.ts](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/libs/battlegrounds/data-access/src/lib/meta-heroes/bgs-meta-hero-stats-access.service.ts), [Firestone repo tree](https://github.com/Zero-to-Heroes/firestone)
- **Firestone ToS:** users may not "modify, copy, distribute, frame, reproduce, republish, download, scrape ... or otherwise exploit the Service without our express prior written permission" — [Firestone tos.md](https://github.com/Zero-to-Heroes/firestone/blob/HEAD/tos.md)
- **Firestone free vs premium:** global stats features (meta tiers, hero, quest and trinket stats, MMR graph) are in the app. Premium adds overlay conveniences, such as hero-selection overlay tiers and stats on the overlay. "Almost all of them can be used for a few times a day for free" — [Firestone features](https://github.com/Zero-to-Heroes/firestone/wiki/Firestone-features), [Premium features (deprecated page, last updated 2025-04-09)](https://github.com/Zero-to-Heroes/firestone/wiki/Premium-features)
- **Blizzard leaderboard JSON:** `https://hearthstone.blizzard.com/en-us/api/community/leaderboardsData?region=EU&leaderboardId=battlegrounds` returned live data on 2026-12-15: `seasonId: 20`, with rows of `{rank, accountid, rating}` (top rating 20035) — [Blizzard leaderboardsData](https://hearthstone.blizzard.com/en-us/api/community/leaderboardsData?region=EU&leaderboardId=battlegrounds)
- HDT now shows lobby players' "Battlegrounds Rating (MMR) ... from official leaderboards" — [HearthSim help](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins). Community plugins did the same (`IBM5100o/HDT_BGrank`, `zakarulcodes/hdt-lobbymmr-leaderboard`, a "self-hosted Battlegrounds leaderboard cache") — [GitHub search](https://api.github.com/search/repositories?q=hdt+plugin+battlegrounds&sort=updated&per_page=30)
- Tavern Ledger offers opt-in "community hero stats" built from games uploaded by its own users — [tavern-ledger](https://github.com/KBroneZ/tavern-ledger)

### Inferences
- **Personal stats:** compute them from your own logged games. This is fully under your control.
- **Global stats:**
  - Consuming Firestone's static JSON at low volume, for personal use, is technically trivial but not permitted by its ToS without permission. Ask the developer, or treat it as optional and fragile.
  - HSReplay data is not available programmatically.
- **MMR lookup:** the Blizzard leaderboard endpoint is undocumented ("community" API) but public. It only covers players on the leaderboard (top ranks), and the lobby must be matched by BattleTag name. HDT's built-in feature and Firestone's "not totally reliable for low/medium MMR" caveat reflect this.

### Gaps
- I did not verify the Blizzard leaderboard endpoint's paging parameters, Duos leaderboard id, or rate limits.
- I did not check whether HSReplay/Untapped.gg offers any partner or developer access for BG data in 2026.

## 6. Typical BG tracker feature set in 2026 (to scope an MVP)

### Takeaway
Table stakes in 2026:
- Minion list by tier, filtered to the lobby's tribes
- Opponent last-seen board on leaderboard hover
- Combat win/tie/loss odds
- Per-game history with placement, hero and HP curve
- Hero stats at selection
- Lobby MMR
- Session/MMR tracking

Newer differentiators: combat replays, positioning optimizer, Duos support, trinket/quest/Dark Gift stats, APM, and highlighting minions in Bob's tavern.

### Cited Findings
- **Firestone BG feature list:**
  - Overlays: battle odds, lobby cards list grouped by tier/mechanic/tribe with compositions, leaderboard hover with last opponent board, level-ups and triples, session recap with MMR changes, counters (Blood Gems, gold next turn), shop minion highlights, available/banned tribes widget, opponent MMR lookup.
  - BG window: hero stats at selection, live opponent boards and tavern-upgrade timings, HP graph, all battles with resimulation.
  - App: meta tiers, hero, quest and reward stats, MMR graph, battle simulator with positioning optimizer, replays.

  Source: [Firestone features wiki](https://github.com/Zero-to-Heroes/firestone/wiki/Firestone-features)
- **HDT built-ins added Nov 2026:** lobby players' tavern tier and most-used minion type, lobby MMR from official leaderboards, BG APM indicator, alongside Bob's Buddy — [HearthSim help](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins). A BG-only HDT fork lists Bob's Buddy with a damage distribution and a re-run button, plus hero and hero-power pick statistics — [hyc3z/Battlegrounds-Tracker](https://github.com/hyc3z/Battlegrounds-Tracker)
- **Tavern Ledger:**
  - Every game kept: hero, Duos teammate, place, HP per round, opponents met, both boards at each combat.
  - Shop turn-by-turn: rolls, buys, sells, gold, tier-ups, APM.
  - Heroes offered, trinkets, Dark Gifts, discovers.
  - Record vs each opponent, combat replays from the log, Solo and Duos stats, overlay with last board per hero, combat odds, provenance label on every value.

  Source: [tavern-ledger](https://github.com/KBroneZ/tavern-ledger)
- **cinder:** live odds HUD, opponent board hover, filterable minion library, match history, order optimizer and tech tester — [cinder-hs](https://github.com/megusto0/cinder-hs)
- **Plugin-era niche features:** large minion stat display (Hearthstone now condenses 4-digit stats), turn warnings, Dark Gift trackers, Tortollan highlighting, combat skipping via reconnect, per-game JSON export — [HDT-Show-CardStats](https://github.com/numbereleven-a/HDT-Show-CardStats), [GitHub search](https://api.github.com/search/repositories?q=hdt+plugin+battlegrounds&sort=updated&per_page=30)

### Inferences
- **Suggested MVP, log-only, Windows:**
  1. Power.log tailer and parser into an entity/state model
  2. Card DB from HearthstoneJSON (BG pool, tiers, tribes, golden links)
  3. Lobby tribes and minion-by-tier panel
  4. Opponent board snapshot at each combat, with last-seen board per opponent
  5. Game history (hero, placement, HP per turn, final board) in local SQLite
  6. Simple personal stats (average placement per hero, MMR delta per game from the rating shown in the log or leaderboard)
- **Phase 2:** combat simulator (adopt or write), lobby MMR via the Blizzard leaderboard JSON, overlay window, combat replays.
- **Skip:** global meta stats (no permitted public source) and memory reading.
- **Avoid "active" features** such as auto-reconnect, combat skipping and client mods. HearthSim cites them as the reason it killed plugins, and they carry ToS risk.

### Gaps
- I did not verify which fields (e.g. player rating before and after a game, Duos teammate info) are reliably present in Power.log versus only in memory as of patch 37.2. This determines how complete a log-only MVP can be.
- I did not survey user-facing reviews (e.g. r/BobsTavern) on which features players value most in 2026.
