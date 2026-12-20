//! The tracker's bridge to cinder-hs's combat simulator, behind a C interface for the core's P/Invoke.
//!
//! Every entry point catches panics: a failure comes back as an error message, never as a crash.
//! An entry point returns null on success, or an error message (UTF-8, NUL-terminated)
//! that the caller frees with `combat_odds_error_free`.

use std::ffi::{CString, c_char};
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::ptr::null_mut;

/// cinder's catalog of Battlegrounds cards, built in memory from a cards.json.
pub struct Engine {
    cards: Vec<bg_card_db::Card>,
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
        assert!(!cards_json.is_null() || len == 0, "cards.json is null");
        let bytes = if len == 0 {
            &[]
        } else {
            unsafe { std::slice::from_raw_parts(cards_json, len) }
        };
        let cards =
            bg_card_db::import_with_text_slice(bytes).map_err(|error| format!("{error:#}"))?;
        let out = unsafe { engine.as_mut() }.expect("engine out pointer is null");
        *out = Box::into_raw(Box::new(Engine {
            cards: cards.into_iter().map(|(card, _text)| card).collect(),
        }));
        Ok(())
    })
}

/// Writes how many Battlegrounds cards the engine's catalog holds to `count`.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new` and is not freed; `count` points to writable memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_card_count(
    engine: *const Engine,
    count: *mut i32,
) -> *mut c_char {
    guard(|| {
        let engine = unsafe { engine.as_ref() }.expect("engine is null");
        *unsafe { count.as_mut() }.expect("count out pointer is null") = engine.cards.len() as i32;
        Ok(())
    })
}

/// Frees an engine; null is ignored.
///
/// # Safety
/// `engine` is null or comes from `combat_odds_engine_new` and is not freed yet.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_engine_free(engine: *mut Engine) {
    // A panic while freeing can only leak the engine, so it is swallowed.
    let _ = catch_unwind(AssertUnwindSafe(|| {
        if !engine.is_null() {
            drop(unsafe { Box::from_raw(engine) });
        }
    }));
}

/// Frees an error message returned by an entry point; null is ignored.
///
/// # Safety
/// `error` is null or comes from an entry point and is not freed yet.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn combat_odds_error_free(error: *mut c_char) {
    let _ = catch_unwind(AssertUnwindSafe(|| {
        if !error.is_null() {
            drop(unsafe { CString::from_raw(error) });
        }
    }));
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
    CString::new(error.replace('\0', " "))
        .unwrap_or_default()
        .into_raw()
}
