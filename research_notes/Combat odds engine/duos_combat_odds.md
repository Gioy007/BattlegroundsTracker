# Combat odds in Duos (state as of 23 Dec 2026, build 258741)

Method note: research done 2026-12-23, for a later spec. No product code was changed.

- **Log facts** come from the three Duos logs under `D:\Games\Hearthstone\Logs\` (19, 21 and 22 Dec 2026): 12 Games, 139 Combats. A throw-away Node script read only their `GameState.DebugPrint*` lines, without cinder.
- **Code facts** come from this repo at commit `76f8214`, with the vendored cinder crates at `2fe43fa`. Line numbers are those of that commit.
- **Odds** come from two throw-away Rust programs outside the repo:
  - one runs cinder unmodified (2,000 simulations per Combat);
  - the other runs a **prototype**: a copy of cinder with about 430 added lines (10,000 simulations per Combat).
- **Solo figures** are those of the odds check reported in [Gioy007/BattlegroundsTracker#11](https://github.com/Gioy007/BattlegroundsTracker/issues/11).

Labels:
- **[LOG]** the real logs on this machine.
- **[CODE]** this repo's code, including the vendored cinder crates.
- **[PROTOTYPE]** measured with the prototype. It shows what is possible, not what the tracker does.
- **[OFFICIAL]** Blizzard's own text, as cited in [combat_odds_engine.md](combat_odds_engine.md).
- **[UNVERIFIED]** a claim this research could not check.

Words used here:
- **Pair:** the two boards on the field at one moment. A Duos Combat is a chain of two or three pairs.
- **Front:** a team's board in the first pair.
- **Reserve:** the board of the front's partner.

A **Brier score** is the mean squared gap between the odds and what happened: 0 is perfect, lower is better. "Average" below is the score of always predicting the overall share of wins or losses.

## Takeaways

1. **Yes, the tracker can show Combat odds in Duos.** All four boards were in the log before the first attack in 139 of 139 Combats.
2. **cinder's own Duos support can't do it as it is.** On these logs it finds one pair per Combat, never a reserve, and calls every Combat unsupported (128 of 128).
3. **A prototype with four whole boards gives sensible odds.** It supports 117 of 139 Combats. Its Brier score is 0.062 for wins (average 0.243) and 0.081 for losses (average 0.250). Solo has 0.070 and 0.081.
4. **Odds from the first pair alone are useless.** They score 0.261 for wins, worse than always predicting the average. So there is nothing to show until the reserves are in.
5. **Most of the work is in the vendored cinder crates.** The bridge needs a Duos path, the core loses a condition, and the panel needs only its wording.
6. **Duos raises one new question that Solo doesn't have:** the log knows the reserve boards before the client shows them. What the overlay may say about them is for the user to decide.

## 1. Which boards are in the log, and when

### Takeaway
All four boards are there about a quarter of a second after the Combat starts, as copies set aside. Each reserve then enters play when the front before it is dead. The whole Combat is logged in one burst.

### Findings [LOG]

**The copies**
- `BACON_IN_COMBAT_PHASE=1` starts the Combat. Right after it, `GameState` creates copies in `ZONE=SETASIDE` for three players, always in this order (139 of 139):
  1. the next opponent;
  2. our teammate;
  3. the next opponent's teammate.
- Each copy starts with a hero that has `BACON_COMBAT_PHASE_HERO=1` and its own `PLAYER_ID`. Its hero power, Deity, hand and board follow.
- The hand comes before GameEntity tag `1453=1`, the board between `1453=1` and `1453=0`. The names of `1453` and of `3533` below are not in the log.
- Our own board is in play already, and is copied too.
- Copies of opponents' hands include minions with their card ID: 78 of 139 Combats have at least one.

**From the copy to the board that enters**
- 395 copies later entered play. All 395 had the same minions in the same order.
- 353 of the 395 also had the same stats. In the other 42 some stats changed on entry. Hidden player-level enchantments, such as `Bacon_TagTransferPlayerE`, arrive only when that player enters, and they carry counters.

**The pairs**
- A pair is on the field each time GameEntity tag `3533` goes from 1 to 0. 127 Combats have three pairs and 12 have two.
- Either partner can be the front:

  | Side | Front | Combats |
  |---|---|---|
  | Ours | our teammate | 71 |
  | Ours | us | 68 |
  | Theirs | the next opponent | 135 |
  | Theirs | the next opponent's teammate | 4 |

- A reserve enters when the front before it is dead. All four players entered in 111 Combats.
- In the other 28 a winning front never needed its partner: the next opponent's teammate 13 times, our teammate 9, us 6.
- Start of Combat effects also run for later pairs. Flighty Scout triggered 20 times in a first pair and 17 in a later one; Rapid Reanimation 16 and 19.

**Timing**

| From | To | Median | Range |
|---|---|---|---|
| Combat start | copies complete | 0.27 s | 0.00–0.93 s |
| Combat start | first attack | 2.07 s | 0.38–15.28 s |
| First attack | last pair enters | 0.00 s | 0.00–0.00 s |

- The last row has the same timestamp in 139 of 139 Combats. So when the first attack is read, the rest of the Combat is already being written, its result included.
- In one Combat the first attack came only after a reserve had entered.

**The real rules, measured**
- **First attacker:** the side with more minions attacks first, in every pair. With equal boards either side can.
- **Attack order:** a survivor's board keeps its attack order in the next pair. It did in 146 of 147 cases. In 80 cases this can be told apart from starting again at the left: 79 kept the order and none started again.
- **An unused partner joins at the end.** When the enemy team is dead, the partner's minions fill the free slots to the right of the survivors, from their left, up to seven minions. Then the hero strikes. This holds in 28 of 28 Combats, and it is what Blizzard described: the partner's warband "adds its damage" [OFFICIAL].
- **Damage:** the Tier of the striking hero plus the Tiers of the minions then on the field, up to the damage cap. It matches 132 of 132 hero strikes. The cap was 15 in 135 Combats and off in 4.
- **Health is shared:** both teammates' heroes lose it together, so a team is knocked out as a whole.
  - In 119 of the 129 cases where a team's health changed, both heroes went through exactly the same steps.
  - The other 10 are all in the last Combat of a Game. They differ only by the extra hero copies the log makes there.
- **Results:** 58 wins, 7 ties, 74 losses.

### Inferences
- Everything the odds need is known at the first attack, so one set of odds per Combat is enough. Bob's Buddy's partial result (`CombatPartial`, see [combat_odds_engine.md](combat_odds_engine.md) §2) isn't needed here.
- Reading only the copies is possible, but costs some accuracy (§3).

## 2. What cinder's Duos support needs and returns

### Takeaway
cinder has both halves, a log reader and a simulator, but neither fits. The reader waits for four seats that real logs don't have. The simulator takes boards stripped of most of what matters.

### Findings [CODE]

**The log reader** (`native/cinder-hs/bg-state-engine/src/lib.rs`)
- `duos_fights_for_round(round)` (line 1228) returns the Combat's pairs as `DuosCombat` (522): round, number, both seats, whether our side is the teammate, and the snapshot.
- `record_combat_attack` (3069) adds a pair only when its two **seats** are new in that round. A seat is the `CONTROLLER` of a Player entity.
- Real Duos logs have only two Player entities: us, and the dummy player that stands for every opponent [LOG]. Partners enter under the same seat, so only the first pair is ever recorded.
- `teammate_info` (2690) looks for a third seat in our team. There is none, so the teammate is never found.
- `observe_hero_strike` (3568) and `finish_combat` (3825) skip Duos, so cinder gives no real result to check the odds against.

**From log to simulator** (`native/cinder-hs/bg-sim-core/src/observed/mod.rs`)
- `estimate_duos` (2528) needs the round's pairs, an optional teammate, the cards and the settings. It takes the first pair as the fronts and the first later pair with another seat as a reserve.
- Without a reserve it reports "Reserve warband" as unsupported and simulates an empty board.
- `to_duo_warband` (2431) drops hero powers, trinkets, hand, Deity and most counters. It reports "Duos wave carryover" as unsupported when any of them is there, and it removes the reserves' Start of Combat effects.

**The simulator** (`native/cinder-hs/bg-sim-core/src/lib.rs`)
- `simulate_duos` (3061) takes a `DuoScenario` (2413): two teams, each with one shared health and two `DuoWarband`, and the damage cap.
- A `DuoWarband` (2393) has only the Tier, the minions, the Blood Gem bonus and the Undead attack bonus.
- It returns the same `Simulation` as Solo: wins, ties, losses, knock-outs both ways and damage.

**Two of its rules differ from the real ones** (`native/cinder-hs/bg-sim-core/src/fight/mod.rs`)

| Rule | cinder | Real logs |
|---|---|---|
| Attack order in the next pair | starts again at the left (6448–6450) | kept |
| Unused partner's damage | all its minions (`team_damage`, 6475) | only those that fit on a board of seven |

### Result on the real logs
- cinder unmodified, on the 128 Combats that program could score: one pair each, no teammate, no real result.
- All 128 were unsupported, with "Reserve warband" and "Duos wave carryover" on both sides.

## 3. Are the odds sensible?

### Takeaway
With four whole boards, yes: about as good as Solo's. The first pair is predicted very well, and what error there is comes from the later pairs.

### How the prototype works [PROTOTYPE]
- It tells the four players apart by the `PLAYER_ID` of the hero in play.
- The fronts come from cinder's normal first-attack snapshot. A reserve comes from the moment it enters or, if it never enters, from its copy.
- Each pair is fought by cinder's full Solo engine, with hero powers, hands, Deities, counters and Start of Combat. Survivors move on to the next pair, under the real rules of §1.

### Scores

| Odds from | Combats | Win Brier (average) | Loss Brier (average) |
|---|---|---|---|
| Four boards, supported Combats | 117 | **0.062** (0.243) | **0.081** (0.250) |
| Four boards, all Combats | 139 | 0.066 (0.243) | 0.092 (0.249) |
| Same 117, with cinder's two rules | 117 | 0.063 (0.243) | 0.087 (0.250) |
| First pair only, all Combats | 139 | 0.261 (0.243) | 0.277 (0.249) |
| *Solo, for comparison* | *50* | *0.070 (0.250)* | *0.081 (0.230)* |

- **How sure:** resampling the 117 Combats gives a 95% range of 0.030–0.102 for wins and 0.043–0.126 for losses. That is too wide to rank Duos against Solo.
- **Against perfect odds:** if the prototype's odds were exact, they would score about 0.033 for wins and 0.031 for losses. For Solo the same reference is about 0.050 and 0.048. So Duos has more room to improve.
- **Most likely result:** it was the real one in 105 of 117 supported Combats (90%).
- **Bias:** we won 49 against 54.8 expected and lost 61 against 53.6. Slightly optimistic, or chance.
- **By turn:** win Brier 0.057 on turns 1–4, 0.064 on turns 5–8 and 0.069 from turn 9 on.

**Win odds against what happened** (supported Combats)

| Win odds | Combats | Mean odds | Happened |
|---|---|---|---|
| 0–10% | 53 | 0% | 2% |
| 10–90% | 18 | – | 5 of 18 |
| 90–100% | 46 | 99% | 93% |

**Knock-outs** (without 7 Combats against a team already out)
- Opponents knocked out: 6 real, 4.6 expected, Brier 0.011.
- Us knocked out: 5 real, 5.3 expected, Brier 0.013.
- These are few cases, so they say little.

### Unsupported Combats
- 22 of 139 (16%). The blame is on the opponents' side in 17 and on ours in 5.
- Most blamed: Timewarped Shivarra 6, Caduceus Reactor 3, Lock and Load 3, Timewarped Hag 2, Jelly Belly 2. The other seven cards are blamed once each.
- Solo had 2 of 52. Duos puts four boards in each Combat instead of two, so gaps in card support count more often.

### What the choices cost

| Choice | Effect |
|---|---|
| Reserves from their copies only, instead of from their entry | On the 110 Combats supported both ways: win Brier 0.075 against 0.066, loss 0.096 against 0.086 |
| Opponents' hidden hand cards left out | Supported Combats: win 0.063 against 0.062, loss 0.083 against 0.081. All Combats: 0.074 against 0.066, and 0.100 against 0.092 |
| cinder's two rules instead of the real ones | Win odds move by more than 5 points in 4 of 117 Combats, by 20 at most |
| Time | Median 0.1 s and at most 0.3 s per Combat at 10,000 simulations, with three programs running at once. The bridge allows 3 s |

### Where the odds are still wrong
- Ten supported Combats gave the real result less than 30%. In all ten the first pair went as predicted, so the error came later.
- Across the 117, whether our front wins the first pair alone has a Brier score of 0.025 (average 0.247).
- A likely reason: Solo only needs to know who wins, while the next pair in Duos also depends on exactly which minions survive. So a small modelling gap that Solo hides can matter in Duos.
- Looked at closely:
  - **A turn 1 Combat, 100% win, really lost.** The opponent's hero power, Lock and Load, summoned a minion that attacked at once. In the log two enemy minions survived the first pair; in the simulation it is always one. The first pair is cinder's normal path, so the gap may be in Solo too. The cause was not found.
  - **A turn 4 Combat, 98% win, really lost.** The simulation loses it too, in about 0.5% of runs. It may be plain bad luck.

### After the final code

The tracker's own odds check, on the same three logs plus the three Solo ones, after the fixes below (cinder at `f246baa`). For each pair, the minions that survived in the log were compared with those of 10,000 simulations.

| Mode | Combats | With odds | Brier score, wins | Brier score, losses |
|---|---|---|---|---|
| Solo | 52 | 50 | 0.070 | 0.082 |
| Duos | 139 | 119 | 0.043 | 0.062 |

Before the fixes Duos had 0.059 and 0.079; Solo hasn't changed.

**Causes found and fixed.** Each is a listed change in `native/cinder-hs/README.md` and has a test.
- **Lock and Load** (22 Dec, first Combat: 100% win, really lost). The minion it fires attacks before the first normal attack, and cinder left that attack out. Solo had the same gap, but none of the three Solo logs shows it.
- **Prototype Builder on a full board** (22 Dec, Combats 20 and 23: the real loss had 72% and 1%, now 100% and 85%). It waits for space to summon its Ancestral Automaton, and cinder forgot about it once the Combat had started. Solo had this gap too.
- **Start of Combat of the survivors.** They repeated it whenever a Reserve board entered. Many pairs were off, but no result changed sides.
- **A minion in hand that was already summoned** (19 Dec, Combat 36). The game marks it and Sneed's New Shredder skips it; cinder chose it again. The odds were right anyway.

**Not found.** In seven Combats the real result still has less than 30%:

| Combat | Real result | Odds of it | What was looked at |
|---|---|---|---|
| 19 Dec, 28 | win | under 0.5% | Our Front kept five minions; the simulation does so in 2% of runs. Shields and Hammer Hero's buffs go as in the log. |
| 21 Dec, 26 | loss | 1% | The opponents' Front kept three minions, which has 2%. From there on the log is an ordinary run. |
| 22 Dec, 29 | loss | 5% | The hero power ALL Will Burn! is simulated. A single Microbot decided it. |
| 21 Dec, 20 | loss | 17% | Only the pairs: no survivors that the simulation excludes. |
| 19 Dec, 5; 21 Dec, 41; 22 Dec, 6 | loss, tie, win | 12%, 19%, 29% | The same. |

By chance alone, about 5 of the 119 would have less than 30%, so seven is nothing unusual. But only 0.5 would have 5% or less, and there are three: a gap may still hide there.

**Known gap, not fixed.** cinder counts the cards discarded during a Combat, but not what they do. In the log of 19 Dec, Combat 31, Timewarped Replicator discards Growing Oozes, each of which gives the whole board +20/+10 and more. Our Front really kept all seven minions; in the simulation it mostly dies with the other board. The result was right only because our Reserve was strong enough. This is a missing card rule, in Solo too.

## 4. What would change

### Takeaway
Four pieces of work in the vendored crates, a Duos path in the bridge, a condition removed from the core, and wording in the panel.

### Vendored cinder crates (each one a listed change in `native/cinder-hs/README.md`)
1. **Reader, boards:** tell pairs apart by the hero's `PLAYER_ID` instead of by seat. Capture a reserve when it enters, and read the copies for one that never does.
2. **Reader, result:** record the hero strike and the tie in Duos too. Otherwise the odds check has nothing to compare with.
3. **Simulator:** take four whole warbands instead of the reduced `DuoWarband`, and let Start of Combat run for each board that enters.
4. **Simulator, rules:** keep the attack order between pairs, and limit the joining partner to the free slots.

The alternative is to propose these upstream and update the vendored copy. ADR 0003 requires reading that update as a diff first.

### Bridge (`native/combat-odds/src/lib.rs`)
- `combat_odds_feed` (187): the signal for a new snapshot must also cover the reserves.
- `estimate_combat` (225): in a Duos Game it calls the Duos estimate, and looks for absent cards on all four boards.
- `is_hidden_secret` (127): it reads one opponent's snapshot. It must read both, or a secret of the reserve's could be named.
- `blamed_name` and `creator_name` (91, 105): the same, for our teammate's cards.
- `observed_result` (306): works once cinder records the Duos result.
- The JSON and the C functions stay as they are.

### Core (`src/BgTracker.Core`)
- `Game.HasCombatOdds` (`Game.cs:47`) becomes always true, so it can go. Its uses are `CombatOdds.cs:63`, `OddsCheck.cs:38` and `src/BgTracker/Program.cs:121`.
- `OddsCheck`, `OddsSummary` and the `--check-odds` texts say "Solo". They need both Modes, scored apart, since the two may differ.
- Tests that assert the opposite today: `CombatOddsTests.DuosCombatsHaveNoOdds` and `OddsCheckTests.DuosCombatsAreLeftOut`.
- New tests need a synthetic Duos Combat with four boards. `TrackerTests` already has a Duos lobby to start from.

### Panel and docs
- `CombatOddsText.cs`: the knock-out wording. `CombatOddsPanel.cs`: only its comment.
- `GLOSSARY.md`: **Combat** is "your board and one opponent's board" and **Combat odds** speak of "each side". Both need a Duos sense, through `/domain-modeling`.
- `docs/power-log.md`: the facts of §1. `docs/agents/running.md`: the odds check.

## 5. Decisions for the user

Already decided for Solo and kept here: odds only once the Combat has started, the real result never shown early, hidden secrets used but never named, "unsupported" instead of wrong numbers.

1. **Whose elimination do the odds describe?**
   - Recommended: the team's. Health is shared, so one teammate can't be knocked out alone.
   - Possible wording: "Knocks your team out", "Knocks opponents out".
2. **May the odds use reserve boards that the client hasn't shown yet?**
   - Recommended: yes, as with secrets. Without them there are no useful odds (takeaway 4).
   - The odds then hint at how strong the hidden reserve is.
   - The client doesn't show the opponents' reserve board before it enters: the user watched for it in two Duos Games on 23 Dec 2026.
3. **May "Unsupported:" name a card on a reserve board?**
   - Recommended: not for the opponents' reserve; say "a card on a reserve board". Naming it would reveal it.
4. **May the odds use opponents' hidden hands?**
   - Recommended: yes, never named. They change little, but effects such as Flighty Scout need them.
5. **Reserves from their entry, or only from their copies?**
   - Recommended: from their entry when the log has it, otherwise from the copy. It is more accurate.
   - Whether a reserve entered hints at the result, so nothing on screen may depend on it. For example, the odds must not appear first and then change when a reserve enters.
6. **How good must Duos odds be before they are switched on?**
   - Recommended: the same odds check as Solo, on these three logs, with a limit set beforehand.
   - The prototype's 0.062 and 0.081 show what is within reach.
7. **Patch the vendored crates, or propose the changes to cinder first?**
   - Recommended: patch, so the work doesn't wait for upstream, and offer the changes afterwards.
8. **Should Last-seen boards use the copies too?**
   - In 13 of 139 Combats the next opponent's teammate never entered, so the tracker has no new board for that player although the log does.
   - Recommended: leave it out. The client never showed that board, and it is a separate feature.

## Gaps
- **Little data:** 12 Games of one player, on one build and over four days.
- **Not explained:** the ten wrong Combats of §3, apart from the two looked at. Whether the cause is cinder's card support or the prototype's handling between pairs is open.
- **Prototype only:** cinder's own tests were not run against its changes, and the final code will differ.
- **Copies-only support:** 7 more Combats were unsupported that way because of missing hero health. That may be the prototype's fault.
- [UNVERIFIED] That a live log arrives in the same burst as the timestamps of these saved logs say.
- Bob's Buddy and Firestone were not compared on these Combats.
