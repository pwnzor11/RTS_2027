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
Session 59 had found this setting to move one pairing by 31 points. With today's AI, 33 of the 48 pairings of tiers 2-5 stayed inside 35-65 %; the Authority and the Left Behind gained most, the Directorate lost most. 22 pairings (one of them at tier 1) got new army caps or
cash reserves (D-460, lines `# (tune) S74 D-460`). The Bore was tested as the cause of the Directorate's losses: no difference with or without it.

## 4. Result: shipped settings on fresh seeds
First side's %, mean of the maps; about 3 500 games, 16 to 32 a map. With 16 games a single map swings by 12 points either way.

**Classic** (in brackets: Rust Belt / Glass Coast / Mountains / Ash Plains; with three numbers no Mountains, with two only the first two)
| Pairing | Tier 1 | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|---|
| Authority v Directorate | 40 (44/50/25) | 56 (72/66/44/41) | 44 (34/66/56/22) | 58 (66/56/53/56) | 62 (75/22/53/100) |
| Authority v Expedition | 64 (81/46/66) | 61 (56/78/44/66) | 56 (50/56/66/50) | 57 (57/47/44/82) | 55 (66/47/72/34) |
| Authority v Left Behind | 51 (56/50/47) | 50 (53/62/34/50) | 44 (28/72/19/56) | 55 (53/34/53/81) | 46 (41/28/47/69) |
| Directorate v Expedition | 62 (50/75/62) | 58 (50/50/56/75) | 52 (50/44/56/59) | 46 (25/44/59/56) | 46 (41/47/38/56) |
| Directorate v Left Behind | 57 (50/44/78) | 40 (36/39/45/38) | 38 (28/50/19/53) | 57 (56/59/44/69) | 50 (44/62/62/31) |
| Left Behind v Expedition | 41 (25/44/53) | 54 (66/62/41/47) | 56 (56/66/78/25) | 51 (38/53/66/47) | 58 (62/59/66/44) |

**Zoned** (in brackets: Rust Belt / Glass Coast / Mountains / Ash Plains; with three numbers no Mountains, with two only the first two)
| Pairing | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|
| Authority v Directorate | 54 (59/50) | 44 (44/44) | 45 (53/38) | 62 (50/75) |
| Authority v Expedition | 50 (31/66/38/66) | 61 (75/69/66/34) | 44 (56/58/32/32) | 51 (61/41/67/34) |
| Authority v Left Behind | 53 (56/50) | 44 (53/34) | 48 (57/38) | 52 (48/55) |
| Directorate v Expedition | 60 (66/69/66/38) | 60 (62/41/69/66) | 58 (62/62/56/50) | 43 (41/53/31/47) |
| Directorate v Left Behind | 45 (38/52) | 53 (58/48) | 46 (66/25) | 47 (47/47) |
| Left Behind v Expedition | 50 (50/47/59/44) | 48 (44/59/50/38) | 56 (59/47/44/75) | 42 (50/41/59/19) |

**All 54 rows are inside 38-64 %.** Single maps still lean: a third of the cells are outside 35-65 %, for example Authority 5 v Directorate 5 on Classic (22 on Glass Coast, 100 on Ash Plains, 16 games each).

## 5. Directorate v Expedition to 50 minutes
Share of games still undecided at 60 000 ticks (32 to 64 games a cell). A real game has no limit.
| | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|
| Classic | 0 | 0 | 3 |
| Zoned, richer ore alone | 16 | 23 | 25 |
| **Zoned, shipped** | **6** | **14** | **5** |

The undecided games are wars in which both sides rebuild from the richer ore; the stronger one kept calling its waves home. On Zoned maps the two now see an assault through while they are clearly stronger (`siege_commit_ratio = 150`, `finish_beaten = 1`).
At the test limit of 25 minutes 38 to 47 % of the Zoned games are still open, so they are simply long.

## 6. Campaign
Walks with the mission AI on (48 missions, 5 tiers): all 144 of tiers 1-3 won. Expedition 4 at tier 3 was lost at first, because the richer ore fed the Directorate redoubt; its bank is now capped at 2 200 credits at that tier. 36 of the 96 walks of tiers 4-5 are not won, as before
(measured only, D-420).
