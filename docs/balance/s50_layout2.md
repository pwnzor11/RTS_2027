# Session 50: layout 2 screens on top of I1 (A-06, D-348)

Method: tier 3 v 3, size 96, layout 2, 16 games per piece (8 seeds x 2 starts), chunks 0-7 = seeds 1-64, 128 games per row, 512 per pairing
(four biomes). Every variant is paired chunk for chunk with I1 from job l2v (`main_share = 4`, `main_cells_pct = 70`). The control C1 (I1 on build
16c0c656, which has the new width keys) reproduced l2v I1 game for game, so variants on either build pair with I1. Scripts and data patches:
k3s-cluster `claude/rts/s50/` (v50.sh, v50b.sh, v50c.sh; in/, in2/, in3/). Pooled pairing = first faction's win %, draws half.

## Directorate pairings, pooled (I1 -> variant)
| variant | Auth v Dir | Dir v Exp | Dir v LB |
|---|---|---|---|
| I1 (base) | 35.0 | 79.5 | 72.8 |
| N0 natural_pct 0 | 33.0 | 80.3 | 68.8 |
| N1 natural_pct 100 | 32.4 | 79.4 | 70.1 |
| **D2 main_dist 10** | **52.1** | **72.9** | **51.0** |
| B1 main_bands 1 | no games: "few_fields" — no valid size-96 map (a start reaches only 1 field within 14 cells) | | |
| L4 lane_extra 4 | 37.2 | 76.1 | 66.9 |
| G3 gate_extra 3 (partial, 352-496 games) | 32.7 | 80.1 | 65.6 |
| W1 lanes +4, gates +3, decks +2 | running (l2x) | | |

D2 per row (I1 -> D2): Auth v Dir ash 31.6 -> 59.4, glass 44.5 -> 55.9, mountains 28.9 -> 42.6, rust 34.8 -> 50.4; Dir v LB ash 78.5 -> 39.1,
glass 70.3 -> 55.1, mountains 77.3 -> 55.9, rust 64.8 -> 53.9; Dir v Exp 70.7-74.2 on all four (was 78-81).

Reading: farther main fields are the first lever that moves the Directorate's lead (its turtle economy in the main was the edge); shell mix,
natural expansion and choke widths move pairings by 2-6 points only. Directorate v Expedition stays above 70 on every biome with every map
lever so far: it needs its own lever (the Expedition is fine against Authority 57 and Left Behind 52 under I1).

## Round 3 (jobs l2x finish, l2y)
| variant | Auth v Dir | Dir v Exp | Dir v LB | Auth v Exp | Auth v LB | LB v Exp |
|---|---|---|---|---|---|---|
| I1 (base) | 35.0 | 79.5 | 72.8 | 57.7 | 58.1 | 52.4 |
| G3 gates +3 | 33.1 | 81.8 | 67.9 | | | |
| W1 lanes +4, gates +3, decks +2 | 37.1 | 79.4 | 64.6 | | | |
| D9 main_dist 9 | 40.7 | 75.3 | 63.4 | 63.9 | 56.8 | 56.5 |
| **D2 main_dist 10 (all 24 rows)** | **52.1** | **72.9** | **51.0** | 66.1 | 57.0 | 58.8 |
| DL D2 + lanes +4 | running | | | | | |

Reading: D2 balances the Directorate's two land matchups but hurts the Expedition in all three of its pairings (income-bound, its harvest
trip grows most). The Expedition needs its own lever. Layout 2 already knows when an Expedition plays (sea behind every main), so the new key
`main_dist_sea` (session 50, 0 = same as main_dist) sets the main-field distance for Expedition games only; maps without an Expedition stay
byte-identical (test MainDistSea_ParsesAndOnlyChangesExpeditionMaps).

## Round 4 (job l2z on 3b50e60e): Expedition rows only, all on I1 + D2
X2 = control (D2 on the new build), S5/S7/S8 = `main_dist_sea` 5/7/8. 12 rows x 128 games each.

Results (S5/S7 512 games per pairing; S8 partial at hand-off, 144-256; base = D2 from l2w/l2y on the same seeds):
| variant | Auth v Exp | Dir v Exp | LB v Exp |
|---|---|---|---|
| I1 | 57.7 | 79.5 | 52.4 |
| D2 | 66.1 | 72.9 | 58.8 |
| D2 + main_dist_sea 5 | 59.6 | 81.2 | 50.1 |
| **D2 + main_dist_sea 7 (= F1)** | **57.7** | **79.5** | **52.4** |
| D2 + main_dist_sea 8 (partial) | 61.9 | 81.2 | 54.5 |
| DL (D2 + lanes +4, no sea key) | 62.1 | 69.1 | 63.3 |

main_dist_sea 7 reproduces I1's Expedition rows exactly (Expedition games then use I1's map), a consistency check. Closer fields help the
Expedition against Authority and Left Behind but help the Directorate more; farther ones (D2, DL) help the Expedition against the Directorate
only. Directorate v Expedition therefore needs a lever of its own (D-350). DL also gave Auth v Dir 52.1, Dir v LB 49.0, Auth v LB 56.1.

## Decide (job l2f1 on 3b50e60e, running at hand-off)
F1 on all 24 rows + 16 mirror rows, chunks 8-15 (seeds 65-128), 128 games per row. Read with the p50 pattern (tag F1, `/work/out/l2f1`).
