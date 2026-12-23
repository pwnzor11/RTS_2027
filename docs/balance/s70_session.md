# Session 70 balance notes (2026-12-23): four new units, and tiers 1-2 in the band
Owner: pilot four new units (one per faction) before 1.0 (D-440). Cluster: 7 Pis and prince, size 96, 30 000 ticks, starts swapped. Numbers: first side's wins plus half the draws in %.
Scripts: k3s-cluster `claude/rts/s70/`.

## 1. The units (equal-cost duels, `data/balance/duels.toml`)
| Unit | Beats | Loses to |
|---|---|---|
| Autocannon Car (Authority, 600, tier 2) | Scavengers, Conscripts, Marines, Ashthrowers, Buggies | Rocket Truck, Glide Tank, Harpoon Wagon |
| Flail Crawler (Directorate, 750, tier 2) | all light infantry, Buggies, Grapeshot | Heavy Tank, Glide Tank, Harpoon Wagon |
| Pike Crew (Left Behind, 120, tier 1) | Heavy Tank, Glide Tank, Scout Car | Riflemen, Conscripts, Marines, Ashthrowers, Rocket Truck |
| Lance Team (Expedition, 280, tier 1) | Heavy Tank, Scout Car, Harpoon Wagon | Riflemen, Conscripts, Scavengers, Rocket Truck |

With the AI not buying them, old games are identical (12 of 12 sampled, tiers 1-3); the pinned hashes moved only because four new rows shift the type indices (old tables give the old hashes).

## 2. First screen: each unit switched on alone (64 games a row, control -> unit)
- **Lance Team** helped or was neutral: Left Behind 3 v Expedition 3 69 -> 58, Authority 3 v Expedition 3 70 -> 64.
- **Autocannon Car** helped v the Expedition (tier 5 40 -> 47) and the Left Behind, not v the Directorate (tier 4 66 -> 73).
- **Flail Crawler** paid only v the Left Behind (tier 3 49 -> 54); v the Authority the Directorate got worse (tier 4 66 -> 78). Pike Crews kill it, so at tier 4 it is only one of the roster types.
- **Pike Crew** was too much at the top: Authority 5 v Left Behind 5 38 %, Directorate 4 v Left Behind 4 28 % with it, 51 % and 46 % without.
So each AI brings its unit only against what it counters (D-441).

## 3. Why tier 1 was never in the band
On main the tier-1 Directorate won 98 % v Expedition 1, 84 % v Authority 1 and 70 % v Left Behind 1, and beat Directorate 2 73 % of the time. It put 55 % of its money into Rocket Trucks (range 8) from the start.
An army cap per pairing (12-16 units) fixes all of these at once. The lever is steep near the end (Authority 4 v Directorate 4 on Rust Belt: 74 % at 36 units, 72 % at 22, 39 % at 18), so it was not used to polish single cells.

## 4. Final table (build 7856927, layout 1, Rust Belt and Glass Coast; goal 35-65 % over both maps)
| Pairing | Tier 1 | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|---|
| Authority v Directorate | 53 (49/57) | 54 (48/59) | 52 (53/51) | 62 (73/53) | 54 (58/49) |
| Authority v Expedition | 54 (64/44) | 55 (56/54) | 54 (52/56) | 43 (47/40) | 48 (47/49) |
| Authority v Left Behind | 53 (59/46) | 58 (57/58) | 59 (57/60) | 38 (42/34) | 51 (59/42) |
| Directorate v Expedition | 59 (53/65) | 46 (46/46) | 59 (50/69) | 47 (39/58) | 53 (41/63) |
| Directorate v Left Behind | 49 (50/49) | 46 (40/51) | 48 (45/52) | 46 (44/48) | 39 (40/39) |
| Left Behind v Expedition | 56 (55/57) | 51 (49/53) | 59 (61/57) | 51 (43/59) | 52 (47/56) |

144-192 games a row. **All 30 pairings are in the band**; single maps outside it: Authority 4 v Directorate 4 on Rust Belt 73, Authority 4 v Left Behind 4 on Glass Coast 34, Directorate 3 v Expedition 3 on Glass Coast 69.
Draws are still high for Directorate v Expedition (30-40 % at tiers 1, 2, 4 and 5).

| Ladder (the higher tier's score) | 2 v 1 | 3 v 2 | 4 v 3 | 5 v 4 |
|---|---|---|---|---|
| Authority | 73 | 57 | 57 | 65 |
| Directorate | 65 | 56 | 52 | 79 |
| Expedition | 53 | 54 | 64 | 60 |
| Left Behind | 67 | 62 | 60 | 63 |

96-128 games a row. Before: Directorate 2 v 1 was 27 %.

## 5. Other maps and the second layout
Checked after the main table (build 7856927), then set per map (all as army caps, D-442). "Before" is this session's build without the map setting.
| Row | Where | Before | Shipped | Games |
|---|---|---|---|---|
| Authority 1 v Directorate 1 | layout 2 | 19 | 49 | 64 |
| Directorate 1 v Expedition 1 | layout 2 | 69 | 56 | 32 |
| Left Behind 1 v Expedition 1 | layout 2 | 71 | 49 | ~96 |
| Left Behind 2 v Expedition 2 | layout 2 | 71 | 50 | 256 |
| Left Behind 3 v Expedition 3 | layout 2 | 80 | 55 | 96 |
| Directorate 4 v Left Behind 4 | layout 2 | 27 | 45 | 64 |
| Authority 5 v Left Behind 5 | layout 2 | 27 | 43 | 256 |
| Authority 1 v Expedition 1 | Ash Plains | 27 | between 44 (28 units) and 62 (32); 30 ships | 48 each |
| Left Behind 1 v Expedition 1 | Ash Plains | 77 | 52 | 128 |
| Authority 2 v Left Behind 2 | Ash Plains | 27 | 39 | 128 |
| Directorate 1 v Left Behind 1 | Ash Plains | 27-43 | 56 | 48 |
| Directorate 3 v Expedition 3 | Ash Plains, Mountains | 73 | 53 | 224 |

**Still open, small samples:** Authority 4 v Directorate 4 on layout 2 is 72 (32 games). Not measured: tiers 4-5 on Mountains and Ash Plains, and the other tier 4-5 rows of layout 2. On Mountains the tier 1-3 rows read
34-75 on 16-64 games each.

## 6. Checks
- Campaign walks with the AI on (240 rows): every mission is won at tiers 1-3. Mission AIs do not use the new units and no matchup table applies there.
- Full suites on the cluster and Windows CI (see SESSION_LOG).
- About 28 000 games on 7 Pis and prince.
