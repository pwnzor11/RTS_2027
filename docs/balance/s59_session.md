# Session 59: commander follow-ups, the Expedition superweapon opener, B-01..B-03

Owner decisions (s59 start): do every candidate item overnight, send heavy work to the cluster, merge when Windows CI is green, pull main into the
laptop folder and delete the merged branches, keep the Kubernetes secret `anthropic-key`. Cluster scripts: k3s-cluster `claude/rts/s59/`
(bld59*.sh builds; c59.sh habit arms + plain mirror; api59.sh Sonnet arms; scr59*.sh + es*/ opener screens; v59.sh / v59L.sh / v59X.sh / v59R.sh /
v59C.sh tables; t59.py tallies). Main build b2cebc6 unless a section says otherwise. Draws count half.

## 1. Commander follow-ups (main b2cebc6, Authority mirror, tier 5 v tier 5, map 64, 30 000 ticks, seeds 33-64 x swap)
| Arm | Games | Win % | Notes |
|---|---|---|---|
| plain tier-5 mirror (`ai match`) | 64 | 49.2 | reference |
| none (neutral directive, no openers) | 64 | 53.9 | |
| hold at Sonnet's rate (420 per 1000) | 64 | 50.8 | paired v none **-3.1 (se 6.1)** |
| sonnetnoplan (Sonnet, no openers) | 64 | 49.2 (26-27-11) | 3 606 526 input tokens |
| sonnet (plan, shipped menu) | 32 (seeds 33-48) | 68.8 (19-7-6) | 1 775 310 input tokens |

- The hold habit's residual (s58: -5.5, se 6.9) is not there on fresh seeds: -3.1 (se 6.1). How the AI obeys a hold stays unchanged.
- Sonnet without a plan plays level with plain tier 5 on the fixed build (49.2 v 49.2); s57/s58's 42.2 % (older builds, seeds 1-32) does not repeat.
- Plan v no plan on the same seeds 33-48: sonnetnoplan 48.4, sonnet 68.8, **paired +20.3 (se 10.3)** over 32 pairs, in line with s58's +18.0
  (se 7.2). Together the three runs show the plan worth about +19 points.

## 2. Expedition early_superweapon ships (D-383)
New opener key `army_before_late_tech` (data/ai/openers.toml): the plan's late tech (tier-3 gate, superweapon) waits until the AI has that many army
units (field, home and detached). First version (`army_before_tech`, build b2f4a9a) also held research and the tier-2 gate: **0 of 115 games**
(the Expedition sat on tier-1 units while the standard AI reached tier 2); narrowed to late tech in 1c96533. Expedition mirror, `--random-openers`
with one opener per data copy, tier 5 v tier 5, map 64; screen seeds 1-16, decide seeds 17-32 (s58 method, D-375). Plain Expedition mirror on
this build: 50.0 (64 games).

| Variant (base order, hold) | Seeds 1-16 | Seeds 17-32 | Pool (64) |
|---|---|---|---|
| e6 (s58 es6: turtle base, tech line), no hold | 28.1 | | |
| e6, 12 | 59.4 | 60.9 | 60.2 |
| **e6, 20 (ships)** | 57.8 | 62.5 | **60.2** |
| e6, 30 | 62.5 | 70.3 | 66.4 |
| e6, 45 | 68.8 | | |
| e3 (es3, with the Gun Battery), 20 / 30 | 45.3 / 40.6 | 45.3 / - | 45.3 / - |
| e4 (fast-expand base), 20 / 30 | 43.8 / 56.2 | | |
| eo (the s56 order), 20 / 30 | 54.7 / 60.9 | | |

The menu now has 22 openers (Expedition 6); openers_unscreened.toml holds none.

## 3. B-03 late-game draws: what they are, and the reseed key (D-385)
Local traces (Mountains, Directorate v Expedition, tier 3, layout 2, seeds 2-4): of three draws at 30 000 ticks, two ended by 38 400 and 30 700
ticks when the limit was 60 000; the third was a real stalemate: **every ore cell on the map mined to nothing** by about tick 42 000 (ashfall only
regrows on cells that still hold some), both sides broke, buildings standing, neither army able to finish.
Cluster: the layout-2 table rows at 60 000 ticks (seeds 1-64, job s59x, X0), paired game for game with the 30 000-tick baseline B0 on the same
seeds: **draws 15.8 % -> 5.9 %** over 3 072 games; no cell's win share moved more than 4.3 points (draws count half either way). So about two
thirds of the tables' draws are slow games, and stalemates are about 6 %, most in Directorate v Expedition, Mountains and Glass Coast rows.
Prototype rule `reseed_mined_ticks` (game.toml [economy], 0 = off, the default): a mined-out cell of the starting map's ashfall comes back at
density 1 once per period. Screen at 60 000 ticks, paired with X0 (C0, the build with the key off, matched X0 game for game on 64 games):
reseed 6 000 moved Ash Plains Authority v Directorate **-30.7** points (96 games) and Authority v Expedition -10.9 while draws went 3.1 % -> 3.4 %
(384 games). Stopped there. **The key ships off**; a change to how ore lasts is an owner design call (OPEN_QUESTIONS).

