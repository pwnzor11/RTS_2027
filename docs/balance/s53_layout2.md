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
| variant (512 games) | Auth v Exp | Ash | Glass | Mountains | Rust |
|---|---|---|---|---|---|
| C0 control (= l2v I1 game for game) | 57.7 | 53.9 | 60.2 | 54.3 | 62.5 |
| E8 `aa_cap_before_air = 8` | 51.5 | 41.4 | 58.2 | 47.3 | 59.0 |
| **E7 `aa_cap_before_air = 7` (shipped)** | **49.8** | 42.6 | 53.9 | 47.3 | 55.5 |

Both seed sets, 1024 games: E7 49.1, E8 51.5. E7 is nearer 50 and spreads less across biomes (42.6-55.5 v 41.4-59.0). Shipped as
`[matchup.layout2.expedition.authority] aa_cap_before_air = 7` (D-357). By construction only layout-2 Expedition games against an Authority
change; the control reproduced the s50 table on every piece.

## Layout 2 now (tier 3 v 3, size 96)
| pairing | seeds 65-128 | seeds 1-64 |
|---|---|---|
| Auth v Dir | 48.1 | 52.1 |
| Auth v Exp | 48.4 | 49.8 |
| Auth v LB | 51.1 | 57.0 |
| Dir v LB | 46.5 | 51.0 |
| LB v Exp | 50.6 | 52.4 |
| Dir v Exp | 56.8 | 52.5 (l2md complete, 512 games; 52.4 at 432) |

Every layout-2 pairing is in 46-57 on both seed sets. The widest per-biome cells now: Ash Auth v Exp 42.6 (seeds 1-64) and Ash Dir v LB
(33.6 in l2f1 per the s52 handoff; not in s51_layout2.md), candidates for a per-biome pass if wanted.

## Campaign: C-03 alternatives sweep (sw53 on b6c9dac, sw53b on a69369c; 12 seeds, bot wins)
| mission | t1 | t3 | t5 (sw53) | t5 after retune (sw53b) |
|---|---|---|---|---|
| auth_08b | 12 | 12 | 6 | |
| auth_11b | 12 | 12 | 12 (squads at the 32 cap) | |
| dir_08b | 12 | 11 | 12 | 5 |
| dir_11b | 12 | 8 | 1 | 7 |
| lb_08b | 12 | 12 | 11 | |
| lb_11b | 12 | 12 | 12 | 12 (seed-independent; D-349 cliff, one step below) |
| exp_08b | 12 | 9 | 12 | 11 (D-349 cliff, one step below) |
| exp_11b | 12 | 12 | 12 (seed-independent; cliff at 10 v 11 airships) | |
