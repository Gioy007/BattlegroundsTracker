# Running the tracker

## Setup

Once per clone, turn on the repo's pre-commit check (`scripts/check-repo.sh`): `git config core.hooksPath .githooks`.

Building needs the .NET 10 SDK and Rust stable 1.95 or later, with the MSVC build tools. `dotnet build` runs `cargo build --release --locked` on `native/`, the combat odds bridge over the vendored cinder-hs crates, and copies `combat_odds.dll` next to the app, console and test outputs. Read `native/cinder-hs/README.md` before changing anything under `native/`.

## Commands

- Overlay app: `dotnet run --project src/BgTracker.App`. It has no window of its own; quit from its tray icon (Exit).
- Console, for developers: `dotnet run --project src/BgTracker -- <path to Power.log>` replays a saved log and prints what the tracker sees, with the Combat odds of every Combat, Solo or Duos, or why there are none. Without a path it follows the live log. It never saves Games.
- Odds check, for developers: `dotnet run --project src/BgTracker -- --check-odds <Power.log>...` replays saved logs and prints every Combat's odds next to how it really ended. Solo and Duos each have their own list and summary over all the logs: how many Combats had odds, the cards to blame for the rest, and the Brier scores with calibration buckets. Those cards have their real names, even the ones that the game hides and the overlay calls "a secret" or "a hidden card". It never saves Games.
- Offscreen render: `dotnet run --project src/BgTracker.App -- --render <Power.log> <out.png> [--line N] [--tier T] [--tribes T] [--comps C] [--keywords K] [--hero 1] [--card C] [--pin P] [--board S] [--game G]`. It draws the overlay at 1920x1080 into a PNG without showing a window.
  - It shows the state after line N, or at the end of the log by default. The end of an earlier launch's log is between Games: give a line number to see its last Game.
  - Like the live overlay, it shows what the client has shown by that line: a Combat's end comes with its PowerTaskList lines.
  - It runs the real combat odds engine, so the latest Combat odds show from that Combat's first attack on, in Duos a quarter of a second later.
  - `--tribes T`, `--comps C` and `--keywords K` open that tab and its entry with that number from the top, or only the tab when there is none there (99). `--hero 1` opens your hero's tab.
  - `--pin P` pins the shop's card P, counted from the left, and the open Comp too.
  - `--tier T` opens Tier T's list, and `--card C` shows the whole picture of its card C, counted from 1 at the top.
  - `--board S` shows the Last-seen board of leaderboard portrait S, counted from 1 at the top.
  - Between Games it shows the Session panel; `--game G` shows the Final board of the Session's Game G, 1 being the latest.
  - It uses only cached card data and guides, never reads memory and never saves Games. Card pictures missing from the cache are downloaded.
  - Write the PNG outside the repo, because it can show real names.

## Releasing

Push a tag such as `v0.2.0` on `main`, with the user's go-ahead: CI builds the installer, tries it and publishes it as a GitHub release, which the README's download link then points to. The tag is the only place that holds the version.

Every installed tracker finds the new release within an hour and installs it as soon as no game is on (ADR 0005), the user's own included: a release is live on their PC without anything more. A copy run from the source folder never updates itself. After a release, CI on `main` proves the update: its build is version 0.0.0 and updates itself to the latest release.

Every other push builds and tries the installer too (`scripts/package.sh`, `scripts/installer.iss`), and keeps it as the CI run's `installer` artifact. Leave the building to CI: this PC has no Inno Setup.

## The user's machine

The tracker runs where the user plays Hearthstone, often while they are playing. Look at the overlay without touching their screen:

- Leave the game's window, input and focus to the user, and leave Hearthstone for the user to start.
- To see the UI, use the offscreen render (above) rather than opening windows.
- When only a live run can answer a question, run the app briefly. Stop that process by its id as soon as you are done.
- Whatever needs the live game, hand it to the user as a manual checklist.

## Real data

- **Logs:** `<install>\Logs\Hearthstone_<launch date>\Power.log`, one folder per game launch. When Hearthstone closes, Hearthstone Deck Tracker, if it runs, renames it `Power_old.log`. `PowerLog.LogsDir()` finds the install folder in the registry.
  - The logs hold real BattleTags. Commit only synthetic excerpts with placeholders such as `Me#1234`. `scripts/check-repo.sh` rejects anything that looks like a real one.
- **`%LOCALAPPDATA%\BattlegroundsTracker\games\`:** the user's saved Games (ADR 0001). Only the app writes there; tests use a temporary folder.
- **`%LOCALAPPDATA%\BattlegroundsTracker\cards\`:** the cached `cards.json`, as `latest.json`. Safe to read. `art\` next to it holds the card pictures, `updates\` the installer of an update until it runs, and `settings.json` the panels the user hid: leave that one alone.
