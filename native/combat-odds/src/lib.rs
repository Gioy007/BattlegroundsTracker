//! The tracker's bridge to cinder-hs's combat simulator, behind a C interface for the core's P/Invoke.
//!
//! Every entry point catches panics: a failure comes back as an error message, never as a crash.
//! An entry point returns null on success, or an error message. Every string that comes out of here
//! is UTF-8 and NUL-terminated, and the caller frees it with `combat_odds_string_free`.
//!
//! One thread may feed an engine while another estimates; freeing it must wait for both.

use bg_card_db::Card;
use bg_sim_core::observed::{self, EffectSource, UnsupportedEffect};
use bg_sim_core::{Settings, Simulation, relevance, run_in_live_pool};
use bg_state_engine::duos::LogReader;
use bg_state_engine::{Combat, CombatSide};
use serde::Serialize;
use std::ffi::{CString, c_char};
use std::fmt::Display;
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::ptr::null_mut;
use std::sync::{Mutex, MutexGuard};
use std::time::Duration;

/// cinder's catalog of Battlegrounds cards, built in memory from a cards.json, and its reader of one Power.log.
pub struct Engine {
    cards: Vec<Card>,
    log: Mutex<Log>,
}

// The core calls `combat_odds_feed` and `combat_odds_estimate` from two threads.
const _: () = {
    const fn shared_between_threads<T: Sync>() {}
    shared_between_threads::<Engine>();
};

#[derive(Default)]
struct Log {
    reader: LogReader,
    /// Round and revision of the latest Combat's snapshot.
    snapshot: Option<(u32, u32)>,
}

impl Engine {
    /// # Safety
    /// `engine` is null or comes from `combat_odds_engine_new` and is not freed while the reference lives.
    unsafe fn from_ptr<'a>(engine: *const Engine) -> &'a Engine {
        unsafe { engine.as_ref() }.expect("engine is null")
    }

    fn log(&self) -> Result<MutexGuard<'_, Log>, String> {
        self.log
            .lock()
            .map_err(|_| "an earlier log line broke cinder's log reader".into())
    }
}

/// The result of an estimate, as the core reads it from JSON. The counts are numbers of simulations.
#[derive(Serialize, Default)]
#[serde(rename_all = "camelCase")]
struct Estimate {
    completed: u32,
    wins: u32,
    ties: u32,
    losses: u32,
    /// Wins that knock the opponent out.
    knocks_out: u32,
    /// Losses that knock us out.
    knocked_out: u32,
    /// The least damage that one of the losses does; 0 without any.
    least_loss: u16,
    /// The most damage that one of the losses does; 0 without any.
    worst_loss: u16,
    /// The Combat drew no randomness, so its single simulation is certain.
    exact: bool,
    /// What cinder can't model in the Combat.
    unsupported: Vec<BlamedCard>,
    /// Minions whose card isn't in the catalog.
    absent: Vec<BlamedCard>,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct BlamedCard {
    name: String,
    /// What the screen must call it instead, when the game hides it from us.
    on_screen: Option<&'static str>,
}

const HIDDEN_CARD: &str = "a hidden card";

/// What the game shows us of the opponents' side of a Combat.
#[derive(Clone, Copy, PartialEq)]
enum Shown {
    /// In Solo: everything is named but the secrets.
    AllButSecrets,
    /// In Duos, the Front board: its hero, minions, hero powers, trinkets, quests and Deity, but not the hand.
    Board,
    /// In Duos, the Reserve board.
    Nothing,
}

/// What to call an effect on screen instead of its name. It doesn't change once the Combat has revealed the card: the log tells it
/// before the client shows it.
fn on_screen(effect: &UnsupportedEffect, combat: &Combat, shown: Shown) -> Option<&'static str> {
    if effect.side == Some(CombatSide::Friendly) || effect.source == EffectSource::Anomaly {
        return None;
    }
    if is_hidden_secret(effect, combat) {
        return Some("a secret");
    }
    let is_shown = match shown {
        Shown::AllButSecrets => true,
        Shown::Board => is_on_board(effect, combat),
        Shown::Nothing => false,
    };
    (!is_shown).then_some(HIDDEN_CARD)
}

