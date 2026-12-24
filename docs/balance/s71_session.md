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
| Directorate v Left Behind | 39 (28/50) 96 | 54 (46/61) 256 | 50 (42/58) 256 | 40 (44/35) 416 |
| Left Behind v Expedition | 56 (60/52) 96 | 58 (61/56) 400 | 43 (39/46) 256 | 47 (45/49) 256 |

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
| Long Sling Rig, Left Behind 3 v Expedition 3 | 65 with it (256 games), 58 without (400) | not used |

Cheap detectors and anti-air cost the AI army money and win nothing unless the enemy brings what they counter. They are for human players first.

## 4. Second layout: a gap that was there before
Most tier 4-5 rows on layout 2 had not been measured (session 70 did three; Authority 4 v Directorate 4 already read 72 on 32 games). First look, 32-64 games a row, shipped settings:
| Pairing | Tier 2 | Tier 3 | Tier 4 | Tier 5 |
|---|---|---|---|---|
| Authority v Directorate | - | 44 | **81** | 59 |
| Authority v Expedition | 54 | 53 | **93** | **86** |
| Directorate v Expedition | 48 | **72** | 56 | 45 |
| Directorate v Left Behind | 46 | 42 | 44 | - |
| Left Behind v Expedition | 50 | - | **28** | 44 |

The same seeds without the eight types (16 games a map):
| Pairing (tier) | Without | Shipped |
|---|---|---|
| Authority v Expedition (4) | 92 (91/94) | 92 (94/91) |
| Authority v Expedition (5) | 86 (84/88) | 86 (78/94) |
| Left Behind v Expedition (4) | 30 (28/31) | 28 (25/31) |
| Authority v Directorate (4) | 78 (88/69) | 78 (88/69) |

So the eight types do not cause it and the keep rule holds. Default games are not affected: layout 2 is the map style "Zoned", which a player has to choose in the skirmish setup (D-335). Roadmap M22-08. Directorate 3 v Expedition 3 (72 on 32 games) was not compared.

## 5. Checks
- Campaign walks with the AI on (240 rows, twice): every mission is won at tiers 1-3. Mission AIs do not use the new types.
- Windows CI green on integ-s71 (all test projects, validation and the publish step).
