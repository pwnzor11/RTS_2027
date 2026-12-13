# Session 63 balance: the Expedition tier ladder and the low-tier Left Behind

Cluster screens on build 9762ca3 (the shipped data of D-396), layout 1, size 96, 30 000 ticks, seeds 1-32 per row (64 games: every seed is
played twice with the starts swapped), paired with a control `C` on the same seeds. `A%` = A's score, (wins + draws / 2) / games. `vsC` = the
variant minus the control on the same chunks. Runner: k3s-cluster `claude/rts/s63/v63.sh` (+ `v63b.sh`, `v63c2.sh`; patches in `in/patch/`),
tally `t63.py`. Some cells were cut short (`ch=3` = 48 games) to finish in the session; the control rows on Mountains were kept as a baseline.

## 1. Expedition ladder (owner: "test both")
Variants: **T15** tier-2 army cap 16 -> 15; **N3** a navy-free build order at tier 3 too (the tier-1/2 order plus two Beacons and the Flight
Deck); **NT** both. Variants ran on Rust Belt only once the first rows were clear; Glass Coast and Mountains have the control (and T15 on Glass Coast).

Key rows (A = the Expedition):
| Row | C | T15 | N3 | NT |
|---|---:|---:|---:|---:|
| Rust Belt 3 v 2 | 39.8 | 39.1 | 38.3 | 42.2 |
| Glass Coast 3 v 2 | 32.0 | | | |
| Mountains 3 v 2 | 29.7 | | | |
| Rust Belt 2 v 1 | 64.1 | 53.1 | | |
| Glass Coast 2 v 1 | 42.2 | 41.7 | | |
| Rust Belt tier 3 v Authority / Directorate / Left Behind | 54.7 / 57.0 / 46.1 | | 28.9 / 25.0 / 30.5 | |
| Rust Belt 4 v 3 | 84.4 | | 90.6 | |

Result: **neither option fixes the ladder.** The tier-3 Expedition loses to the tier-2 one on all three maps measured (30-40 %), and on Glass
Coast the tier-1 one also beats tier 2. T15 costs the 2 v 1 row on Rust Belt (-11) and moves 3 v 2 by nothing; N3 does not move 3 v 2 and costs
the tier-3 Expedition 16-32 points against the other factions (the navy is what wins tier 3 its games). Nothing ships (D-398). The cause is
the tier-2 order itself: the navy-free order with 16 units out-builds the navy order in the mirror. Options for the owner are in
OPEN_QUESTIONS (Q-s63-1).

## 2. Low-tier Left Behind
A trace (one game, tier 1 v the Expedition tier 1) showed why it loses: the tier-1 Left Behind builds only Buggies, Hook Runners and
Scavengers, out-earns the Expedition (29 600 v 18 100 at 10 min) and makes four times the units, and loses every one of them; 40 Glide Tanks lose
7. `ai duel` at equal cost: Hook Runners, Slingers and Drifter Brutes beat Glide Tanks; Buggies, Harpoon Wagons and Organ wagons lose to them,
and Buggies lose to Marines too. The Left Behind's vehicles are the problem against the Expedition at every low tier.

Variants: **L1** tier 1 grows its unit bags (tier-2 types once the Lookout stands) and builds the Lookout 5th, tier 2 builds the Lookout 5th;
**L1t1** the tier-1 part only; **R20 / R40** tiers 1-2 call units home below 20 / 40 % health.

