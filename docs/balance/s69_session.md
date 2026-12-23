# Session 69 balance notes (2026-12-22/23): tiers 4 and 5 on 256 games a row
Cluster (7 Pis and prince), size 96, layout 1, Rust Belt and Glass Coast, 30 000 ticks, starts swapped, seeds 1-64 per map: 128 games a map, 256 a row.
Numbers: first side's wins plus half the draws in %, then wins-losses-draws. Scripts: k3s-cluster `claude/rts/s69/`. Mountains, Ash Plains and layout 2 were not run.

## 1. Pairings (goal 35-65 %, both maps together)
The rows without the Left Behind are main cb6aedb (session 68); this session's changes do not touch them. The Left Behind rows are this session's build 717fe37.
| Row | Rust Belt | Glass Coast | Both |
|---|---|---|---|
| Authority 5 v Directorate 5 | 60.2 | 53.1 | 56.6 (110-76-70) |
| Authority 5 v Expedition 5 | 43.8 | 37.1 | 40.4 (88-137-31) |
| Authority 5 v Left Behind 5 | 66.4 | 43.0 | 54.7 (130-106-20) |
| Directorate 5 v Expedition 5 | 37.1 | 66.8 | 52.0 (86-76-94) |
| Directorate 5 v Left Behind 5 | 41.4 | 40.6 | 41.0 (89-135-32) |
| Left Behind 5 v Expedition 5 | 43.4 | 46.9 | 45.1 (102-127-27) |
| Authority 4 v Directorate 4 | 68.8 | 53.9 | 61.3 (121-63-72) |
| Authority 4 v Expedition 4 | 57.4 | 38.3 | 47.9 (94-105-57) |
| Authority 4 v Left Behind 4 | 46.5 | 33.2 | 39.8 (91-143-22) |
| Directorate 4 v Expedition 4 | 36.3 | 62.5 | 49.4 (78-81-97) |
| Directorate 4 v Left Behind 4 | 37.9 | 40.2 | 39.1 (73-129-54) |
| Left Behind 4 v Expedition 4 | 42.6 | 45.7 | 44.1 (99-129-28) |

All twelve are in the band over both maps. Per map, four of 24 cells are just outside: Authority 5 v Left Behind 5 on Rust Belt 66.4, Directorate 5 v Expedition 5 on Glass Coast
66.8, Authority 4 v Directorate 4 on Rust Belt 68.8, Authority 4 v Left Behind 4 on Glass Coast 33.2 (one standard error is about 4 points). Draws are high in the
Directorate v Expedition rows (37-38 %).

## 2. Ladder (the higher tier's score, both maps)
| Faction | 4 v 3 | 5 v 4 | 5 v 3 |
|---|---|---|---|
| Authority | 57.2 | 64.1 | 68.8 |
| Directorate | 54.3 | 76.0 | 76.2 |
| Expedition | 69.1 | 60.7 | 77.5 |
| Left Behind, before (64 games) | 23.4 | 51.6 | 49.2 |
| **Left Behind, now** | **59.6** | **68.2** | **76.2** |

## 3. roster_mix 40 or 20 (Q-s68-2)
Same seeds, both maps, rows without the Left Behind (256 games each).
| | 40 (shipped) | 20 |
|---|---|---|
| 5 v 3 (Authority / Directorate / Expedition) | 68.8 / 76.2 / 77.5 | 64.1 / 75.8 / 79.3 |
| 4 v 3 | 57.2 / 54.3 / 69.1 | 55.7 / 66.2 / 76.8 |
| 5 v 4 | 64.1 / 76.0 / 60.7 | 68.2 / 73.6 / 57.4 |
| Pairings in 35-65 % | 6 of 6 | 6 of 6 |

20 helps tier 4 against tier 3 for the Directorate and the Expedition and changes nothing at tier 5. For the Left Behind (64 games) 20 was no better on average.
Recommendation: keep 40, the more varied armies cost nothing at the top.

## 4. Why the Left Behind's top tiers lost to its tier 3 (B-09)
Each tier 4-5 setting was put back to its tier-3 value, one at a time (Left Behind mirror, 64 games a cell, both maps together; before = 4 v 3 23.4, 5 v 3 49.2):
| Put back | 4 v 3 | 5 v 3 |
|---|---|---|
| everything | 67 | 67 |
| air (Dust Sails, Rotors, Kites) | 67 | 54 |
| superweapon | 51 | 54 |
| decision speed | 30 | 41 |
| attack thresholds and predicted retreat | 34 | 41 |
| scouting and raiding parties | 47 | 41 |
| expansion time | 29 | 35 |
| roster_mix | 27 | 29 |
| tier-3 swarm cap | 34 | 37 |

- **Dust Sails.** The cloud blocks the sight of both sides, and the Sails drive inside their own army. Two at once and bought again as soon as they died: about ten a game at
  600 credits. Without them 4 v 3 was 64 % (32 games, 25 % with them).
- **The Second Drift** (2 500 credits) was bought from an army of 8, in the middle of the first fights.
- **adapt_build** (tier 5 only): the Left Behind has no army gate on it, so tier 5 bought extra Muster and Garage Rigs early. Off in the mirror: 5 v 3 42 -> 64 % (32 games, on top of the two changes above).
  Not turned off against the others: the Directorate's tier 5 fell to about 11 % when it was (32 games).

## 5. Left Behind v Expedition
The 64.6 % of session 68 (24 games) was a small sample: the same build scored 77.3 % at tier 5 and 69.5 % at tier 4 on 64 games. The Expedition lost 185 of 192 Skimmers in 16 games. Tried
at tiers 4-5 (32 games a tier, the Left Behind's score at tier 5 / tier 4): Expedition respond_to_attacks 80 / 75, Expedition roster_mix 0 80 / 63, a more careful Expedition 77 / 75, **the tier-3 swarm cap of
the Left Behind (20 units until tick 3 600) 53 / 48**. The lever is steep: until tick 4 800 it gave 16 / 31. The cap until 3 600 ships there, and at tier 4 against the Directorate (Directorate 4 v Left
Behind 4: 28 -> 39 %).

## 6. What did not change
Checked game by game against main: tiers 4 and 5 on a map without generator data (as in the campaign; 12 games) and tier 3 on generator maps (8 games) are identical.
