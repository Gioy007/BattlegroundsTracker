# Combat odds come from cinder's simulator, vendored under GPL-3.0-or-later

Combat odds need a combat simulator that knows the current card pool, and in Hearthstone's card data most combat effects exist only as text. About 95–99 of the 279 pool minions need their own code, plus Hero Powers and Deities, and Season 15 alone added 17 of those minions. The only open simulator that keeps up with the pool is cinder-hs's `bg-sim-core`, written in Rust under GPL-3.0-or-later.

So we vendor three of its crates, pinned to one commit, and call them as a native library: `bg-sim-core`, `bg-card-db`, and `bg-state-engine`, which `bg-sim-core` depends on. To allow that, this repo is relicensed GPL-3.0-or-later. cinder's own Power.log reader builds both boards at the Combat's first attack, after Start of Combat has resolved, which leaves the per-card work with cinder.

Two rules come with the vendored code:
- Opponent secrets that the log reveals feed the simulation but are never shown. cinder blanks a secret's card id until the secret is revealed, so our copy is patched to keep it. That patch, like every change we make to cinder, is listed beside the vendored code.
- The vendored code runs only after it has been read and found to do pure computation. Every update is reviewed as a diff before it runs.

## Considered Options

- **cinder's command line as a separate program.** It would have kept the licence free, but:
  - the command line isn't in cinder's releases;
  - `verify-combat` re-reads the whole log and simulates every Combat;
  - `simulate` takes effects rather than card ids, so we would have redone the card work ourselves.
- **Our own C# engine.** Its licence is clean and we would know every line, but it would take months to reach Bob's Buddy's coverage, and every new combat card would be our work forever.
- **A port of Firestone's last MIT-declared simulator.** It predates Season 15, and the MIT grant was only a `package.json` field that the author later withdrew.

## Consequences

- The build needs a Rust toolchain, on the developer's machine and in CI.
- Code that depends on cinder must be GPL-compatible. UnitySpy's MIT licence already is.
