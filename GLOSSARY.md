# Battlegrounds Tracker

A personal tracker for Hearthstone Battlegrounds that follows the game's log while you play and keeps your own history and statistics.

## Language

**Game**:
A single Battlegrounds match, from hero pick to final **Placement**, played in one **Mode**. Only games seen through to the end count.
_Avoid_: Match, partita, run

**Mode**:
The queue a **Game** was played in: Solo or Duos. Each mode has its own leaderboard, so their results are never mixed.
_Avoid_: Game type, format

**Placement**:
Where you finished a **Game**: 1 to 8 in Solo, 1 to 4 (per team) in Duos.
_Avoid_: Position, rank, posizione

**Combat**:
The fight between your board and one opponent's board at the end of each recruit turn. In Duos it is one fight between two teams, each with a **Front board** and a **Reserve board**.
_Avoid_: Battle, fight, round

**Front board**:
The board a team starts a Duos **Combat** with. It can be either teammate's.
_Avoid_: First board, lead board

**Reserve board**:
The other teammate's board in a Duos **Combat**. It takes over when the **Front board** falls, or else only adds its damage at the end.
_Avoid_: Second board, backup, partner's board

**Last-seen board**:
An opponent's board as it stood at your most recent **Combat** against them, with the size of their **Deity**. In Duos, only a board that entered the Combat counts.
_Avoid_: Ghost board, opponent history

**Final board**:
Your minions as the last **Combat** of a **Game** began.
_Avoid_: End board, winning lineup

**Combat odds**:
Your chances to win, tie or lose a **Combat**, and for each side to be knocked out of the **Game** by it, with the least and the most damage a loss does in the simulations, known only once that Combat has started. In Duos the sides are the two teams, so the odds are your team's.
_Avoid_: Simulation, prediction, Bob's Buddy

**Rating**:
Your Battlegrounds score in one **Mode**, as the game shows it; Solo and Duos each have their own.
_Avoid_: MMR, rank, ELO

**Session**:
The **Games** you played in the last 12 hours, with your **Rating** at their start and now, per **Mode**.
_Avoid_: Run, streak, today

**Action**:
A single move you make during a recruit turn: buy, sell, play, refresh, freeze, tier up, hero power, reposition, a minion's Activate power or, in Duos, a pass to your teammate.
_Avoid_: Click, input, move

**APM**:
**Actions** per minute of recruit time in a **Game**; time spent in **Combat** does not count.
_Avoid_: Speed, actions per minute of game

**Counter**:
A value a player's cards build up over a **Game**, such as the bonus of their Blood Gems or their free Refreshes. It grows during a **Combat** too, but only by what lasts: a bonus that ends with the Combat is not part of it. In Duos your teammate has their own.
_Avoid_: Buff tracker, stat, widget

**Hero tip**:
What a guide's author advises for playing a hero, in a few sentences that may name cards to look for.
_Avoid_: Hero guide, hint, hero stats

## Minions

**Shop**:
What Bob offers you in a recruit turn: minions and **Tavern spells**.
_Avoid_: Tavern, Bob's board, store

**Tier list**:
The minions and **Tavern spells** the **Shop** can offer in a **Game**, picked by **Tier**, **Tribe** and **Keyword**.
_Avoid_: Minion browser, card list, pool

**Comp**:
A plan for a strong board, usually around one **Tribe**: its **Core cards**, its **Support cards**, how to play it and when to commit to it.
_Avoid_: Build, composition, strategy

**Suggested Comp**:
A **Comp** the overlay proposes during a **Game**, because you already have at least two of its cards, one of them a **Core card**, on your board or in your hand.
_Avoid_: Advice, recommended build, detected comp

**Core card**:
A card that a **Comp** is built around.
_Avoid_: Key card

**Support card**:
A card that helps a **Comp** without being one of its **Core cards**.
_Avoid_: Addon, enabler

**Grade**:
How strong a **Comp** is held to be, from S, the best, downwards.
_Avoid_: Tier, rating, power level

**Pinned card**:
A card you marked, on its own or through its **Tribe**, a **Comp** or a **Keyword**, so that the overlay frames its **Tier** in gold whenever the **Shop** offers it: with a dashed frame when it is only a pinned Comp's **Support card**, or only interacts with a pinned Keyword. Pins last until the **Game** ends.
_Avoid_: Favourite, wish list

**Tier**:
The tavern level, 1 to 7, that decides which minions and **Tavern spells** the shop can offer; also the level a card belongs to.
_Avoid_: Tavern tier, tech level, level

**Tavern spell**:
A spell the shop offers alongside minions, belonging to a **Tier** like they do.
_Avoid_: Shop spell, BG spell

**Tribe**:
A minion type that can make up a lobby, such as Beast, Mech or Undead.
_Avoid_: Race, minion type, subset

**Keyword**:
A named ability, such as Battlecry, Rally or Divine Shield, that a card has or only interacts with: Brann Bronzebeard has no Battlecry but interacts with it.
_Avoid_: Mechanic, ability, tag

**Lobby tribes**:
The five **Tribes** whose minions can appear in a given **Game**.
_Avoid_: Available races, active tribes

**Golden**:
The upgraded version of a minion you get by combining three copies of it.
_Avoid_: Premium, tripled, gold

**Deity**:
The Old God of a lobby with Aberrations: each player's own grows over the **Game** from 1/1.
_Avoid_: Old God, C'Thun
