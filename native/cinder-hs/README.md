# cinder-hs, vendored

Three crates of [cinder-hs](https://github.com/megusto0/cinder-hs), copied at commit `f246baa0cb94a646a578d063446ea820a83f8c8a`, v0.1.0-beta.9 (ADR 0003):
- `bg-sim-core`, the combat simulator;
- `bg-card-db`, its card catalog, built from a HearthstoneJSON cards.json;
- `bg-state-engine`, its Power.log reader, which `bg-sim-core` depends on.

cinder-hs is licensed GPL-3.0-or-later; see [LICENSE](LICENSE). Each crate folder is upstream's as it was at that commit, byte for byte, apart from the changes below and two logs in `bg-sim-core/tests/corpus`, which our `.gitignore` leaves out and only cinder's own tests read. `.gitattributes` keeps git from converting line endings, so a diff against upstream shows only those changes.

The workspace these crates build in is ours: [`../Cargo.toml`](../Cargo.toml). It keeps cinder's package settings and the dependencies the three crates use, without cinder's release profile, whose `panic = "abort"` would stop our bridge from turning panics into errors.

## Our changes

1. `bg-sim-core/Cargo.toml`: the unused `rand_core` and `rand_xoshiro` dependencies are removed. No source file of the three crates uses them.
2. `../Cargo.toml`: `bincode` is declared without its default features, so its derive macros (`bincode_derive`, and `virtue` under it) are not built. cinder uses only `bincode::serde`. See the audit below.
3. `bg-state-engine/src/lib.rs`, `secret_state`: a hidden secret keeps the card ID the log gave it, so that it counts in the Combat odds before the game reveals it. Upstream blanks it until then.
   - The tracker must never name such a secret on screen: the bridge flags it, and the core calls it "a secret".
   - Two of cinder's own tests expect the blanking and fail with this change: `lookahead_backfills_revealed_hand_and_secret_while_keeping_unrevealed_hidden` and `preserves_uncontrolled_anomalies_and_unattached_active_enchantments`. They are left as upstream's; we don't run cinder's tests.
4. Duos Combats are simulated from all four boards, each with everything that a Solo board has (ADR 0004). cinder has its own Duos functions, which read and simulate less of the Reserve boards; they stay as they are, unused. How the log lays out a Duos Combat is in [`docs/power-log.md`](../../docs/power-log.md).
   - Files of our own: `bg-state-engine/src/duos.rs` reads the four boards, `bg-sim-core/src/observed/duos.rs` prepares them, and `bg-sim-core/src/fight/duos.rs` fights them.
   - `bg-state-engine/src/lib.rs`: `mod duos`, and `Entity` can be cloned. In Duos, `hand_state` keeps the card ID that the log gave a hidden hand card, so that it counts in the Combat odds; `append_unattached_side_enchantments` gives an enchantment to the player who holds its card, because the log leaves those of the copied cards ours to control; `observe_hero_strike` and `finish_combat` no longer leave Duos out, so that the odds check has the real results.
   - `bg-sim-core/src/fight/mod.rs`: `mod duos`, and `Combat::from_scenario_with_mode` is split so that a second Combat can be built on the tables of a first one (`from_scenario_with_tables`). `bg-sim-core/src/observed/mod.rs`: `mod duos`.
   - `bg-sim-core/src/fight/mod.rs`, `start_of_combat`: a board read after its Start of Combat doesn't get another one. Upstream never calls it for such a board; in Duos the survivors would repeat theirs whenever a Reserve board enters.
   - As with secrets, the tracker must never name a hidden hand card on screen.
   - One of cinder's own tests expects no real result in Duos and fails with this change: `duos_captures_teammate_snapshot_and_multi_wave_combats`.
5. An attack made at once can open the Combat, such as that of the minion Lock and Load fires. The snapshot stands before it, and upstream leaves it out. `Warband::immediate_attacker` (`bg-sim-core/src/lib.rs`), set in `observed/mod.rs`, now makes it the first attack of the simulation (`fight/mod.rs` and `fight/state.rs`), in both Modes. Wingmen is left to upstream, which simulates it from the opening board.
6. `bg-sim-core/src/observed/mod.rs`: a Prototype Builder on a board that is still full at the first attack summons its Automaton once there is space. Upstream only has it wait when the simulation starts before the Start of Combat.
7. `bg-sim-core/src/observed/effects.rs`, `hand_minions`: a minion in hand marked `LITERALLY_UNPLAYABLE` is left out. The game marks one that a card such as Sneed's New Shredder summoned from the hand, and doesn't choose it again. The mark counts only when the board had it at the first attack: `merge_static_reveal` in `bg-state-engine/src/lib.rs` leaves it out of what the log reveals later.
8. Cards that upstream can't model: those met in the real logs up to 30 Dec 2026, and those that a sweep of the card data found among what a player can get (Kerrigan's Zerg, Raynor's upgrades, Timewarped minions). How they show in the log is in [`docs/power-log.md`](../../docs/power-log.md). In `bg-sim-core/src`, with their effects in `lib.rs` and `fight/mod.rs`:
   - `rules/minions.rs`: Hydralisk, Mutalisk, Jelly Belly, Colossus, Void Ray and Carrier. Timewarped Shivarra does nothing in a Combat, and Hydralisk's morph neither.
   - `rules/minions.rs` too, from the texts of the cards alone, as no log shows them: Baneling, Lurker, Ultralisk, and Timewarped Arm, Bristler, Embalmer and Scourfin.
   - `coverage.rs` and `observed/effects.rs`: Timewarped Saurolisk and Ghoul-acabra, which upstream simulates and yet reports as missing.
   - `rules/mod.rs`: Fire-forged Evoker.
   - `observed/effects.rs` and `rules/spells_enchantments.rs`: a Battlecruiser's Yamato Cannon, Advanced Ballistics and Caduceus Reactor. The `AURA` tag that a magnetized Transport Reactor leaves is only stats. Ultra-Capacitor (`observed/mod.rs`), from its text alone, brings the Battlecruiser back with all its enchantments.
   - `observed/mod.rs`: Tentacular without the tag that upstream expects, and a random minion of the Tavern for Lock and Load while the log doesn't tell which one it holds.
   - `../data/combat_relevance.tsv`: `BG37_230e` (Ruthless Pursuer's enchantment) has no Combat effect. Missile Pod acts at the Start of Combat, which upstream takes as harmless: it is over by the first attack, where the odds of Solo start, and unsupported on a Duos board simulated from its start.
   - Still unsupported: Timewarped Stoneshell copies every friendly Rally, and a minion here holds one extra Rally; Timewarped Magnanimoose summons from the warband of an opponent that can't be known.
9. `bg-state-engine/src/duos.rs`: a Duos Combat also learns what the log reveals after its first attack, as upstream does in Solo. A Reserve board's hand cards that stay unknown came during the Combat, and are left out.
10. A Diremuck Forager summons from the hand only while it lives (`SpaceSummon::DiremuckMurloc` in `bg-sim-core/src/lib.rs`, `fight/mod.rs`, `observed/mod.rs`). Upstream lets it summon after its death too, which gave 89% to a Combat that we could only lose.

## Dependency audit

The rule (ADR 0003): the vendored code runs only after it has been read and found to do pure computation, and every update of it is read as a diff before it is built. The same goes for the crates.io dependencies in `../Cargo.lock`, except the widely used libraries accepted below.

**The three cinder crates**, at `f246baa`: pure computation, plus one thread-priority call on cinder's own thread pools. The update from `2fe43fa` was read as a diff before it was built: it changes card rules, log-reader fields and tests, with no new `unsafe`, build script or dependency.

**crates.io dependencies that are read** (versions as in `../Cargo.lock`):
- `unty` 0.0.4: no build script. One unsafe cast checked by type id: pure computation.
- `bincode` 2.0.1: no build script. Its runtime code reads and writes only through the buffers and `std::io` readers and writers its caller passes in; cinder passes byte slices and vectors.
- `bincode_derive` 2.0.1 and `virtue` 0.0.18: no build scripts, but **not pure computation**. Every expansion of `#[derive(bincode::Encode)]`, `Decode` or `BorrowDecode` calls virtue's `Generator::export_to_file`. That reads `CARGO_MANIFEST_DIR`, walks up its parent folders to any existing `target` folder, and writes the generated code to `target/generated/bincode/<Type>_<Trait>.rs`. No crate here uses those derives, but bincode builds them by default. With change 2 neither crate is in the build or in `../Cargo.lock`.

**crates.io dependencies accepted unread**, both their build scripts and their runtime code, because they are widely used libraries: anyhow, crossbeam-deque, crossbeam-epoch, crossbeam-utils, either, itoa, memchr, proc-macro2, quote, rayon, rayon-core, serde, serde_core, serde_derive, serde_json, syn, unicode-ident and zmij. A crate that is new to `../Cargo.lock` is read, or added here by the user's decision.
