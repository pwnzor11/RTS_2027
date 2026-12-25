# Session 74 balance notes (2026-12-25): surrender, walls, the whole tech tree, ore back after 5 minutes
Unless noted: map size 96, 2 players, 30 000 ticks (25 min), starts swapped, first side's wins plus half the draws in %. "Classic" is layout 1 (the default map style), "Zoned" layout 2 (opt-in).

## 1. When a beaten AI gives up (D-456)
640 games (tiers 1, 3 and 5, three maps, up to 60 000 ticks) were played with the surrender switched off and every side's army, money and base noted each 10 seconds; the rules were then tried on those notes.
| Rule | Sides that gave up but would have won | Endless games settled (of 14) |
|---|---|---|
| Beaten 30 s, broke 3 min | 1 | 10 |
| Beaten 45 s, broke 2 min | 2 | 10 |
| **Beaten 60 s, broke 3 min (shipped)** | **0** | **10** |
| Beaten 60 s, broke 4 min | 0 | 10 |

It acts in about 37 % of the games, a minute before the end in the middle case and almost 7 minutes before it in the longest tenth. In the rest the loser falls too quickly to give up. The other four are fights in which both sides still have an army.

## 2. What the AI uses now (D-457, D-458)
Averages a game and side, tiers 2-5 (80 to 390 games a cell):
| Faction | Upgrades researched (of) | Wall and gate pieces |
|---|---|---|
| Authority | 4.8 to 6.3 (7) | 6 to 10 |
| Directorate | 4.5 to 5.9 (7) | 3 to 12, and one Bore whose Hatch becomes a Bore Head |
| Left Behind | 5.6 to 5.8 (6) | 10 to 13 |
| Expedition | 3.7 to 5.7 (8), before: none | has no wall pieces |

Still seldom or never: the Expedition's Launch and Sonar Picket (they answer submarines, which only another Expedition has), its Carrier and Skyhook (dear and late). Tier 1 builds no walls and researches nothing.

## 3. Ore back after 5 instead of 20 minutes (D-459)
Session 59 had found this setting to move one pairing by 31 points. With today's AI, 33 of the 48 pairings of tiers 2-5 stayed inside 35-65 %; the Authority and the Left Behind gained most, the Directorate lost most. 21 pairings (one of them at tier 1) got new army caps or
cash reserves (D-460, lines `# (tune) S74 D-460`). The Bore was tested as the cause of the Directorate's losses: no difference with or without it.

## 4. Result: shipped settings on fresh seeds
@@TABLE@@

## 5. Directorate v Expedition to 50 minutes
@@DE@@

## 6. Campaign
@@WALK@@
