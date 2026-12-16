# One JSON file per game instead of SQLite

Each completed Game is stored as its own JSON file under `%LOCALAPPDATA%\BattlegroundsTracker\games\`, and statistics are computed in memory by loading them all. A personal tracker records a few hundred games a year, so SQLite would add a dependency and a schema to migrate with no benefit; plain files are readable, trivially backed up and deleted.

## Considered Options

- **SQLite** (the original research plan): worth revisiting only if loading every file at startup becomes noticeably slow, which at this volume means many thousands of games.
