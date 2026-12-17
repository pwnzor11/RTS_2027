# Session 66 balance pass (before version 1.0)

Owner brief: a whole-game look (units, maps, seeds, factions) and a final fix inside the lore; the lead merges what passes the gates (tier-3
rows in 35-65 %, ladder order kept, campaign sweep unchanged), and ships the best measured set if rows still miss (D-405). First faction's
win %, draws count half. Size 96, 30 000 ticks, `ai match --a tiered:N --b tiered:N`. Cluster jobs s66* (scripts: k3s-cluster
`claude/rts/s66/`: v66.sh row runner, sub.sh, patch files; tally `/work/in/s63/t63.py`). Capacity this night: 7 Pis + prince (huntsman
restarted twice under load and was found cordoned; queen cordoned for Tdarr), about 1.3-2.5 pieces a minute.

## 1. Where the shipped build stood (main e7b780a, layout 1, tier 3 v tier 3, 128 games a row, job s66base)
All 24 rows were inside the band: lowest Mountains Authority v Directorate 39.8, highest Glass Coast Authority v Directorate 62.1.
Draws 0-34 % a row (highest: Authority v Directorate on Ash Plains and Glass Coast). So the tier-3 table needed no unit change; the
real problems were in the tier ladders and the low and high tiers (§4, §5).

## 2. Unit-number candidates (audit: /home/claude/audit66 in the session workspace; duel matrix of 26 core units at 5 000 credits)
Findings: Left Behind vehicles lose cost for cost (Harpoon Wagon v Glide Tank -683 permille, Buggy v Marine -809); range decides most duels
(Rocket Truck wins 20 of 20 pairings, Landtrain 19, Marine 17); the Hook Runner (120) is strictly worse than the Scavenger (54).
Tested on the cluster against the same seeds (64 games a row, tier 3, build e674441):
| Variant | Authority v Left Behind (Rust / Glass) | Directorate v Left Behind (Rust / Glass) | Left Behind v Expedition (Rust) |
|---|---|---|---|
| control | 50.8 / 47.9 | 35.9 / 47.7 | 56.2 |
| H: Harpoon damage 55->65, rate 45->40, range 1280->1536, health 260->320 | 28.1 / 29.7 | 26.0 / 36.7 | 76.6 |
| HB: H + Buggy 300->260 and health 120->150 + Hook pistol damage 5->7, range 512->640 | 33.6 / 25.0 | 28.9 / 39.1 | 74.2 |
| HBM: HB + Marine cost 130->150 | 33.6 / 25.0 | 28.9 / 37.5 | 80.5 |
**All three rejected:** a unit buff applies at every tier, and tier 3 was already balanced, so each one pushed the Left Behind 15-25 points
out of the band. Unit numbers stay as shipped. The Left Behind's weakness is at AI tiers 1-2 (bags and build order), not in the units.

## 3. A-11 gap-free AI base sites and the table (D-408, D-416)
The gap-free rule made whoever had it stronger, so it could not go to every faction:
- With the rule the Expedition's base stopped at 7 buildings (no Anchorage, no Shipyard): it never prefers a touching site and falls back
  to its old one-cell rule; its games are the same as before in the rows compared.
- The Left Behind with the rule gained on everyone (Left Behind v Expedition Mountains 59.0 -> 73.4, Rust Belt 46.9 -> 67.7; 64 games):
  it keeps the old rule outright; its games against the Expedition are identical to the shipped build (checked game for game on Rust Belt).
- A "compact" variant (touching preferred) gave identical games to the two-cell variant on all 12 rows (the sim does not let them touch).
Final rule: the Authority and the Directorate only. Tier-3 layout-1 table on the final rule (builds 3936034 / d48df34 / e8984ca, which play
the same for these rows; 128 games where two seed blocks were run, else 64):
| Row | Rust Belt | Glass Coast | Mountains | Ash Plains |
|---|---|---|---|---|
| Authority v Directorate | 59.8 (128) | 61.2 (112) | 46.9 | 44.5 |
| Authority v Left Behind | 50.8 | 49.2 | 57.0 | **34.8** (128) |
| Authority v Expedition | 54.7 | 51.6 (128) | 57.0 | 59.0 (128) |
| Directorate v Left Behind | 47.7 | 46.9 | 50.0 | 37.5 (128) |
| Directorate v Expedition | 43.8 | 57.8 (128) | 55.5 (128) | 62.1 (128) |
| Left Behind v Expedition (as shipped, 128) | 46.9 | 50.4 | 59.0 | 41.4 |
23 of 24 rows in the band; Ash Plains Authority v Left Behind is 34.8 on 128 games (40.6 on the shipped build; one standard error is about
4 points). No table was added for it: it is inside the noise of the band edge. Glass Coast Directorate v Expedition read 67.2 on seeds
1-32 and 48.4 on seeds 33-64 (the noisy cell of s60); lowering its D-384 floor (85 -> 60 or 40) overshot (35.9, 29.7 on seeds 33-64), so
it stays.

