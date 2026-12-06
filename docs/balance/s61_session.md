# Session 61: B-01 check after the reseed, B-04 Expedition at tier 1

Build main f86e30f. Cluster jobs s61b (B-01), s61t (Expedition tier ladder), s61c and s61d (tier-1 lever screens, stopped once the answer was clear).
Scripts: k3s-cluster `claude/rts/s61/` (v61B.sh, v61T.sh, v61C.sh, v61D.sh; patches in `in/patch/`; tally `/work/in/s61/c61.py`). First faction's win %,
draws count half, tier 3 v tier 3 unless stated, size 96.

## 1. B-01: Left Behind v Expedition after the reseed (fresh seeds 65-192, 256 games per cell)
| Cell | Reseed on (main) | Reseed off (control) | s60 estimate |
|---|---|---|---|
| Layout 2 Glass Coast | 57.4 | 60.5 | ~63 |
| Layout 1 Mountains | 58.6 | 58.8 | ~62 |

Both cells are inside 40-60 on fresh seeds, and the reseed does not push them up (Glass Coast is 3 points lower with it). The s60 "~62-63" came from
128-game deltas added to an older baseline. **No table.** (D-393)

## 2. B-04: the Expedition AI at tier 1 (layout 1, 30 000 ticks, seeds 1-32 per map; s61t)
Expedition tier N v each faction at tier N, Expedition win %:

| Opponent, tier | Rust Belt | Glass Coast | Mountains | Ash Plains | Pooled (256) |
|---|---|---|---|---|---|
| Authority, tier 1 | 6.2 | 8.6 | 27.3 | 10.2 | 13.1 |
| Directorate, tier 1 | 7.8 | 3.9 | 34.4 | 14.8 | 15.2 |
| Left Behind, tier 1 | 93.8 | 82.8 | 68.8 | 79.7 | 81.3 |
| Authority, tier 2 | 26.6 | 11.7 | 47.7 | 28.9 | 28.7 |
| Directorate, tier 2 | 60.2 | 54.7 | 55.5 | 43.0 | 53.4 |
| Left Behind, tier 2 | 68.0 | 59.4 | 31.2 | 63.3 | 55.5 |
| Authority, tier 3 | 54.7 | 43.8 | 47.7 | 53.1 | 49.8 |

So the Expedition AI now wins **some** games against every faction at tier 1 on every map (s38: 0-3 of 32 against the Authority, none on
Rust Belt). The M7-14 bullet itself asks for a human win, so it stays with the owner's play-test (O-02). Tier 1 against the Authority and the Directorate and tier 2 against the
Authority are lopsided (the Left Behind row is lopsided the other way); tier 2 against the others and tier 3 against the Authority are even.

**Diagnosis tried first:** the tier-1 profile caps the Expedition army at 10 (`[faction.expedition.tier1] army_cap = 10`, s42) while a tier-1
wave waits for 12 (threshold 10 + the Expedition's wave bonus 2). Raising the cap did not help. Screens (Expedition win %, pooled over the four
maps, seeds 1-32; the ladder row is Expedition tier 2 v Expedition tier 1):

| Variant at Expedition tier 1 | v Authority T1 | v Directorate T1 | Ladder 2 v 1 |
|---|---|---|---|
| Shipped (cap 10) | 13.1 | 15.2 | 60.9 |
| army_cap 14 (C14) | 13.6 | 15.2 | 38.3 |
| respond_to_attacks 1 (R1) | 9.0 | 12.1 | 70.3 |
| attack_threshold 6 (T6) | 11.9 | 15.6 | 57.7 |
| threshold 16 + cap 18 (T16, 80-112 games) | 10.7 | 5.2 | 26.2 |

None of the per-faction tier keys the data allows moves the tier-1 rows up, and two of them break the ladder. A one-game trace
(Expedition tier 1 v Authority tier 1, Rust Belt, seed 1) shows why: by tick 6 000 the Expedition has 13 units and about 2 000 credits unspent,
the Authority has 27 units. Income is 11 231 v 14 775 by then, and the Expedition sends single Glide Tanks. Tier 1 has no `adapt_build` (extra
production when cash piles up), and the per-faction tier tables do not allow that key. Closing the gap is AI code work (Expedition production
at tiers 1-2), not data. **No change shipped** (D-394).
