# Session 64: the Expedition's navy-free tiers 1-2 only against the Authority (D-399)

Code: per-tier subtables in matchup tables (`[matchup.layout<n>.[<biome>.]<faction>.<enemy>.tier<N>]`, helper package S64-MTIER, tests in
tests/AI.Tests/S64/MatchupTierTests.cs). Data: the Expedition's `[faction.expedition.tier1|2]` back to the s42 rows (caps 10/14, navy order);
`[matchup.layout1|2.expedition.authority.tier1|2]` carry D-396's navy-free order with caps 12/16.

## Identity check (cluster job s64a, k3s-cluster `claude/rts/s64/`)
New build 2cade40 (own data) against build 9762ca3 with the D-396 data (`C`, for the Authority rows) or with the pre-D-396 rows (`OLD`, for the
others); Rust Belt and Glass Coast, seeds 1-8 (16 games a row), tiers 1-2 against every faction plus the ladder rows 2 v 1 and 3 v 2.
**All 16 rows identical game for game** (same winner and end tick in every game; `p64.py`). So the s62 decide numbers hold without a new
table: against the Authority tier 1 27.3 %, tier 2 60.2 % (D-396); against the Directorate 15.2 % / 53.4 %, the Left Behind 81.2 % / 55.5 %,
ladder 2 v 1 60.9 %, 3 v 2 68.6 % (the pre-D-396 rows, 256 games each, docs/balance/s62_session.md).

## Campaign sweep (job sw64)
All 56 missions at tiers 1, 3 and 5, 12 seeds: compared with s62sw, 168 cases, **none moved** (missions have no generator layout, so no
matchup table applies; the faction tier rows are back to s42's, which the campaign was tuned on).