| Row (A = Left Behind) | C | L1 | L1t1 | R20 | R40 |
|---|---:|---:|---:|---:|---:|
| Rust Belt 1 v Authority 1 | 0.0 | 13.3 | 13.3 | 0.0 | 0.0 |
| Rust Belt 1 v Directorate 1 | 3.9 | 46.9 | 39.8 | 0.0 | 0.8 |
| Rust Belt 1 v Expedition 1 | 6.2 | 8.3 | 6.2 | 3.1 | 3.1 |
| Glass Coast 1 v Authority 1 / Directorate 1 / Expedition 1 | 0.0 / 4.2 / 3.1 | 24.2 / 38.3 / 9.4 | 24.2 / 36.5 / 9.4 | | |
| Rust Belt 2 v Authority 2 / Directorate 2 / Expedition 2 | 25.8 / 60.2 / 14.1 | 16.4 / 63.3 / 10.9 | | 29.7 / 43.0 / 12.5 | 32.8 / 29.7 / 16.4 |
| Glass Coast 2 v Authority 2 / Expedition 2 | 16.7 / 21.1 | 24.2 / 20.3 | | | |
| Rust Belt 2 v 1 | 96.9 | 50.8 | 52.3 | 98.4 | 95.3 |
| Glass Coast 2 v 1 | 92.2 | 56.2 | 34.4 | | |
| Rust Belt 3 v 2 | 78.1 | 75.0 | | 69.5 | 71.1 |

Result: retreats do nothing at tier 1 and cost the Directorate row at tier 2. Growing the tier-1 bags (L1t1) lifts tier 1 against the Authority
and the Directorate by 13-36 points but not against the Expedition, and it makes the tier-1 Left Behind as strong as its tier 2 (2 v 1 96.9 ->
52.3, Glass Coast 34.4): the ladder breaks, the same lesson as session 62. Nothing ships; owner question Q-s63-2. For a human opponent a weak
tier-1 AI is the point of tier 1, so the lead recommends leaving tier 1 alone and treating "Left Behind v Expedition" as a unit question.

## Appendix A: ladder tally (t63.py /work/out/s63a 4)
```
row                                              tag     G    A    B    D     A%    vsC
glass_coast_expedition2_v_authority2             C      64   27   36    1   43.0         ch=4
glass_coast_expedition2_v_authority2             T15    64   25   38    1   39.8   -3.1  ch=4
glass_coast_expedition2_v_directorate2           C      64   12   25   27   39.8         ch=4
glass_coast_expedition2_v_directorate2           T15    64   17   28   19   41.4   +1.6  ch=4
glass_coast_expedition2_v_expedition1            C      64   24   34    6   42.2         ch=4
glass_coast_expedition2_v_expedition1            T15    48   15   23   10   41.7   +1.0  ch=3
glass_coast_expedition2_v_left_behind2           C      64   53   11    0   82.8         ch=4
glass_coast_expedition2_v_left_behind2           T15    64   51   13    0   79.7   -3.1  ch=4
glass_coast_expedition3_v_authority3             C      64   25   33    6   43.8         ch=4
glass_coast_expedition3_v_directorate3           C      48   11   26   11   34.4         ch=3
glass_coast_expedition3_v_expedition2            C      64   18   41    5   32.0         ch=4
glass_coast_expedition3_v_left_behind3           C      64   28   32    4   46.9         ch=4
glass_coast_expedition4_v_expedition3            C      64   49   13    2   78.1         ch=4
mountains_expedition2_v_authority2               C      64   39   19    6   65.6         ch=4
mountains_expedition2_v_directorate2             C      64   29   16   19   60.2         ch=4
mountains_expedition2_v_expedition1              C      64   25   13   26   59.4         ch=4
mountains_expedition2_v_left_behind2             C      64   44   20    0   68.8         ch=4
mountains_expedition3_v_authority3               C      64   30   33    1   47.7         ch=4
mountains_expedition3_v_directorate3             C      64   23   25   16   48.4         ch=4
mountains_expedition3_v_expedition2              C      64   11   37   16   29.7         ch=4
mountains_expedition3_v_left_behind3             C      64   21   41    2   34.4         ch=4
mountains_expedition4_v_expedition3              C      16    8    1    7   71.9         ch=1
rust_belt_expedition2_v_authority2               C      64   29   32    3   47.7         ch=4
rust_belt_expedition2_v_authority2               T15    64   31   32    1   49.2   +1.6  ch=4
rust_belt_expedition2_v_directorate2             C      64   20    8   36   59.4         ch=4
rust_belt_expedition2_v_directorate2             T15    64   19    9   36   57.8   -1.6  ch=4
rust_belt_expedition2_v_expedition1              C      64   26    8   30   64.1         ch=4
rust_belt_expedition2_v_expedition1              T15    64   14   10   40   53.1  -10.9  ch=4
rust_belt_expedition2_v_left_behind2             C      64   58    6    0   90.6         ch=4
rust_belt_expedition2_v_left_behind2             T15    64   54    9    1   85.2   -5.5  ch=4
rust_belt_expedition3_v_authority3               C      64   34   28    2   54.7         ch=4
rust_belt_expedition3_v_authority3               N3     64   16   43    5   28.9  -25.8  ch=4
rust_belt_expedition3_v_directorate3             C      64   33   24    7   57.0         ch=4
rust_belt_expedition3_v_directorate3             N3     64   11   43   10   25.0  -32.0  ch=4
rust_belt_expedition3_v_expedition2              C      64   16   29   19   39.8         ch=4
rust_belt_expedition3_v_expedition2              N3     64   14   29   21   38.3   -1.6  ch=4
rust_belt_expedition3_v_expedition2              NT     64   16   26   22   42.2   +2.3  ch=4
rust_belt_expedition3_v_expedition2              T15    64   18   32   14   39.1   -0.8  ch=4
rust_belt_expedition3_v_left_behind3             C      64   28   33    3   46.1         ch=4
rust_belt_expedition3_v_left_behind3             N3     64   19   44    1   30.5  -15.6  ch=4
rust_belt_expedition4_v_expedition3              C      64   52    8    4   84.4         ch=4
rust_belt_expedition4_v_expedition3              N3     64   57    5    2   90.6   +6.2  ch=4
```

