# Coding standards

These are the judgement calls a reviewer checks. Mechanical rules are enforced elsewhere: by `scripts/check-repo.sh` and by the build, which treats warnings as errors.

## Language

- **English everywhere in the repo:** code, strings, comments, file names, JSON fields and docs.
- **Domain terms:** name domain things with the terms in GLOSSARY.md.
  - A word the glossary lists under "avoid" is fine only where it names an outside format, such as TAG_RACE, `BACON_SUBSET_` or cards.json's `races`.
  - A new domain word goes into GLOSSARY.md, through `/domain-modeling`.

## Known limits

- **Form:** a shortcut with a known limit carries `// shortcut: <the limit>, <when to upgrade>`. `scripts/check-repo.sh` checks only the comma.
- **Trigger:** the "when to upgrade" part names something you can observe, such as "when a hover picks the wrong portrait". "If that matters" doesn't count.

## Tracker core

- **Where behaviour lives:** in `BgTracker.Core`.
- **How it is tested:** at the tracker's boundary. Log lines, card data, memory readings and the clock go in; `Game` and `History` state come out.
  - Use `tests/BgTracker.Tests/TestHelpers.cs` (`Replay`, `CardsFixture`, `ScriptedMemory`, `ScriptedOddsEngine`).
  - Fixtures are synthetic.
- **Memory reading stays read-only (ADR 0002):** no writes, no injection, no hooks. A failed read leaves the value unknown, and everything else keeps working.

## Overlay

- **One file per panel:** each panel is its own file in `src/BgTracker.App`. It is hooked in with one property in `OverlayWindow`, its name in `OverlayWindow.Panels` and one line in `Program.cs`.
- **Click-through:** `OverlayWindow` owns the only click-through rule. A panel that takes clicks gives itself a Background. A panel that only shows information sets `IsHitTestVisible = false`.
- **Testable logic:** decisions worth testing, such as layout maths or visibility, live in a pure function in the core, as in `LeaderboardLayout` and `OverlayVisibility`.
