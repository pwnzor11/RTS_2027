# Session 51: F1 decide, ship, and Directorate v Expedition on layout 2

## F1 decide (job l2f1 on 3b50e60e)
F1 = I1 + `main_dist = 10` + `main_dist_sea = 7`, all four biomes; tier 3 v 3, size 96, layout 2, chunks 8-15 = seeds 65-128, 128 games per row.
First faction's win %, draws half. Tally script: k3s-cluster `claude/rts/s51/tally51.py <dir> <tag>` (on /work/in/s51/).

| pairing (512 games) | seeds 1-64 (s50) | seeds 65-128 (decide) |
|---|---|---|
| Auth v Dir | 52.1 | 48.1 |
| Auth v Exp | 57.7 | 56.1 |
| Auth v LB | 57.0 | 51.1 |
| Dir v LB | 51.0 | 46.5 |
| LB v Exp | 52.4 | 50.6 |
| Dir v Exp | 79.5 | 77.1 |

Per biome, Dir v Exp: Ash 77.0, Glass 76.6, Mountains 77.0, Rust 78.1. Mirrors (wins by start corner, start 0 / start 1): Authority 49.1-52.1 %,
Directorate 41.0 (Ash, 50/72), 49.5, 52.2, 55.1 %, Expedition 43.5-50.0 %, Left Behind 44.7-55.1 %. Five pairings in 46-57: F1 ships (D-351).

## Shipping F1
- biomes.toml carries the four `[biome.<key>.layout2]` tables. The design-16 "resource per start" lower bound is reported only for such tuned
  mains (D-352): before that, every generation attempt failed it (2-4 s per map). Medium 2-player maps are unchanged by D-352 (64 hashes compared).
- Tests: MapGenLayout2KeysTests builds the v6 defaults from the shipped file with its layout2 tables stripped (BaseText); the shipped-file test
  pins F1; harvest-distance mean band 100..270 (F1 244-258); Glass money pin 312 -> 246.

## Directorate v Expedition: why (job diag51b, F1 tree, seeds 65-72)
- Economy is not it: income at 3/5/10 min is level (Directorate harvest v Expedition harvest + shipments), and Expedition credits spent on units
  (excluding the free Supply Tenders that the ledger prices at 1500) match the Directorate's (~990k v ~945k over 16 games).
- The armies are: the Directorate fields 3535 Conscripts (80 credits) plus Rocket Trucks; the Expedition spends a third of its unit money on
  Sparkers (anti-air only, 519 built) and Glide Tanks. `ai duels` at 4000 credits: Conscripts beat Sparker, Glide Tank and Skimmer 8-0; only Marines
  and Canister Skiffs beat Conscripts. Rocket Trucks beat everything but the Sparker + Glide Tank mix.
- The Expedition base sits on the coast (landing depot) with few field cells near it (5-15 v the Directorate's 46-79 at 1500 ticks), but its
  shipments make up the difference.
So the lever is the Expedition's army mix against cheap infantry, an AI matter, which is not layout-scoped today (D-348).

## Screen (job l2ai, AI data on top of F1, Dir v Exp rows on chunks 8-15, paired with l2f1)
A4 `aa_cap_before_air = 4`, AN `aa_needs_air = 1`, RF `retreat_floor_pct = 20`, NR = AN + RF; AN also on Auth v Exp and LB v Exp.
Results: below.

| variant (l2ai, 512 games per pairing unless noted) | Dir v Exp | Auth v Exp | LB v Exp |
|---|---|---|---|
| F1 (l2f1, same seeds) | 77.1 | 56.1 | 50.6 |
| A4 `aa_cap_before_air = 4` | 64.1 | ~40 (l2g, partial 176) | ~38 (l2g, partial 160) |
| AN `aa_needs_air = 1` | 56.8 | 20.7 (464) | 20.1 (448) |
| RF `retreat_floor_pct = 20` | 73.7 | | |
| NR = AN + RF | 45.5 | | |

Layout-1 guard (job l1ai, seeds 1-64, control C v AN, still running at hand-off): control Dir v Exp 46.9 (208 games), Auth v Exp 60.9 (64),
LB v Exp 45.1 (112). Reading: Sparkers are an Expedition-wide drag that its other strengths offset against the Authority and Left Behind; only
the layout-2 Directorate pairing exposes it. No global AI key fits; Q-102 asks for the scope of an override.

## Q-102 (a): the matchup table (D-353, D-354)
`[matchup.layout2.expedition.directorate]` in data/ai/difficulty.toml; the driver applies it only on layout-2 maps to an Expedition slot with a
Directorate enemy. Build 6802a8ec forgot to hand the keys to the Recruit AI (screen M4 = control); fixed in 64206eac.

| job l2m2 (64206eac, seeds 65-128, paired with l2f1) | Dir v Exp |
|---|---|
| C0 control (no table; 64/64 pieces identical to l2f1) | 77.1 |
| M4 `aa_cap_before_air = 4` | 64.1 |
| M2 `aa_cap_before_air = 2` | 62.5 |
| **MN `aa_needs_air = 1` (shipped)** | **56.8** |

Untouched-row proof: Auth v Exp under MN data = l2f1 on all 32 pieces. Decide on seeds 1-64 (job l2md): MN Dir v Exp 52.4 (432 games; Ash 51.6,
Glass 53.9, Mountains 54.5, Rust 49.6), against F1/I1 79.5 there. Layout 2 now: all six pairings in 46-57 on seeds 65-128.
