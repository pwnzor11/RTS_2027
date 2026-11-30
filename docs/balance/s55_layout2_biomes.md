# Session 55: layout-2 per-biome baseline and biome-scoped screens

## Baseline l2b55 (main 1cc216c: F1 + D-354 + D-357; tier 3 v 3, size 96, layout 2; seeds 1-128, 256 games per cell, 1024 per pairing)
Runner: k3s-cluster `claude/rts/s55/` (bld55.sh, v55.sh; 384 pieces, ~3 h). First faction's win %, draws half.

```
B0 ash_plains   auth v expe n= 256 A%= 44.3 draws=15
B0 ash_plains   auth v left n= 256 A%= 59.8 draws=26
B0 ash_plains   dire v expe n= 256 A%= 54.5 draws=77
B0 ash_plains   dire v left n= 256 A%= 36.3 draws=20
B0 ash_plains   left v expe n= 256 A%= 46.7 draws=9
B0 glass_coast  auth v dire n= 256 A%= 56.2 draws=36
B0 glass_coast  auth v expe n= 256 A%= 51.0 draws=23
B0 glass_coast  auth v left n= 256 A%= 59.2 draws=49
B0 glass_coast  dire v expe n= 256 A%= 53.7 draws=83
B0 glass_coast  dire v left n= 256 A%= 53.7 draws=11
B0 glass_coast  left v expe n= 256 A%= 58.4 draws=11
B0 mountains    auth v dire n= 256 A%= 39.1 draws=66
B0 mountains    auth v expe n= 256 A%= 47.1 draws=27
B0 mountains    auth v left n= 256 A%= 47.1 draws=47
B0 mountains    dire v expe n= 256 A%= 56.2 draws=112
B0 mountains    dire v left n= 256 A%= 55.9 draws=52
B0 mountains    left v expe n= 256 A%= 49.4 draws=7
B0 rust_belt    auth v dire n= 256 A%= 49.2 draws=56
B0 rust_belt    auth v expe n= 256 A%= 54.1 draws=29
B0 rust_belt    auth v left n= 256 A%= 50.2 draws=31
B0 rust_belt    dire v expe n= 256 A%= 54.3 draws=94
B0 rust_belt    dire v left n= 256 A%= 49.0 draws=27
B0 rust_belt    left v expe n= 256 A%= 51.6 draws=8
--- pooled
('B0', 'authority', 'directorate') 1024 50.1
('B0', 'authority', 'expedition') 1024 49.1
('B0', 'authority', 'left_behind') 1024 54.1
('B0', 'directorate', 'expedition') 1024 54.7
('B0', 'directorate', 'left_behind') 1024 48.7
('B0', 'left_behind', 'expedition') 1024 51.5
```

Every pairing pools at 48.7-54.7. Cells outside 40-60: Ash Plains Directorate v Left Behind 36.3, Mountains Authority v Directorate 39.1
(below 40), and Ash Auth v Exp 44.3, Ash Auth v LB 59.8, Glass Auth v LB 59.2, Glass LB v Exp 58.4 (inside 40-60, near the edge).
The two below 40 get a biome-scoped screen (D-363 tables).

## Screen l2bs (build e7c2ae5 with biome tables; seeds 65-128, paired with B0 chunk for chunk; C0 = no table on the new build)
Results: below.
Screen l2bs (13 variants x 8 pieces): every variant identical to the baseline piece for piece (C0 too), on both rows. A local CLI check showed the
biome path works (an Expedition table with aa_needs_air / aa_cap / retreat / harass moved a game); the screened keys are inert for these factions
at tier 3: Directorate and Authority waves never retreat at tier 3 (retreat_health_pct 0 and no built-in floor), so retreat_floor_pct and
siege_commit_ratio do nothing, and harass_min_army and mopup_hunt did not move a single game in 128. Lesson: prove each key moves the target
pairing with one CLI game before a screen (S51 lesson, now per key and per faction). Next: matchup tables accept the faction build levers.
