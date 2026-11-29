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

## Next (job l2y, submitted at 09:15 UTC)
D2 on the 12 non-Directorate rows (completes D2 on all 24), D9 (`main_dist = 9`, 24 rows) and DL (D2 + `lane_extra = 4`, 24 rows). Then: the
best D-variant on all 24 rows + the 16 mirror rows (start fairness) at 512 games per pairing, and a Directorate v Expedition lever.
