# Handoff lessons of sessions 67 to 70 (moved out of docs/HANDOFF.md in session 73)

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