## 4. B-01 baselines and layout-1 tables (D-384)
Baselines on main b2cebc6: tier 3 v tier 3, size 96, seeds 1-128 (16 chunks of 8 seeds x swap), 256 games per cell, 1 024 per pairing; jobs s59v
(layout 2, tag B0) and s59l (layout 1, tag L0). First faction's win %, draws half.

| Pairing (pooled over 4 biomes) | Layout 2 (Zoned) | Layout 1 (Classic) |
|---|---|---|
| Authority v Directorate | 53.9 | 45.0 |
| Authority v Expedition | 49.1 | 54.0 |
| Authority v Left Behind | 54.1 | 50.8 |
| Directorate v Expedition | 54.7 | 47.3 |
| Directorate v Left Behind | 52.9 | 52.1 |
| Left Behind v Expedition | 51.5 | 52.4 |
| Draws, all games | 16.5 % | 14.1 % |

Layout 2: all 24 cells inside 40-60 (the s55 tables, D-367, hold; untouched cells repeat s55 game for game). Layout 1: three cells outside:
Ash Plains Authority v Directorate 35.2, Ash Plains Directorate v Left Behind 61.3, Glass Coast Directorate v Expedition 34.0.

Screens (seeds 65-128, chunks 8-15, paired with L0 piece for piece; 128 games each; d = change of the cell):
| Cell | Variant (matchup.layout1.<biome>.<faction>.<enemy>) | d |
|---|---|---|
| Ash A v D | Directorate retreat_floor_pct 20 / 30 / **40** | +1.6 / +2.7 / **+10.9** |
| Glass D v E | Directorate retreat_floor_pct 15 / 30 | +5.5 / -1.2 |
| | Directorate adapt_build 1 | -3.6 (112) |
| | Expedition army_before_tech 45 | +0.0 (80) |
| | Expedition aa_needs_air 1 | -22.9 (96) |
| | Expedition retreat_floor_pct 55 / 70 / **85** (its built-in floor is 40) | +0.8 / +6.2 / **+14.1** |
| | Directorate 15 + Expedition 55 / 70 | +2.0 / +13.3 |
| Ash D v LB | Directorate retreat_floor_pct 20 / 40 | -17.2 / -25.4 |

Retreat floors do not act the same way for every faction: a floor on the Directorate weakens it (Ash), a lower floor than its built-in 40 makes the
Expedition stronger and a higher one weaker (Glass). Prove the direction per faction with one CLI game first.

Decide (seeds 1-64, chunks 0-7, paired with L0): AD40 **+9.4** (128 games), so the cell is 35.2 -> about 45.3 over 256 games; shipped
`[matchup.layout1.ash_plains.directorate.authority] retreat_floor_pct = 40`.
Second decide (seeds 1-64): Glass D v E Expedition floor 85 **+12.9** (with the 15 + 70 combination +18.4), Ash D v LB Directorate floor 20 **-10.5**
(floor 10: -17.6 here and -7.4 on seeds 65-128, not consistent). 
Check on fresh seeds 129-256 (job s59chk: all three candidate tables V1 v no table N1, same seeds, 256 games per cell):
| Cell | No table | Tables | d |
|---|---|---|---|
| Ash A v D | 35.2 | 42.6 | +7.4 |
| Ash D v LB | 51.0 | 53.7 | +2.7 |
| Glass D v E | 30.2 (192 games) | 51.6 | +21.4 |

The Ash Plains Directorate v Left Behind cell is 51.0 on these seeds with no table (about 56 pooled over seeds 1-256, inside the band) and the floor-20
table did not move it the same way a third time (-17.2, -10.5, +2.7), so that table was **withdrawn**. Shipped: `[matchup.layout1.ash_plains.directorate.authority]
retreat_floor_pct = 40` and `[matchup.layout1.glass_coast.expedition.directorate] retreat_floor_pct = 85`. Layout-1 cells now: Ash A v D about 43-45,
Glass D v E about 48-52, Ash D v LB about 56 (no table); the other 21 cells as in the baseline (all inside 40-60).
