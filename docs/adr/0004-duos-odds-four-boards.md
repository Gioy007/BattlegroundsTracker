# Duos Combat odds come from our own patch of cinder, and use boards not shown yet

A Duos Combat is decided by four boards, and the log holds all of them at the first attack, before the client has shown the Reserve boards. cinder's own Duos support never finds a Reserve board in real logs and called every Combat of ours unsupported (128 of 128), so we extend our vendored copy to fight four whole boards, without waiting for upstream. The odds use everything the log has by then, hidden or not, as they already do for secrets (ADR 0003): without the Reserve boards they are worse than always predicting the average.

In return, the overlay must not give away what the client hasn't shown:
- A card on the opponents' Reserve board or in an opponent's hand is only "a hidden card" when it makes a Combat unsupported.
- The odds appear once, after the same short wait in every Duos Combat, and never change. Whether a Reserve board had to take over hints at the result.

The measurements are in [duos_combat_odds.md](../../research_notes/Combat%20odds%20engine/duos_combat_odds.md).

## Considered Options

- **Wait for cinder to support it.** That would keep our patch small, but nothing upstream was working on Duos when we decided.
- **Partial odds first, completed later, as Bob's Buddy does.** Odds from the Front boards alone are useless, and seeing them change would reveal that a Front board fell.
- **Reserve boards only as copied at the start of the Combat.** It needs no wait, but it is less accurate: a Brier score of 0.075 against 0.066 for wins, and 0.096 against 0.086 for losses.

## Consequences

- The patch is several hundred lines, against a handful for Solo, so every cinder update has to be merged with it as well as read.
- cinder updates come with their own card fixes, so putting the merge off costs supported Combats, in Duos more than in Solo: four boards have more cards to support than two.
