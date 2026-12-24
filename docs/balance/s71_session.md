# Session 71 balance notes (2026-12-23/24): the other eight types
Owner rule (D-443): do no harm. A type stays if no AI row leaves 35-65 % because of it, and the AI uses it only where it helps. Cluster: 7 Pis and prince, size 96, 30 000 ticks, starts swapped, seeds from 101.
Numbers: first side's wins plus half the draws in %; brackets: Rust Belt / Glass Coast. Scripts: laptop folder k3s-cluster `claude/rts/s71/` (not in the k3s-cluster-code repo). Settings shipped: D-446.

## 1. Old games
With the AI not using the new types, sampled games are identical to main (4 of 4 pairings, twice). Pinned hashes moved only because the new type rows shift the type indices: the new code on the old data tree gives every old hash.

## 2. Final table, layout 1 (goal 35-65 % over both maps)
| Pairing | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|
| Authority v Directorate | 57 (56/57) 144 | 54 (54/55) 160 | 63 160 | 55 (65/46) 128 |
| Authority v Expedition | 57 (60/55) 128 | 57 (51/62) 160 | 43 128 | 38 (34/41) 160 |
| Authority v Left Behind | 61 (59/62) 128 | 63 (60/66) 416 | 41 192 | 48 192 |
| Directorate v Expedition | 45 (47/43) 96 | 62 (64/61) 144 | 52 112 | 47 (36/58) 160 |
| Directorate v Left Behind | 39 (28/50) 96 | 54 (46/61) 256 | 50 (42/58) 256 | 38 (40/37) 512 |
| Left Behind v Expedition | 56 (60/52) 96 | 60 (63/57) 512 | 43 (39/46) 256 | 47 (45/49) 256 |

The last number is the games played. **All 24 rows are in the band.** Tier 1 has none of the eight, and the ladders (a faction against itself) have no setting for them, so those rows of docs/balance/s70_session.md stand; they were not
measured again. Single maps outside the band: Authority 4 v Directorate 4 on Rust Belt 77 (73 in session 70), Directorate 2 v Left Behind 2 on Rust Belt 28 (48 games; 40 in session 70), Authority 5 v Expedition 5 on Rust Belt 34,
Authority 3 v Left Behind 3 on Glass Coast 66. The rows come from several builds of this session; each was measured with the settings that ship for that row. Draws stay high for Directorate v Expedition (34 % at tier 5, 39 % at tier 4).

## 3. What was tried and dropped
| Setting | Effect | Now |
|---|---|---|
| Storm Dirigible, bought at any time | Directorate 4 v Expedition 4 fell from 52 to 38 | one, only while ahead |
| Long Sling Rig v the Authority at tier 5 | cost the Left Behind about 20 points on the same seeds | not used there; elsewhere one, only while ahead |
| Flak Half-tracks v the Left Behind | cost the Authority about 10 points at tier 4 | not used |
| Listening Gallery and Dowser Mast in Directorate 5 v Left Behind 5 | 41 with both, 22-25 with the Dowser Mast alone (16-48 games), 45 without (128 games) | neither used |
| Long Sling Rig, Left Behind 3 v Expedition 3 | 65 with it (256 games), 60 without (512) | not used |

Cheap detectors and anti-air cost the AI army money and win nothing unless the enemy brings what they counter. They are for human players first.

## 4. Second layout (map style "Zoned", opt-in): a gap that was there before
Most tier 4-5 rows on layout 2 had not been measured (session 70 did three). 128 games a row, shipped settings; in brackets Rust Belt / Glass Coast. A dash: not run (no new type is used there).
| Pairing | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|
| Authority v Directorate | - | 44 (49/38) | **73** (79/68) | 60 (58/62) |
| Authority v Expedition | 54 (61/46) | 46 (48/45) | **87** (93/80) | **76** (77/74) |
| Directorate v Expedition | 54 (53/54) | **67** (68/66) | 51 (55/47) | 50 (51/50) |
| Directorate v Left Behind | 46 (40/53) | 54 (45/62) | 49 (54/44) | - |
| Left Behind v Expedition | 54 (54/53) | - | **31** (27/35) | 41 (46/37) |

The five rows outside the band on the same seeds without the eight types (128 games):
| Pairing (tier) | Without | Shipped |
|---|---|---|
| Authority v Expedition (4) | 90 | 87 |
| Authority v Expedition (5) | 77 | 76 |
| Authority v Directorate (4) | 73 | 73 |
| Left Behind v Expedition (4) | 32 | 31 |
| Directorate v Expedition (3) | 60 | **67** |

Four of the five are not caused by the eight types. Directorate 3 v Expedition 3 is: 60 without, 67 with the Listening Gallery, the Storm Dirigible and the Geophone Post, two points outside the band (the margin of 128 games is about 8 points).
Default games are not affected: layout 2 has to be chosen in the skirmish setup (D-335). Both go to roadmap M22-08.

## 5. Checks
- Campaign walks with the AI on (240 rows, twice): every mission is won at tiers 1-3. Mission AIs do not use the new types.
- Windows CI green on integ-s71 (all test projects, validation and the publish step).
