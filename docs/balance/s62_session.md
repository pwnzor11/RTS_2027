# Session 62: B-04, the Expedition at tiers 1-2 (D-396)

Owner: "do the B-04 code fix now"; after the first screens, "ship a global compromise". Build 9762ca3 (shipped data), screens on 0b257bc.
Cluster jobs s62e..s62k (screens and decide) and s62sw (campaign sweep). Scripts: k3s-cluster `claude/rts/s62/` (v62E..v62K.sh, patches in
`in/patch/`, tally `/work/in/s62/c62.py`). Layout 1, 30 000 ticks, size 96, seeds 1-32 per map, four maps pooled (256 games a row);
Expedition win %, draws count half. Baseline M = s61t / s62e on the old data.

## 1. Cause
A traced tier-1 game (Expedition v the Authority, Rust Belt, seed 1): by tick 6 000 the Expedition owns 18 structures to the Authority's 10. The
tier-1 profile's fixed build order uses Authority ids, so the Expedition falls back to its full default order, which buys a Quay, Shipyard,
Destroyer and Flight Deck early. Its income is 9 700 v 14 800 by then and the army is half the size. The data could not give one faction its
own order at one tier, so the loader now accepts `build_repertoire` in `[faction.<id>.tierN]` tables (ids must carry the faction's prefix).

## 2. Screens (tier 1 / tier 2 settings)
| Variant | T1 v Auth | T1 v Dir | T1 v LB | T2 v Auth | T2 v Dir | T2 v LB | 2 v 1 | 3 v 2 |
|---|---|---|---|---|---|---|---|---|
| Shipped before (cap 10 / 14, default order) | 13.1 | 15.2 | 81.2 | 28.7 | 53.4 | 55.5 | 60.9 | 68.6 |
| army_cap 16 at tier 1 only | 15.0 | 14.5 | 83.0 | | | | 35.4 | |
| no-navy order, cap 10 (O2) | 18.0 | 14.1 | 93.2 | | | | 47.5 | |
| no-navy order, cap 16 (O2c) | 38.5 | 19.1 | 93.8 | | | | 16.4 | |
| O2c + second Dredge Works (O3c) | 69.3 | 26.6 | 97.5 | | | | 6.7 | |
| O2c / tier 2 no-navy, cap 14 (P1) | | | | 51.6 | 47.3 | 79.9 | 29.7 | 51.8 |
| O2c / tier 2 no-navy, cap 22 (P2) | | | | 64.8 | 56.8 | 85.9 | 53.3 | 28.5 |
| no-navy 12 / 18 (Q1) | 27.3 | 17.2 | 93.4 | 62.9 | 55.1 | 85.7 | 65.0 | 38.3 |
| no-navy 14 / 16 (R1, partial) | 32.5 | 16.6 | 91.7 | 54.6 | 53.1 | 80.7 | 45.3 | 33.1 |

The navy-free order is much stronger against the Authority and the Left Behind and no better against the Directorate. Its strength makes the
tier ladder hard to keep: a tier-2 cap of 14 lets tier 1 (cap 16) beat tier 2, and 16-22 lets tier 2 beat tier 3 (which keeps the navy).

## 3. Shipped: no-navy order at tiers 1 and 2, army caps 12 / 16 (decide s62k, 256 games a row)
| Row | Before | After |
|---|---|---|
| Expedition T1 v Authority T1 | 13.1 | **27.3** (Rust 14.8, Glass 28.1, Mountains 34.4, Ash 32.0) |
| Expedition T1 v Directorate T1 | 15.2 | 18.3 (Glass Coast 0.8) |
| Expedition T1 v Left Behind T1 | 81.2 | 93.4 |
| Expedition T2 v Authority T2 | 28.7 | **60.2** |
| Expedition T2 v Directorate T2 | 53.4 | 53.9 |
| Expedition T2 v Left Behind T2 | 55.5 | 82.8 |
| Ladder Expedition T2 v T1 | 60.9 | 59.8 |
| Ladder Expedition T3 v T2 | 68.6 | **41.4** (tier 3 now loses to tier 2 on three maps of four) |

Tiers 3-5 are unchanged (the tables only touch tiers 1-2), so the tier-3 balance tables do not move. Campaign sweep s62sw (all 56 missions,
tiers 1/3/5, 12 seeds) v s60sw: 168 cases, **none moved**.

## 4. Costs and follow-ups
- The Expedition's tier 3 is now weaker than its tier 2 (41 %). Options later: a tier-2 cap of 14-15 (tier 1 then nearly level with tier 2), or
  tier 3 rules that skip the early navy (moves the tier-3 tables, needs a full re-measure).
- The Left Behind loses more at low tiers (tier 2: 83 %); the Left Behind's own tier-1/2 AI was already the weakest (s61).
- The Directorate rows are where they were; Glass Coast tier 1 stays near 0-4 %.
