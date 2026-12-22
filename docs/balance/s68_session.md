# Session 68 balance notes (2026-12-22)
Cloud box, 2 cores (the cluster was not reachable). Size 96, layout 1, Glass Coast and Rust Belt, 30 000 ticks, same seeds for both builds, starts swapped.
Columns: wins - losses - draws, then wins plus half the draws. Small samples (8-24 games a row): good for "did something break", not for fine tuning.
base = main 6c1ce60. s68 = this session (the Left Behind v Expedition row before its last change; see below).

## Tier 5, all pairings (base 16-20 games, s68 24)
```
authority    v directorate  5v5 *             9- 6- 5  57.5%  13- 7- 4  62.5%
authority    v expedition   5v5 *             2-16- 2  15.0%   7-14- 3  35.4%
authority    v left_behind  5v5 *            12- 6- 2  65.0%  15- 9- 0  62.5%
directorate  v expedition   5v5 *             3-10- 3  28.1%   5- 6-13  47.9%
directorate  v left_behind  5v5 *            11- 5- 2  66.7%   9-12- 3  43.8%
left_behind  v expedition   5v5 *             8- 7- 1  53.1%  18- 5- 1  77.1%
```
Left Behind v Expedition with the final data (no Expedition navy against the Left Behind): 15-8-1, 64.6 %.

## Tier 4 (8 games a row)
```
authority    v directorate  4v4 *             5- 1- 2  75.0%   4- 1- 3  68.8%
authority    v expedition   4v4 *             0- 8- 0   0.0%   3- 3- 2  50.0%
authority    v left_behind  4v4 *             4- 4- 0  50.0%   5- 3- 0  62.5%
directorate  v expedition   4v4 *             3- 4- 1  43.8%   2- 4- 2  37.5%
directorate  v left_behind  4v4 *             2- 5- 1  31.2%   2- 5- 1  31.2%
left_behind  v expedition   4v4 *             4- 3- 1  56.2%   3- 5- 0  37.5%
```
## Ladder (12 games a row)
```
authority    v authority    4v3 *             8- 4- 0  66.7%   5- 5- 2  50.0%
authority    v authority    5v3 *            11- 1- 0  91.7%   8- 3- 1  70.8%
authority    v authority    5v4 *             8- 3- 1  70.8%   7- 3- 2  66.7%
directorate  v directorate  4v3 *             4- 5- 3  45.8%   4- 6- 2  41.7%
directorate  v directorate  5v3 *            10- 0- 2  91.7%   8- 2- 2  75.0%
directorate  v directorate  5v4 *             8- 0- 4  83.3%  10- 1- 1  87.5%
expedition   v expedition   4v3 *            10- 2- 0  83.3%   6- 4- 2  58.3%
expedition   v expedition   5v3 *             9- 0- 3  87.5%   8- 3- 1  70.8%
expedition   v expedition   5v4 *             5- 2- 5  62.5%   3- 2- 7  54.2%
left_behind  v left_behind  4v3 *             0-12- 0   0.0%   0-12- 0   0.0%
left_behind  v left_behind  5v3 *             3- 9- 0  25.0%   6- 6- 0  50.0%
left_behind  v left_behind  5v4 *             2- 9- 1  20.8%   4- 7- 1  37.5%
```
Tier 5 still beats tier 3, but the lead of tier 5 over tier 3 shrank (about 90 % to 70-75 %) for the Authority, the Directorate
and the Expedition: dearer mixed armies are a little weaker than the best unit massed. Left Behind: tier 5 is now level with tier 3, tier 4 still loses to it (B-09, open).

## Tier 3
24 games (one seed, all pairings): 22 identical move for move; Authority v Expedition on Rust Belt differs (Ironbound, D-432). The s66 table stands.

## Unit duels at equal cost (`Tools ai duel`)
| Duel | Before | After |
|---|---|---|
| 8 Bulwark v 9 Heavy Tank | tanks win, 3 left | Bulwarks win, 4 left |
| 4 Ironbound v 36 Riflemen | rifles win, 34 left | rifles win, 16 left |
| 4 Ironbound v 12 Rocketeers | rockets win, 11 left | rockets win, 11 left |
| 8 Ironbound v 9 Heavy Tank | not run | Ironbound win, 4 left |
Three new fixtures in data/balance/duels.toml.
