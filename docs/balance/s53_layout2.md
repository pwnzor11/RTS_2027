# Session 53: layout-2 Authority v Expedition

Starting point (s51, F1 + D-354): layout 2, tier 3 v 3, size 96, Auth v Exp 56.1 on seeds 65-128 (l2f1) and 57.7 on seeds 1-64 (l2v I1), the
highest remaining layout-2 row. s51 showed the Expedition's anti-air-only Sparkers are an Expedition-wide drag (`aa_needs_air = 1` for every
enemy: Auth v Exp 20.7, much too far). With the D-353 matchup tables a lever can touch this one cell only:
`[matchup.layout2.expedition.authority]` in data/ai/difficulty.toml. The Expedition's own `aa_cap_before_air` is 10 (D-266).

Runner: k3s-cluster `claude/rts/s53/` (v53.sh screen, chunks 8-15; v53d.sh decide, chunks 0-7), build 64206eac (its data has F1; the patch adds
the table). Tally: `/work/in/s51/tally51.py`. First faction's win %, draws half.

## Screen (job l2ae, seeds 65-128, paired with l2f1: 56.1)
| variant | Auth v Exp (512 games) | Ash | Glass | Mountains | Rust |
|---|---|---|---|---|---|
| F1 control (l2f1) | 56.1 | | | | |
| E8 `aa_cap_before_air = 8` | 51.4 | 46.1 | 50.4 | 52.7 | 56.2 |
| E7 `aa_cap_before_air = 7` | 48.4 | 46.1 | 48.0 | 46.9 | 52.7 |
| E6 `aa_cap_before_air = 6` | 44.5 | | | | |
| E5 `aa_cap_before_air = 5` | 41.6 (480) | | | | |
| R2 `retreat_floor_pct = 20` | 63.9 (480) | | | | |
| R3 `retreat_floor_pct = 30` | 59.6 (416) | | | | |

The cap is a smooth lever (about 3 points per step). A lower retreat floor helps the Authority here (the opposite of its small help against the
Directorate in s51). E7 and E8 go to the decide.

## Decide (job l2aed, seeds 1-64, paired with l2v I1: 57.7; C0 = no table on this build)
Results: below.
