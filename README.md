# Battlegrounds Tracker

An overlay for Hearthstone Battlegrounds on Windows, for Solo and Duos. It draws over the game:

- **Combat odds:** your chances, or your team's, to win, tie or lose each Combat, and to knock out or be knocked out, and the most damage a loss can do, once the Combat has started.
- **Tier list:** the minions and Tavern spells of this Game, by Tier, Tribe and keyword. Pin the cards, the Tribes, the Comps or the keywords you look for, and the overlay frames their Tier in gold in the shop until the Game ends. A dashed frame is for a Comp's Support cards and for those that only interact with a keyword, as Brann Bronzebeard does with Battlecry. An open list folds away during a Combat and comes back with the shop.
- **Comps:** those you can go for in this lobby, with their Core cards, their Support cards, how to play them and when to commit. They are [HSReplay's comp guides](https://hsreplay.net/battlegrounds/comps/).
- **Hero tips:** while you pick a hero, how to play each one you can pick, under its Reroll button. Your own hero's stays in the Tier list's Hero tab for the whole Game, with the cards it names. They are JeefHS's hero guides on HSReplay.
- **Suggested Comps:** while you buy, up to three Comps that the cards on your board and in your hand are closest to, taking turns in the bottom right corner, each with a line on what it is about. The cards you have are in colour, the ones to look for are dimmed. Click one to pin it.
- **Last-seen boards:** hover a portrait on the leaderboard to see the board that player had when you last met them.
- **Counters:** the bonuses you have built up, such as those of your Tavern spells and your Tribes, growing live during a Combat, and next turn's Gold. In Duos, your teammate's while their board is on screen.
- **Turn, APM and Rating** during the Game, and between Games your **Session**: the Games of the last 12 hours with their Placement, Rating change and Final board.

## Install

1. Download [BattlegroundsTracker-Setup.exe](https://github.com/Gioy007/BattlegroundsTracker/releases/latest/download/BattlegroundsTracker-Setup.exe) and run it. It needs 64-bit Windows 10 or later and Hearthstone already installed, but no administrator rights.
2. Windows may say that it protected your PC, because the installer has no paid signature. Choose **More info**, then **Run anyway**.
3. Restart Hearthstone if it was open, and start **Battlegrounds Tracker** from the Start menu. From then on it starts with Windows. The overlay shows up only over the game.

The tracker has no window: right-click its star next to the clock to hide panels, keep it from starting with Windows, see its version or quit (**Exit**). It updates itself: it downloads each new release and installs it while no game is on, without asking. Your saved Games stay when you update or uninstall.

## What it does on your PC

- It reads the log that Hearthstone writes, and your Rating, the lobby's Tribes and, in Duos, whose board you are looking at from the game's memory. It only reads: it never changes the game or plays for you. When a Hearthstone update keeps it from reading your Rating or the Tribes, the star's menu says so.
- The installer turns that log on in two settings files, `%LOCALAPPDATA%\Blizzard\Hearthstone\log.config` and `client.config` in Hearthstone's folder. They stay after you uninstall. You can untick this step if another deck tracker has already done it.
- It downloads card data and pictures from [HearthstoneJSON](https://hearthstonejson.com) and, when a Game starts or you open the Comps, the Comps and the Hero tips from HSReplay, each at most once a day. Once an hour it asks GitHub whether there is a new release of the tracker. It sends nothing about you or your Games.
- Your finished Games are saved in `%LOCALAPPDATA%\BattlegroundsTracker\games`.

## Build it yourself

You need the .NET 10 SDK, and Rust stable with the MSVC build tools:

```
dotnet run --project src/BgTracker.App
```

More in [docs/agents/running.md](docs/agents/running.md).

## Licence

GPL-3.0-or-later: see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

This is a fan project. It is not made or endorsed by Blizzard Entertainment; Hearthstone and its card art belong to Blizzard.
