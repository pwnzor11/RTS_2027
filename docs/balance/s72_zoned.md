# Session 72 balance notes (2026-12-24): the map style "Zoned" at tiers 3-5 (M22-08)
Eight AI pairings on layout 2 ("Zoned", opt-in) were outside 35-65 %: five known from session 71 and three found when the remaining rows were measured. Eight settings fix them (D-449); all are in `[matchup.layout2...]` tier tables of data/ai/difficulty.toml, so Classic maps and campaign missions do not
change. Cluster: 7 Pis and prince, size 96, 30 000 ticks, starts swapped. First side's wins plus half the draws in %; brackets: Rust Belt / Glass Coast.

## 1. Result
Screened on seeds 101-116 (64 games an option), confirmed on fresh seeds from 201.
| Pairing | Before (128 games) | Shipped | Games | Draws | Setting |
|---|---|---|---|---|---|
| Authority 4 v Expedition 4 | 87 (93/80) | 52 (55/49) | 256 | 19 % | Authority `unit_reserve = 1700` |
| Authority 5 v Expedition 5 | 76 (77/74) | 56 (59/53) | 288 | 31 % | Authority `unit_reserve = 2000` |
| Authority 4 v Directorate 4 | 73 (79/68) | 52 (50/54) | 256 | 3 % | Directorate `roster_mix = 0` |
| Left Behind 4 v Expedition 4 | 31 (27/35) | 51 (52/49) | 256 | 4 % | Left Behind early cap 28 units until tick 3100 (was 20 until 3600) |
| Directorate 3 v Expedition 3 | 67 (68/66) | 51 (55/48) | 256 | 33 % | Directorate `army_cap = 32` |
| Authority 4 v Left Behind 4 | 18 (16/19) | 49 (52/47) | 240 | 11 % | Left Behind early cap 20 units until tick 2700 (was none) |
| Directorate 5 v Left Behind 5 | 10 (9/10) | 45 (50/41) | 240 | 18 % | Left Behind early cap 20 units until tick 4000 (was none) |
| Left Behind 3 v Expedition 3 | 32 (41/23) | 55 (51/59) | 240 | 3 % | Left Behind early cap 20 units until tick 4500 (was 6000) |

All 24 Zoned rows, both maps together (128 games a row, the eight above on 240-288); **all are inside 39-60 %**:
| Pairing | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|
| Authority v Directorate | 41 | 44 | 52 | 60 |
| Authority v Expedition | 54 | 46 | 52 | 56 |
| Authority v Left Behind | 39 | 43 | 49 | 43 |
| Directorate v Expedition | 54 | 51 | 51 | 50 |
| Directorate v Left Behind | 46 | 54 | 49 | 45 |
| Left Behind v Expedition | 54 | 55 | 51 | 41 |

## 2. What the screens showed
- **Nothing on the Expedition's side helps it against the Authority 4** (15 options, 16-64 games each: no navy, cheaper units, more Marines, no roster mix, earlier expansion, bigger waves, defending its base, fewer anti-air
  units, a harvester target of 4): 81-97 % for the Authority. Income is equal; the Authority ends with about twice the units.
- **An army cap is a cliff here:** 18 units 27 %, 20 units 64 %, 22 units 78 %, 36 units 84 %, and a permanent cap near 20 ends a third of the games in draws.
- **A cash reserve is a slope:** the Authority keeps this much money for buildings and research before it buys a unit. 500 credits 81 %, 1300 72 %, 1700 56 %, 2500 12 %.
- **A 64-game screen can mislead:** "cap 20 until tick 10 000" read 58 % at tier 5 on 32 games and 70 % on 256 fresh ones; it was dropped.
- Session 71's new types were not the lever for Directorate 3 v Expedition 3: without the Listening Gallery 64, without the Storm Dirigible 62.

## 3. Harder tiers stay harder
Shipped settings, one tier apart, 128 games a row:
| Higher tier v lower tier | Higher tier wins |
|---|---|
| Authority 4 v Expedition 3 | 57 |
| Authority 5 v Expedition 4 | 62 |
| Directorate 4 v Authority 3 | 54 |
| Left Behind 4 v Expedition 3 | 61 |
| Left Behind 3 v Expedition 2 | 66 (112 games) |
| Left Behind 5 v Directorate 4 | 75 |
| Left Behind 4 v Authority 3 | 50: level, not better |

## 4. Side effect
A human Expedition player on a Zoned map meets an Elite or Commissar Authority that buys its army more slowly than before (and still builds, researches and uses its superweapon). The Left Behind's first rush is also held back a little at tier 4 v the Authority and tier 5 v the Directorate.