/// Whether an effect that is no secret belongs to what the opponents' hero and board show. What can't be placed doesn't.
fn is_on_board(effect: &UnsupportedEffect, combat: &Combat) -> bool {
    use EffectSource::*;
    match effect.source {
        Minion | MinionEnchantment | Hero | HeroPower | Trinket | Quest => true,
        // A quest or a Deity. An enchantment on a secret comes with this source too.
        Secret => combat.snapshot.iter().any(|snapshot| {
            let mut others = snapshot.opposing.other.iter();
            others.any(|entity| {
                entity.zone.as_deref() == Some("SECRET") && entity.card_id == effect.card_id
            })
        }),
        _ => false,
    }
}

/// A card's name: the catalog's, or for a card missing from it, the one in cinder's own table.
fn card_name<'a>(id: &str, cards: &'a [Card]) -> Option<&'a str> {
    find(cards, id)
        .map(|card| card.name.as_str())
        .or_else(|| relevance::lookup(id).map(|card| card.name))
}

/// The name to blame an effect by. cinder calls a card that its own table doesn't have by its ID, and an effect without
/// a card ID by its entity. One that has no name anywhere, or that the game marks as invisible, is an enchantment players
/// never see: the minion that carries it, or else the card that made it, stands for it.
fn blamed_name<'a>(effect: &'a UnsupportedEffect, combat: &Combat, cards: &'a [Card]) -> &'a str {
    let own_name = match effect.card_id.as_deref() {
        Some(id) if id == effect.name => card_name(id, cards),
        Some(_) => Some(effect.name.as_str()),
        None => None,
    };
    let card = effect.card_id.as_deref().and_then(|id| find(cards, id));
    let invisible = card.is_some_and(|card| {
        let mut mechanics = card.mechanics.iter();
        mechanics.any(|mechanic| mechanic == "ENCHANTMENT_INVISIBLE")
    });
    let carrier = effect.carrier.as_deref();
    own_name
        .filter(|_| !invisible)
        .or_else(|| carrier.map(|carrier| card_name(carrier, cards).unwrap_or(carrier)))
        .or_else(|| creator_name(effect, combat, cards))
        .unwrap_or(&effect.name)
}

/// The card that made an effect of ours that no minion carries. Not for the opponent's: a hidden secret could have made it.
fn creator_name<'a>(
    effect: &UnsupportedEffect,
    combat: &Combat,
    cards: &'a [Card],
) -> Option<&'a str> {
    if effect.side != Some(CombatSide::Friendly) {
        return None;
    }
    let ours = &combat.snapshot.as_ref()?.friendly;
    let worn = ours.player.iter().chain(&ours.hero);
    let mut effects = worn.flat_map(|e| &e.enchantments).chain(&ours.other);
    let creator = effects
        .find(|entity| entity.card_id == effect.card_id)?
        .tag_i64("CREATOR_DBID")?;
    cards
        .iter()
        .find(|card| i64::from(card.dbf_id) == creator)
        .map(|card| card.name.as_str())
}

/// Whether an effect that isn't ours is a secret of the opponent's. One that triggered counts too: the log tells it before the client shows it.
/// Other cards in the SECRET zone, such as quests and Deities, are in plain sight and don't have the SECRET tag.
fn is_hidden_secret(effect: &UnsupportedEffect, combat: &Combat) -> bool {
    let start = combat.start.as_ref();
    let snapshots = [
        combat.snapshot.as_ref(),
        start.and_then(|start| start.snapshot.as_ref()),
    ];
    snapshots
        .into_iter()
        .flatten()
        .flat_map(|snapshot| {
            snapshot
                .opposing
                .other
                .iter()
                .chain(&snapshot.unassigned_effects)
        })
        .any(|entity| {
            entity.zone.as_deref() == Some("SECRET")
                && entity.card_id == effect.card_id
                && (entity.card_id.is_none() || entity.tag("SECRET") == Some("1"))
        })
}

/// The catalog is sorted by card ID.
fn find<'a>(cards: &'a [Card], id: &str) -> Option<&'a Card> {
    let index = cards.binary_search_by_key(&id, |card| card.id.as_str());
    index.ok().map(|index| &cards[index])
}

/// Creates an engine from the bytes of a HearthstoneJSON cards.json and writes it to `engine`.
///
/// # Safety
/// `cards_json` points to `len` readable bytes; `engine` points to writable memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_engine_new(
    cards_json: *const u8,
    len: usize,
    engine: *mut *mut Engine,
) -> *mut c_char {
    guard(|| {
        let bytes = unsafe { bytes(cards_json, len) };
        let cards =
            bg_card_db::import_with_text_slice(bytes).map_err(|error| format!("{error:#}"))?;
        let out = unsafe { engine.as_mut() }.expect("engine out pointer is null");
        *out = Box::into_raw(Box::new(Engine {
            cards: cards.into_iter().map(|(card, _text)| card).collect(),
            log: Mutex::default(),
        }));
        Ok(())
    })
}

