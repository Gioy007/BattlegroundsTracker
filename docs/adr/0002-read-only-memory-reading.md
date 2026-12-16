# Read the game's memory, read-only and isolated

Rating and Lobby tribes at hero pick are not in Power.log, so the tracker reads them from Hearthstone's process memory, as Hearthstone Deck Tracker does, using Firestone's MIT-licensed UnitySpy reader. Reading is strictly read-only (no injection, hooks or writes), which keeps it in the "passive tool" category trackers have used for years, though it goes against the letter of Blizzard's EULA. The reader broke twice in 2026 (64-bit client, Unity 6), so it lives in its own module: when it fails, every log-based feature keeps working.

## Considered Options

- **Log only**: no Rating at all, and Lobby tribes only once their minions have shown up in the shop (by turn 2 in our logs). Rejected because the goal is feature parity with Hearthstone Deck Tracker.