## Appendix B: Left Behind tally (s63b + s63c)
```
row                                              tag     G    A    B    D     A%    vsC
glass_coast_left_behind1_v_authority1            C      64    0   64    0    0.0         ch=4
glass_coast_left_behind1_v_authority1            L1     64   15   48    1   24.2  +24.2  ch=4
glass_coast_left_behind1_v_authority1            L1t1   64   15   48    1   24.2  +24.2  ch=4
glass_coast_left_behind1_v_authority1            R20    48    0   48    0    0.0   +0.0  ch=3
glass_coast_left_behind1_v_directorate1          C      48    1   45    2    4.2         ch=3
glass_coast_left_behind1_v_directorate1          L1     64   20   35    9   38.3  +32.3  ch=4
glass_coast_left_behind1_v_directorate1          L1t1   48   14   27    7   36.5  +32.3  ch=3
glass_coast_left_behind1_v_directorate1          R20    16    0   14    2    6.2   -3.1  ch=1
glass_coast_left_behind1_v_expedition1           C      64    2   62    0    3.1         ch=4
glass_coast_left_behind1_v_expedition1           L1     64    6   58    0    9.4   +6.2  ch=4
glass_coast_left_behind1_v_expedition1           L1t1   64    6   58    0    9.4   +6.2  ch=4
glass_coast_left_behind1_v_expedition1           R20    16    2   14    0   12.5  +12.5  ch=1
glass_coast_left_behind2_v_authority2            C      48    4   36    8   16.7         ch=3
glass_coast_left_behind2_v_authority2            L1     64   12   45    7   24.2  +11.5  ch=4
glass_coast_left_behind2_v_authority2            R20    32    5   23    4   21.9   +7.8  ch=2
glass_coast_left_behind2_v_directorate2          C      64   32   21   11   58.6         ch=4
glass_coast_left_behind2_v_directorate2          L1     48   24   14   10   60.4   -2.1  ch=3
glass_coast_left_behind2_v_expedition2           C      64   13   50    1   21.1         ch=4
glass_coast_left_behind2_v_expedition2           L1     64   13   51    0   20.3   -0.8  ch=4
glass_coast_left_behind2_v_expedition2           R20    16    3   13    0   18.8   -6.2  ch=1
glass_coast_left_behind2_v_left_behind1          C      64   59    5    0   92.2         ch=4
glass_coast_left_behind2_v_left_behind1          L1     48   25   19    4   56.2  -37.5  ch=3
glass_coast_left_behind2_v_left_behind1          L1t1   48   15   30    3   34.4  -55.2  ch=3
glass_coast_left_behind3_v_left_behind2          C      64   35   27    2   56.2         ch=4
glass_coast_left_behind3_v_left_behind2          L1     48   23   22    3   51.0   +0.0  ch=3
rust_belt_left_behind1_v_authority1              C      64    0   64    0    0.0         ch=4
rust_belt_left_behind1_v_authority1              L1     64    7   54    3   13.3  +13.3  ch=4
rust_belt_left_behind1_v_authority1              L1t1   64    7   54    3   13.3  +13.3  ch=4
rust_belt_left_behind1_v_authority1              R20    64    0   64    0    0.0   +0.0  ch=4
rust_belt_left_behind1_v_authority1              R40    64    0   64    0    0.0   +0.0  ch=4
rust_belt_left_behind1_v_directorate1            C      64    0   59    5    3.9         ch=4
rust_belt_left_behind1_v_directorate1            L1     48   20   23    5   46.9  +41.7  ch=3
rust_belt_left_behind1_v_directorate1            L1t1   64   22   35    7   39.8  +35.9  ch=4
rust_belt_left_behind1_v_directorate1            R20    48    0   48    0    0.0   -2.1  ch=3
rust_belt_left_behind1_v_directorate1            R40    64    0   63    1    0.8   -3.1  ch=4
rust_belt_left_behind1_v_expedition1             C      64    4   60    0    6.2         ch=4
rust_belt_left_behind1_v_expedition1             L1     48    4   44    0    8.3   +0.0  ch=3
rust_belt_left_behind1_v_expedition1             L1t1   64    4   60    0    6.2   +0.0  ch=4
rust_belt_left_behind1_v_expedition1             R20    64    2   62    0    3.1   -3.1  ch=4
rust_belt_left_behind1_v_expedition1             R40    64    2   62    0    3.1   -3.1  ch=4
rust_belt_left_behind2_v_authority2              C      64   13   44    7   25.8         ch=4
rust_belt_left_behind2_v_authority2              L1     64    7   50    7   16.4   -9.4  ch=4
rust_belt_left_behind2_v_authority2              R20    64   13   39   12   29.7   +3.9  ch=4
rust_belt_left_behind2_v_authority2              R40    64   17   39    8   32.8   +7.0  ch=4
rust_belt_left_behind2_v_directorate2            C      64   34   21    9   60.2         ch=4
rust_belt_left_behind2_v_directorate2            L1     64   37   20    7   63.3   +3.1  ch=4
rust_belt_left_behind2_v_directorate2            R20    64   17   26   21   43.0  -17.2  ch=4
rust_belt_left_behind2_v_directorate2            R40    64   14   40   10   29.7  -30.5  ch=4
rust_belt_left_behind2_v_expedition2             C      64    9   55    0   14.1         ch=4
rust_belt_left_behind2_v_expedition2             L1     64    7   57    0   10.9   -3.1  ch=4
rust_belt_left_behind2_v_expedition2             R20    64    8   56    0   12.5   -1.6  ch=4
rust_belt_left_behind2_v_expedition2             R40    64   10   53    1   16.4   +2.3  ch=4
rust_belt_left_behind2_v_left_behind1            C      64   62    2    0   96.9         ch=4
rust_belt_left_behind2_v_left_behind1            L1     64   28   27    9   50.8  -46.1  ch=4
rust_belt_left_behind2_v_left_behind1            L1t1   64   29   26    9   52.3  -44.5  ch=4
rust_belt_left_behind2_v_left_behind1            R20    64   63    1    0   98.4   +1.6  ch=4
rust_belt_left_behind2_v_left_behind1            R40    64   61    3    0   95.3   -1.6  ch=4
rust_belt_left_behind3_v_left_behind2            C      64   50   14    0   78.1         ch=4
rust_belt_left_behind3_v_left_behind2            L1     64   48   16    0   75.0   -3.1  ch=4
rust_belt_left_behind3_v_left_behind2            R20    64   43   18    3   69.5   -8.6  ch=4
rust_belt_left_behind3_v_left_behind2            R40    64   44   17    3   71.1   -7.0  ch=4
```