/// Feeds one Power.log line, without its line ending. Writes to `new_snapshot` whether it brings a new Combat,
/// at its first attack, or a better-known snapshot of the latest one.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new` and is not freed; `line` points to `len` readable bytes;
/// `new_snapshot` points to writable memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_feed(
    engine: *const Engine,
    line: *const u8,
    len: usize,
    new_snapshot: *mut bool,
) -> *mut c_char {
    guard(|| {
        let mut log = unsafe { Engine::from_ptr(engine) }.log()?;
        log.reader.ingest(unsafe { bytes(line, len) });
        let latest = log.reader.tracker.fights().last();
        let snapshot = latest.map(|combat| (combat.round, combat.lookahead_revision));
        *unsafe { new_snapshot.as_mut() }.expect("new_snapshot out pointer is null") =
            snapshot.is_some() && snapshot != log.snapshot;
        log.snapshot = snapshot;
        Ok(())
    })
}

/// Simulates the latest Combat from its first-attack snapshot, and writes the result to `estimate` as JSON.
/// In Duos the Reserve boards are taken as the log has told them so far; it is an error when a board is missing.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new` and is not freed; `estimate` points to writable memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_estimate(
    engine: *const Engine,
    estimate: *mut *mut c_char,
) -> *mut c_char {
    guard(|| {
        let engine = unsafe { Engine::from_ptr(engine) };
        let cards = &engine.cards;
        // The boards are copied out, so that lines can be fed while the simulations run.
        let log = engine.log()?;
        let result = if log.reader.is_duos() {
            let boards = log.reader.duos_boards();
            drop(log);
            let boards = boards.ok_or("the log doesn't give the Combat's four boards")?;
            let [ours, theirs] = &boards.reserves;
            let combats = [
                (&boards.fronts, Shown::Board),
                (ours, Shown::Nothing),
                (theirs, Shown::Nothing),
            ];
            estimate_combat(&combats, cards, |settings| {
                observed::estimate_duos_boards(&boards, cards, settings)
                    .map(|estimate| (estimate.simulation, estimate.unsupported_effects.into()))
            })?
        } else {
            let combat = log.reader.tracker.fights().last().cloned();
            drop(log);
            let combat = combat.ok_or("no Combat yet")?;
            estimate_combat(&[(&combat, Shown::AllButSecrets)], cards, |settings| {
                observed::estimate(&combat, cards, settings)
                    .map(|estimate| (estimate.simulation, vec![estimate.unsupported_effects]))
            })?
        };
        let json = serde_json::to_string(&result).map_err(|error| error.to_string())?;
        *unsafe { estimate.as_mut() }.expect("estimate out pointer is null") = c_string(&json);
        Ok(())
    })
}

/// `combats` together hold all the Combat's boards, and `simulate` gives what cinder can't model in each.
fn estimate_combat<E: Display + Send>(
    combats: &[(&Combat, Shown)],
    cards: &[Card],
    simulate: impl FnOnce(Settings) -> Result<(Simulation, Vec<Vec<UnsupportedEffect>>), E> + Send,
) -> Result<Estimate, String> {
    let absent: Vec<_> = combats
        .iter()
        .flat_map(|(combat, shown)| {
            let theirs = (*shown == Shown::Nothing).then_some(HIDDEN_CARD);
            let opposing = combat.opposing.iter().map(move |minion| (minion, theirs));
            let friendly = combat.friendly.iter().map(|minion| (minion, None));
            friendly.chain(opposing)
        })
        .map(|(minion, on_screen)| (minion.card_id.as_deref(), on_screen))
        .filter(|(id, _)| id.and_then(|id| find(cards, id)).is_none())
        .map(|(id, on_screen)| BlamedCard {
            name: id
                .map_or("Unknown card", |id| card_name(id, cards).unwrap_or(id))
                .to_owned(),
            on_screen,
        })
        .collect();
    let settings = Settings {
        iterations: 10_000,
        seed: 1,
        time_budget: Some(Duration::from_secs(3)),
        precision: None,
    };
    let (simulation, unsupported) = match run_in_live_pool(|| simulate(settings)) {
        Ok(result) => result,
        // cinder refuses a minion whose Tier neither the log nor the catalog gives: its card is the one to blame.
        Err(_) if !absent.is_empty() => {
            return Ok(Estimate {
                absent,
                ..Estimate::default()
            });
        }
        Err(error) => return Err(format!("{error:#}")),
    };
    Ok(Estimate {
        completed: simulation.completed,
        wins: simulation.wins,
        ties: simulation.ties,
        losses: simulation.losses,
        knocks_out: simulation.lethal,
        knocked_out: simulation.death,
        // From the most damage we take to the most we do.
        least_loss: simulation
            .damage
            .distribution
            .iter()
            .rfind(|bin| bin.damage < 0)
            .map_or(0, |bin| bin.damage.unsigned_abs()),
        worst_loss: simulation.worst_loss_damage.map_or(0, i16::unsigned_abs),
        exact: simulation.exact,
        unsupported: combats
            .iter()
            .zip(&unsupported)
            .flat_map(|((combat, shown), effects)| {
                effects.iter().map(|effect| BlamedCard {
                    name: blamed_name(effect, combat, cards).to_owned(),
                    on_screen: on_screen(effect, combat, *shown),
                })
            })
            .collect(),
        absent,
    })
}