## 4. Ladder repairs that shipped (D-415; skirmish only, as matchup tier tables, so campaign missions do not change)
Left Behind tier 1 (control -> shipped; Rust Belt 64 games in two blocks, Glass Coast 32):
| Row (Left Behind's win %) | Rust Belt | Glass Coast |
|---|---|---|
| tier 1 v Authority 1 | 0 -> 20 | 0 -> 34 |
| tier 1 v Directorate 1 | 1 -> 30 | 5 -> 33 |
| tier 1 v Expedition 1 | 8 -> 45 | 12 -> 47 |
| 2 v 1 | 98 -> 77 | 88 -> 62 |
| 3 v 2 | 78 -> 66 | 66 -> 64 |
| tier 2 v Authority 2 | 27 -> 49 | 31 -> 39 |
| tier 2 v Directorate 2 | 52 -> 65 | 64 -> 72 |
| tier 2 v Expedition 2 | 36 -> 42 (48 games) | 47 -> 38 (16 games) |
Levers: tier 1 `grow_bags = 1` and the Lookout built 5th (the s63 L1t1 idea, which alone made tier 1 equal to tier 2: 2 v 1 50 %), plus tier 2
`expansion_tick = 6000` to keep tier 2 ahead (9000 lost 2 v 1 on Glass Coast, 40.6). Cost: tier-2 Left Behind v Directorate is now about 70 %.
`focus_fire` and `enemy_aware_mix` cannot be set in a tier override (the loader refuses them).

Directorate tiers 4-5 (`respond_to_attacks = 0`, as D-287 for the Authority and D-291 for the Expedition; Rust Belt, 64 games in two blocks unless noted):
| Row | control | shipped |
|---|---|---|
| Directorate 4 v 3 | 15.6 | 82.0 |
| Directorate 5 v 3 | 53.9 | 85.4 (48) |
| Directorate 5 v 4 | 87.5 | 75.0 (48) |
| Authority 4 v Directorate 4 | 90.6 (32) | 56.2 (32) |
| Directorate 4 v Left Behind 4 | 17.2 (32) | 56.2 (16) |
| Directorate 4 v Expedition 4 | 21.9 (32) | 31.2 (32) |
| Authority 5 v Directorate 5 | 82.3 (48) | 64.1 |
| Directorate 5 v Left Behind 5 | 53.1 | 63.3 |
| Directorate 5 v Expedition 5 | 18.8 | 21.9 |
Glass Coast (16 games a cell so far) points the same way: 5 v 3 50 -> 75, Authority 4 v Directorate 4 81 -> 56.
The final build (31c1464) was checked against the variant runs: the rows read so far are identical game for game or equal in the tally.

## 5. Found and not fixed (for the release notes and the next pass)
- **Left Behind ladder at the top:** 4 v 3 32.8 %, 5 v 4 23.4 %, 5 v 3 45.3 % (Rust Belt, 32 games): tier 3 is its strongest AI. `respond_to_attacks = 0`
  at tiers 4-5 made it worse (5 v 3 6 %). Its tier 3-4 caps are held in code (LeftBehindTactics), so this needs a code lever.
- **Tier 5 across factions** is not in a band: Directorate 5 v Expedition 5 about 20 %, Authority 5 v Left Behind 5 78 %, Authority 5 v Expedition 5 27 %
  (older build, 32 games). The 35-65 % goal has only ever been measured and tuned at tier 3.
- **Expedition low tiers** (C rows, 16-32 games, older build): 2 v 1 72, 3 v 2 66, 4 v 3 78: the ladder is in order on current data (the s63
  inversion was the D-396 data). Authority 2 v 1 read 37.5 on 16 games (60.4 on 256 in s41): not re-measured.
- Draws: 0-34 % a row at 30 000 ticks, highest for Authority v Directorate. No lever tried this session.
- Layout 2 was not re-measured on the final build (three rows read 46.9-51.6 on the shipped build before the run was cut for time): A-06 stays off (D-417).

## 6. Other checks
- Campaign bot sweep (sw66, build e8984ca, 56 missions x tiers 1/3/5 x 12 seeds) against sw65: 166 cases compared, none moved.
- Every mission with the real AI and an idle player (mc66, build 3936034, 18 000 ticks): no script error in the pieces finished (see SESSION_LOG).
- A-10 commander rerun: D-413.
