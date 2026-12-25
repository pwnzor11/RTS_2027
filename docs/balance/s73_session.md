# Session 73 balance notes (2026-12-24/25): an AI that uses everything, and Mountains and Ash Plains at tiers 4-5
The AI got support crews, a wider choice of units and structures (D-452), and stopped freezing (D-454). That moved the balance, so every pairing of tiers 2-5 was measured again and the settings adjusted (D-453).
Unless noted: map size 96, 2 players, 30 000 ticks (25 min), starts swapped, first side's wins plus half the draws in %. "Classic" is layout 1 (the default map style), "Zoned" layout 2 (opt-in).

## 1. What no AI ever built
A count over about 24 000 AI games of sessions 70-72: **17 unit types and 13 structures** (walls and gates aside) were never built by any side at any tier. Now every one of them turns up, two of them seldom: the Launch only when the enemy has
submarines, the Ironbound rarely. Left out on purpose: walls, gates and bunkers (they block the AI's own traffic) and the Bore Head upgrade. Tier 1 gets no support crews and no wider roster.
- With the new keys off, games are identical to the old build (4 pairings, 16 games each, same result and length).
- The Bore (one a game) does no harm: four rows read 31 / 28 / 22 / 53 with it and 31 / 25 / 25 / 56 without.
- Tier by tier (12 games each): the higher tier wins everywhere, except Directorate 3 v Directorate 2 at 46 %.

## 2. Result: shipped settings on fresh seeds
@@TABLE@@

## 3. Mountains and Ash Plains, tiers 4-5
Share of games the Expedition's opponent won (Classic, both maps together):
@@MA@@
**Cause:** these maps have only strips of sea. The Expedition's tier 4-5 build order spends about a third of its money on Quay, Shipyard, Drydock and ships that cannot reach the enemy base. **Fix:** no fleet there against the other three factions; a second Hover Yard and Billet instead,
then a cash reserve or an early army cap per pairing. The fleet later in the order was no better; switching the ships off but keeping the buildings still lost 72-92 %.

## 4. Directorate v Expedition: why a third of the games did not end
**Two causes, neither of them a balance fault:**
1. **The clock of the test.** Our runs stop at 30 000 ticks. On Rust Belt and Glass Coast 34 % of the tier 4-5 games were undecided by then (Glass Coast 33 of 64), but half of those finish by 60 000. The real game has no limit.
2. **A winner that did not finish.** (a) A side over its supply cap stopped buying: one held 28 000 credits and bought nothing for 44 000 ticks, because its build order waited for a harvester that the full supply cap refused. Fixed (D-454).
   (b) On Glass Coast the Expedition calls a wave home as soon as it is below 85 % health (`retreat_floor_pct = 85`); against a beaten Directorate it did so more than 40 times in one game.

After the fixes, 24 % of the Glass Coast games are undecided at 30 000 ticks and **3 of 80 (4 %) at 60 000** (before: 17 of 64 on Glass Coast). Options for the rest, Glass Coast, tiers 4-5, 80 games each:
| Option | Undecided at 30 000 | Undecided at 60 000 | Side effect |
|---|---|---|---|
| (a) Leave it (**shipped**) | 19 | 3 | none |
| (b) `finish_beaten = 1`: no turning back once the enemy has no army left | 15 | 2 | none seen |
| (c) The Expedition retreats later (`retreat_floor_pct` 85 to 60) | 20 | 0 | Directorate 5 wins 28 instead of 38 % |
| (b) and (c) | 20 | 1 | as (c) |
| (d) A beaten AI surrenders | not built | | ends such games at once, but the player loses the last assault |

Recommendation: (a), or (b) if AI games drag on when you watch them. Question Q-s73-1.

## 5. What the screens showed
- `unit_reserve` moves the Authority, the Directorate and the Expedition smoothly; the Left Behind hardly reacts to it and needs an early `army_cap`.
- Some Zoned values of session 72 changed again, because the wider roster moved those rows (for example the Left Behind 3 against the Expedition: early cap until tick 3000, was 4500).
- Campaign walks with the mission AI on (240 = 48 missions, 5 tiers): all 144 of tiers 1-3 won; 36 of the 96 of tiers 4-5 are not won by the walk script (measured only, D-420).
