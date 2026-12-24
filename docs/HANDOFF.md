# Handoff: Session 72 — play the eight new types and the new ore fields, then the release candidate
Last commit: `docs: Session 71 handoff` on integ-s71 (PR #163; the merge commit lands it). Laptop folder: `git checkout main; git pull`.
Where things stand: all twelve new types of the proposal are in (D-440, D-443) and the ore fields are drawn as part of the ground (D-447). All 24 pairings of AI tiers 2-5 are in the 35-65 % band on the first map layout.
**The second layout is not:** Authority v Expedition is about 90 % at tier 4 and 86 % at tier 5, Authority v Directorate 81 % at tier 4. That was so before the new types (docs/balance/s71_session.md section 4); session 70 had measured only three of those rows.
It touches only skirmish maps with the map style "Zoned", which is opt-in; the default style is layout 1.
**No release tag exists for this code:** the owner tags `v1.0.0-rc2` on main.

## Start here (session 72; shown to the user as the plan; nothing starts until they say go)
**Ask first:** Q-s71-1 (engine rules), Q-s71-2 (names, numbers, unlock missions), and whether M22-08 (the second layout) comes before or after the release candidate. Recommendation: after rc2, before v1.0.0 (it is AI data for an opt-in map style).
0. Owner: play the eight types and look at the ore fields (USER_CHECKS session 71).
1. M22-08 (order as the owner chose): tiers 4-5 on layout 2, the map style "Zoned". Rows: Authority 4 and 5 v Expedition, Authority 4 v Directorate 4, Left Behind 4 v Expedition 4, Directorate 3 v Expedition 3. Measure all 30 rows at 128 games first; far-out rows get an army cap as in D-442.
   Then the two layouts together at 256 games.
2. Tag: `git fetch origin; git tag -a v1.0.0-rc2 -m "1.0.0 release candidate 2" origin/main; git push origin v1.0.0-rc2`. Then check the release run.
3. Owner checks that gate `v1.0.0` (D-405): M9-15 two-PC LAN with the Firewall prompt and Wi-Fi; M7-14 a human game as the Expedition; M10-27 one mission with sound; USER_CHECKS sessions 66-71.
4. Fix what the checks turn up (developer notes: Debug build, Ctrl+F1, then `/process-new-notes`). Tag `v1.0.0` with the owner's go (annotated, notes from docs/RELEASE_NOTES_1.0.md).
5. Leftovers by choice: M20-07 AI engineers and transports; tiers 4-5 on Mountains and Ash Plains; Directorate v Expedition draws (30-40 %); the s67 leftovers (#69, lb_11b walk home, #41 for exp_01 / exp_06, #58, PT-101, PT-102, PT-112).

## Half-finished work
- Nothing in code. Cluster jobs s71-w (all rows on layout 2) and s71-x (the same without the new types) kept running when the laptop went offline; read them first:
  `python3 cl.py k '-n work exec deploy/toolbox -- sh -c "python3 /work/in/s71/dt.py s71-x s71-w"'` in the laptop folder k3s-cluster/claude (tag C = shipped, O = without the eight types).

## Waiting on the user
- Q-s71-1, Q-s71-2; the release-candidate tag; the owner checks above.
- Delete merged branches on GitHub (the session proxy refuses deletes): integ-s65 to integ-s71, integ-s67w2 to w4, docs-s69-answers, docs-s66-tag, wp/s67-voice, wp/s65-tut, exp/s66-a11k.
- Cluster: huntsman has been off the network since 2026-12-20: check its power brick and fan. queen stays cordoned for Tdarr.

## How to run this session
- Session 71 lessons:
  - **A counter that wins nothing still costs army:** detectors and anti-air bought by the AI lost 5-20 points wherever the enemy did not bring what they counter. Buy expensive specialists only while ahead (`_planner.Ahead`).
  - **Measure "without" on the same seeds before blaming a change:** Authority 4 v Expedition 4 on layout 2 read 93 % and looked like the new types' fault; without them it is the same.
  - **Never edit data while a suite runs from that tree:** one baseline run showed 61 false failures.
  - **New mission rewards break the exact reward pins** (tests/Scripting.Tests S48-S53): `grep -rn UnlocksOnWin tests` before pushing.
  - **Render work can be judged without the game:** `tools/terrain_dump` writes a baked map; a small program that bakes one test field per density shows the whole range in a second. Then one real run in Xvfb: the full game needs more than the
    cloud box's 8 GB, so use a throwaway worktree with most unit sprites deleted from its output folder.
  - **A texel may read only the 3x3 cells around it** (`CellGrid.RepaintSet`), or mining leaves stale edges; TerrainFieldTests proves it.
  - New detector or gun that needs water, power or set-up: see `SpecialistManager` and D-444.
- Session 70 lessons:
  - **Measure every tier, not only 3-5:** tier 1 had been out of the band since it was built, and no table showed it.
  - **A new unit is a counter, so give it to the AI per enemy:** the same unit helped one pairing by 10 points and hurt another by 12. Unit lists work in `[matchup...]` tables and their `.tierN` subtables.
  - **`army_cap` has a cliff:** 22 units 72 %, 18 units 39 %. Use it for rows that are far out, never to polish.
  - **Two counters can cancel:** Pike Crews kill Flail Crawlers; screen the units together before shipping.
  - **Pause the series before a build:** series pods that wait for the build hold its slots (`par.sh <job> 0`). A `--cpu 800m` build gets in; a 2-CPU one waits for ever.
  - **Check the size of an uploaded file:** one `kjob.py put` left a 143-byte patch as 9 MB of padding on the share, and its pods failed on every retry.
  - `rts/s70/cutrow.py` adds a skip line to a running job; `tab.py` and `md.py` print the tables.
  - Adding a unit row shifts the type indices: three pinned hashes move (Game SkirmishDefaultHash and MissionAiMove, Scripting MissionBotAi, AI WaveCommit). Prove it by putting the old data/rules back once.
  - **LFS art can be pushed from the cloud box now** (`git push` uploaded sprites and pictures); the bundle route through the laptop is not needed.
  - New unit checklist: rules, sounds, Archive, sprites (tools/art), booklet hero, techs that list types, mission rewards, README counts, roster tests, duel fixtures, AI lists.
- Session 69 lessons:
  - **Put settings back one at a time.** Nine variants that each returned one tier-4/5 setting to its tier-3 value (`mkk.py`) named the cause in one 30-minute screen; s66 had tried one lever.
  - **8-24 games are not a measurement:** Left Behind v Expedition read 65 % on 24 games and 77 % on 64. Use 64 to choose, 256 to report.
  - **Run one game of a new build by hand before submitting a list.** Two submissions did nothing: the runner looked for the build in another folder, and Tools finds `data/mapgen` beside its own
    program but `data/ai` from the working folder. Identical results for different variants mean the variant was not read.
  - **`Tools ai match` gives the same games on the cloud box and on both cluster architectures**, so small screens run here (16 Left Behind mirror games a minute on 2 cores) while the cluster does long rows.
  - Experiment builds without a commit: `x69.sh` runs any Tools folder put in `/work/bin/rts/s69exp/` (with a `data` link).
  - `kjob.py submit ... --priority screen` (new) takes the next free slot before other batch pods and never evicts one: small screens pass a long series.
  - The jobs keep running when the laptop is offline; only the results wait.
  - Matchup tier tables accept `army_cap` / `army_cap_until_tick`; the lever is steep (1 200 ticks more moved a row by 17-37 points).
- Session 68 lessons:
  - **"Fixed" in an audit table can mean "text reworded":** ROSTER-AD-01 closed the slow Interceptor by dropping the word "fast". Check the data, not the status column.
  - **The AI holds its own profile:** a change to `AiDriver`'s profile reaches the AI only through `RecruitAi.Start`. Compare two builds game by game: 15 of 24
    identical games showed the new key did nothing.
  - **A share of purchases is not a share of money:** 30 % of the buys at 3x the price took half the credits. `roster_mix` counts credits.
  - **A unit's numbers live in missions too:** a tougher Great Dirigible lost exp_11 at tiers 1-3, a fast Interceptor lost exp_09. Run the walks after every unit change.
  - Without the cluster: size-96 games run at about 4 a minute on the 2-core cloud box; full suites take about 50 minutes with games running beside them.
  - Lessons of sessions 4-60 are in docs/archive/HANDOFF_LESSONS_s4-s60.md.
- Session 67 lessons:
  - **Verify a playtest report before fixing it:** 13 of 161 items were wrong or not reproducible; ten Haiku helpers with the rig took ~1 h.
  - **Walks must play with the AI on:** without it, 15 missions "won" that a player could not; with it, every number change must be re-walked.
  - **Walk results are timing-sensitive:** a 19 v 20 tick re-order period flipped drill_raid; lb_12 flipped on an unrelated engine fix. Retune
    with margin (win well inside the limit) and check by nudging the walk's re-order period (e.g. 97/99/101) — the verdict must not change.
  - **A "tests v game" difference is usually different input:** prove it with a per-tick state-hash parity test before suspecting the harness
    (tests/Game.Tests/S67/WalkGamePathParityTests.cs).
  - **Run full suites on the cluster, not on the 2-core cloud box:** one job, one test project per index (claude/rts/s67/tst67.sh), ~40 min;
    the whole AI-on walk table is ~4 min as 60 indices. Never `pkill -f` a pattern helpers also use.
  - **A data wave can break tests far away:** the voice wave broke 40 mission tests that asserted "text only"; a tier-5 pass broke two tier-5
    "wins" tests; check `grep` for assertions on the thing you change before a wave lands.
  - **Golden hashes:** re-pin only after reverting each suspected cause once (s67 did this three times: D-419/PT-46, PT-72/PT-121, wave 3).
  - **Plain per-tier tables hide from a `Pick(` regex:** the first tier-5 pass missed nine `{a,b,c,d,e}` tables.
  - The Field Manual builds in the cloud box: `git lfs pull --include "art/booklet/**"` works through the proxy; Playwright Chromium is there.
  - Read GitHub Actions logs in the built-in browser (`/commit/<sha>/checks/<job>/logs`), and open PRs with `gh api .../pulls` (no GraphQL).
- Lessons of sessions 63-66: docs/archive/HANDOFF_LESSONS_s63-s66.md; of sessions 61-62: docs/archive/HANDOFF_LESSONS_s61-s62.md.
