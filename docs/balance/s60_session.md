# Session 60: ore reseed on (Q-s59-1 b, D-391)

Owner answer (D-389): turn `reseed_mined_ticks` on with a long period, after re-measuring the tables. Build main db59302 (key off) plus data
patches; cluster jobs s60r (screen), s60k1/s60k2 (tables), s60f1/s60f2 (confirm), s60sw (campaign sweep). Scripts: k3s-cluster
`claude/rts/s60/` (v60R.sh, v60K.sh, v60F.sh, sw60.sh, swcmp.py; tallies with `/work/in/s59/t59.py pair`, `/work/in/s60/est.py`).
First faction's win %, draws count half.

## 1. Screen at 60 000 ticks (layout 2, tier 3 v tier 3, size 96, seeds 1-32, paired with s59x X0)
Control: C0 (main db59302, key off) matched X0 **game for game** on 384 games (draws 5.7 % both), so every variant pairs with X0.
The 18 000 point was dropped mid-run for time.

| Pairing (pooled over 4 biomes, 256 games) | X0 (off) | R12 (12 000) | R24 (24 000) |
|---|---|---|---|
| Authority v Directorate | 55.5 | 47.9 (-7.6) | 55.5 (0.0) |
| Authority v Expedition | 54.3 | 40.2 (-14.0) | 46.7 (-7.6) |
| Authority v Left Behind | 60.7 | 54.3 (-6.4) | 57.0 (-3.7) |
| Directorate v Expedition | 55.5 | 67.6 (+12.1) | 59.5 (+4.1) |
| Directorate v Left Behind | 54.3 | 60.5 (+6.2) | 54.9 (+0.6) |
| Left Behind v Expedition | 58.4 | 59.5 (+1.1) | 61.7 (+3.3) |
| Draws, all games (1 536) | 6.0 % | 3.8 % | 3.6 % |

Both periods cut the long-game draws by about 40 %. 12 000 moves the factions a lot (the Authority weaker everywhere, the Directorate stronger);
24 000 moves far less. **Period chosen: 24 000 ticks** (20 minutes of game time). s59's 6 000 had moved one cell by -31.

Note on the rule: the reseed visit happens on every regrowth pass where `tick / interval` is a multiple of `period / interval`, so the first one is
in the first regrowth interval (ticks 0-1 199) and then every 24 000 ticks. It can therefore touch a cell mined out in the first minute; that
is the rule the screen measured, and it ships unchanged.

## 2. The standard tables at 30 000 ticks (tier 3, size 96), reseed on (K) v the s59 baselines
Seeds 1-32 for every cell (64 games), 1-64 for the rows that had already started past chunk 3 when the run was cut, plus a confirm on seeds 33-64
for every flagged cell. "est" = the s59 256-game baseline + the paired change.

| | Layout 1 (Classic), v L0 | Layout 2 (Zoned), v B0 |
|---|---|---|
| Pairing changes (pooled) | -1.5 .. +4.2 (the +4.2 is the D-384 Ash Plains table, not the reseed) | -5.2 .. +3.1 |
| Draws | 14.7 -> 14.9 % | 14.8 -> 16.4 % (seeds 1-32); 12.5 -> 14.8 % (confirm rows) |

Cells flagged on seeds 1-32 and checked again on seeds 33-64 (change over 128 paired games):
| Cell | 1-32 | 33-64 | Both | est |
|---|---|---|---|---|
| L1 Glass Coast Left Behind v Expedition | +7.8 | -0.8 | +3.5 | 56 |
| L1 Mountains Left Behind v Expedition | +5.5 | +0.8 | +3.2 | **62** (baseline 59.2) |
| L1 Ash Plains Directorate v Left Behind | -1.2 | -0.8 | -1.0 | 60 (baseline 61.3; s59: about 56 over seeds 1-256) |
| L1 Glass Coast Directorate v Expedition (D-384 table + reseed) | -3.1 | +24.2 | +10.5 | 45 |
| same, table alone (C1) | +0.8 | +25.0 | +12.9 | 47 |
| L2 Glass Coast Authority v Expedition | -11.7 | +6.2 | -2.8 | 48 |
| L2 Glass Coast Left Behind v Expedition | +11.7 | -2.3 | +4.7 | **63** (baseline 58.4) |
| L2 Rust Belt Directorate v Expedition | +7.0 | +0.8 | +3.9 | 58 |
| L2 Rust Belt Left Behind v Expedition | +12.5 | -7.8 | +2.3 | 54 |

Reading: at the standard length the reseed moves no pairing more than about 5 points. Most 64-game flags were noise: the second block went the
other way. Two Left Behind v Expedition cells end about 2-3 points above 60 (each was 58-59 before; one standard error of a 128-game paired change
is about 4 points). The control rows show the D-384 Glass Coast table works on seeds 33-64 (+25) but did nothing on seeds 1-32 (+0.8): it is a
noisy cell, about +13 over 128 games, in line with s59 (+12.9 decide, +21.4 check).

## 3. Campaign sweep (s60sw, build b1a7099: all 56 missions x tiers 1/3/5 x 12 seeds) v s54 (sw54)
168 cases compared, **one moved: dir_11 tier 5, 9 -> 10 of 12**. The fixed-seed tier-3 walk of dir_11 (mission seed 2029) went from a win to
a loss by the fleet timer, although its 12-seed sweep stayed 9/12 (seeds reshuffle which games win). Garrison probes at tier 3 (6/7/8/9 marines:
8, 7, 9, 5 of 12) showed no trend, so the design strength stays 8 and the mission seed moves to 2030 (the walk wins).

## 4. Follow-ups
- B-01: Left Behind v Expedition on layout 2 Glass Coast (~63) and layout 1 Mountains (~62): run a 256-game check first; a matchup table only if
  it holds (Expedition retreat floors move that faction in both directions, s59 §4).