/// How the latest Combat really ended, as the log tells. For the console's odds check only: the client shows it later.
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct ObservedResult {
    turn: u32,
    /// Damage to the opponent's hero; negative when ours took it, 0 for a tie.
    damage: i16,
    /// The damage knocked the hero that took it out of the Game.
    loser_knocked_out: bool,
}

/// Writes how the latest Combat really ended to `result` as JSON: null while it isn't over, or when the log doesn't tell.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new` and is not freed; `result` points to writable memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_observed_result(
    engine: *const Engine,
    result: *mut *mut c_char,
) -> *mut c_char {
    guard(|| {
        let log = unsafe { Engine::from_ptr(engine) }.log()?;
        let observed = log.reader.tracker.fights().last().and_then(observed_result);
        let json = serde_json::to_string(&observed).map_err(|error| error.to_string())?;
        *unsafe { result.as_mut() }.expect("result out pointer is null") = c_string(&json);
        Ok(())
    })
}

fn observed_result(combat: &Combat) -> Option<ObservedResult> {
    let damage = combat.observed_damage.filter(|_| combat.combat_resolved)?;
    let loser = if damage < 0 {
        combat.setup.friendly
    } else {
        combat.setup.opposing
    };
    Some(ObservedResult {
        turn: combat.round,
        damage,
        // A player already out of the Game has no health left, and can't be knocked out again.
        loser_knocked_out: damage != 0
            && loser
                .effective_health
                .is_some_and(|health| damage.unsigned_abs() >= health),
    })
}

/// Frees an engine; null is ignored.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new`, is not freed yet and is not in use.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_engine_free(engine: *mut Engine) {
    // A panic while freeing can only leak the engine, so it is swallowed.
    let _ = catch_unwind(AssertUnwindSafe(|| {
        if !engine.is_null() {
            drop(unsafe { Box::from_raw(engine) });
        }
    }));
}

/// Frees a string returned by an entry point; null is ignored.
///
/// # Safety
/// `string` is null or comes from an entry point and is not freed yet.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_string_free(string: *mut c_char) {
    let _ = catch_unwind(AssertUnwindSafe(|| {
        if !string.is_null() {
            drop(unsafe { CString::from_raw(string) });
        }
    }));
}

/// The caller's bytes; `data` may be null when there are none.
///
/// # Safety
/// `data` points to `len` readable bytes that outlive the slice.
unsafe fn bytes<'a>(data: *const u8, len: usize) -> &'a [u8] {
    if len == 0 {
        return &[];
    }
    assert!(!data.is_null(), "input is null");
    unsafe { std::slice::from_raw_parts(data, len) }
}

fn c_string(text: &str) -> *mut c_char {
    CString::new(text.replace('\0', " "))
        .unwrap_or_default()
        .into_raw()
}

/// Runs `body`, turning its error or panic into an error message for the caller; null means success.
fn guard(body: impl FnOnce() -> Result<(), String>) -> *mut c_char {
    let error = match catch_unwind(AssertUnwindSafe(body)) {
        Ok(Ok(())) => return null_mut(),
        Ok(Err(error)) => error,
        Err(panic) => {
            let message = panic
                .downcast_ref::<&str>()
                .map(|s| s.to_string())
                .or_else(|| panic.downcast_ref::<String>().cloned());
            format!("panic: {}", message.unwrap_or_default())
        }
    };
    c_string(&error)
}
