# Session 56: the four layout-2 cells near the 40-60 edge

Baseline: l2b55 (session 55, 256 games per cell, seeds 1-128; docs/balance/s55_layout2_biomes.md). The four cells inside 40-60 but near the edge:
Ash Plains Authority v Expedition 44.3, Ash Plains Authority v Left Behind 59.8, Glass Coast Authority v Left Behind 59.2, Glass Coast Left Behind v
Expedition 58.4. First faction's win %, draws half. Build: main 81263e8 (session 55 merged). Runner: k3s-cluster `claude/rts/s56/` (bld56.sh,
v56a/b/e.sh seeds 1-64, v56d/f/g.sh seeds 65-128; pair55b.py with OFF=0 / OFF=8 pairs each piece with l2b55 chunk for chunk).
Controls C0A-C0D (no table, new build) were identical to l2b55 piece for piece on both seed halves: the pairing holds.
Every key was first proven with one CLI game per variant (seed 65, 20000 ticks): `mopup_hunt` for the Authority v Expedition was inert (dropped).

## Screens (seeds 1-64, 128 games per variant) and decides (seeds 65-128)
| cell | variant | table | d seeds 1-64 | d seeds 65-128 | 256 games |
|---|---|---|---|---|---|
| Ash Auth v Exp (44.3) | XC10 | Expedition v Authority aa_cap_before_air 10 | +11.3 | +2.7 | **51.3** |
| | XC12 | aa_cap_before_air 12 | +10.5 | | |
| | XC8 | aa_cap_before_air 8 | | 0.0 | |
| | XR10 / XR20 / XR40 | Expedition retreat_floor_pct | / +13.7 / 0.0 (inert) | +17.0 (7 pieces) / +16.1 | about 59-61 |
| Ash Auth v LB (59.8) | LR5A / LR10A / LR15A | Left Behind retreat_floor_pct 5 / 10 / 15 | -3.1 / -1.6 / -2.3 | | |
| | AR10A / AR20A | Authority retreat_floor_pct 10 / 20 | -17.6 / -25.8 | | |
| | ATA | Authority army_before_tech 15 | -6.6 | -9.4 | 51.8 |
| | LBAA | Left Behind adapt_build 1 | -7.0 | -9.4 | **51.6** |
| Glass Auth v LB (59.2) | LR5G / LR10G / LR15G | Left Behind retreat_floor_pct | +2.0 / +0.8 / +4.9 | | |
| | AR10G / AR20G | Authority retreat_floor_pct 10 / 20 | -3.9 / -10.9 | / -8.6 | **49.4** (AR20G) |
| | ATG / LBAG | army_before_tech 15 / LB adapt_build | -5.9 / +2.0 | | |
| Glass LB v Exp (58.4) | XC3G / XC5G / XC7G / XC8G | Expedition v Left Behind aa_cap_before_air | -27.2 / -16.4 / -11.7 / -8.5 | / / -2.3 / -2.3 | **51.4** (XC7G) |
| | XR20G / XR40G | Expedition retreat_floor_pct | +2.3 / 0.0 (inert) | | |
| | LAG | Left Behind adapt_build | +5.5 | | |

## Shipped (D-369)
`[matchup.layout2.ash_plains.expedition.authority] aa_cap_before_air = 10`, `[matchup.layout2.ash_plains.left_behind.authority] adapt_build = 1`,
`[matchup.layout2.glass_coast.authority.left_behind] retreat_floor_pct = 20`, `[matchup.layout2.glass_coast.expedition.left_behind] aa_cap_before_air = 7`.
Each table names one (biome, faction, enemy) and so moves only its own cell. LBAA over ATA: equal effect; it makes the weaker side adapt rather than
slowing the stronger side. XC7G over XC8G: same on seeds 65-128 (57.8 each); on seeds 1-64 XC7G 44.9 (128 games) v XC8G 50.0 (112 games), pooled 51.4 v about 53.9. Screen effects shrank on the fresh seed half for the
Expedition caps (+11.3 -> +2.7, -11.7 -> -2.3), as earlier sessions saw; the retreat floor and adapt_build effects held on both halves.

## exp_11b tier-5 re-probe (D-368)
Cloud box, main 81263e8 (MissionBot now queues aircraft, so the exp_11b walk builds jets), Scripting.Tests SeedSweep `RTS_SWEEP=exp_11b:5`, seeds 1-2,
RaidFour's tier-5 Great Dirigible count patched in a scratch copy of mission.lua: 10 -> won 2/2 (both at tick 10021), 11 / 12 / 14 / 16 -> lost 2/2.
The cliff is where session 53 found it (10 v 11); tier 5 stays 10 (D-349).
