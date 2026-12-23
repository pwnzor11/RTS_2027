# Handoff: Session 71 — play the four new units, then the release candidate
Last commit: `docs: Session 70 handoff` on integ-s70 (PR #162; the merge commit lands it). Laptop folder: `git checkout main; git pull`.
Where things stand: four new units are in (D-440, D-441); all 30 pairings of AI tiers 1-5 are in the 35-65 % band over two maps and every tier beats the one below. 1.0 was held for this; nothing else is known to be
missing except the owner's checks. **No release tag exists for this code:** the owner tags `v1.0.0-rc2` on main.

## Start here (session 71; shown to the user as the plan; nothing starts until they say go)
**Ask first:** Q-s70-1 (keep the four units as they are?), Q-s70-2 (unlock missions), Q-s70-3 (the other eight types: after 1.0?).
0. Owner: play the four units (USER_CHECKS session 70), then tag: `git fetch origin; git tag -a v1.0.0-rc2 -m "1.0.0 release candidate 2" origin/main; git push origin v1.0.0-rc2`. Then check the release run.
1. Owner checks that gate `v1.0.0` (D-405): M9-15 two-PC LAN with the Firewall prompt and Wi-Fi; M7-14 a human game as the Expedition; M10-27 one mission with sound; USER_CHECKS sessions 66-70.
2. Fix what the checks turn up (developer notes: Debug build, Ctrl+F1, then `/process-new-notes`).
3. Tag `v1.0.0` with the owner's go (annotated, notes from docs/RELEASE_NOTES_1.0.md).
4. Leftovers by choice: M21-07 the other eight types; M20-07 AI engineers and transports; tiers 4-5 on Mountains, Ash Plains and layout 2; Directorate v Expedition draws (30-40 %); the s67 leftovers (#69, lb_11b walk
   home, #41 for exp_01 / exp_06, #58, PT-101, PT-102, PT-112).

## Half-finished work
- Nothing in code.

## Waiting on the user
- Q-s70-1..3; the release-candidate tag; the owner checks above.
- Delete merged branches on GitHub (the session proxy refuses deletes): integ-s65 to integ-s70, docs-s69-answers, wp/s67-voice, wp/s65-tut, exp/s66-a11k, docs-s66-tag.
- Cluster: huntsman has been off the network since 2026-12-20: check its power brick and fan. queen stays cordoned for Tdarr.

## How to run this session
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

- Session 66 lessons:
  - **Measure the shipped build first.** The 128-game table of main showed all 24 tier-3 rows in band before any change; the real problems
    were in the ladders (tier 1 and tiers 4-5), which the tier-3 table never shows. Run ladder and cross rows at tiers 1, 2, 4, 5 next to it.
  - **Unit buffs move every tier:** three Left Behind unit packages each pushed tier 3 15-25 points out of band. Use tier-scoped AI data for a
    tier problem, unit numbers only for a problem that shows at every tier.
  - **An AI quality fix is a strength change:** gap-free base sites (A-11) made its user stronger; giving it to one faction moved its rows.
    Screen a behaviour fix per faction against the same seeds before merging it, and run the full AI.Tests after EVERY merge of helper
    branches (a helper reported 532/532 while three Expedition tests failed on its branch).
  - **Tier keys in matchup tables keep the campaign out of a skirmish change** (`[matchup.layoutN.<f>.<enemy>.tierN]`; layout rows apply first,
    biome rows on top). A local one-seed game proved the matchup form equal to the faction-tier form before the cluster run.
  - **Skip finished pieces by name** (`[ -s $OUT/r/$NAME.c$CH.md ] && exit 0` in v66.sh): a list can then be cut, reordered and resubmitted
    under the same job name. A job name cannot be reused while the old Job object exists (immutable): `kjob.py delete` first.
  - A 400m-CPU pod fits beside four 800m pods on a Pi (API commander games ran this way); a 150m pod fits on a full prince.
  - Kokoro on the cluster: pin `torch==2.6.0` (newer torch has no `torch.jit.script`), `mkdir -p data/missions` for a sparse checkout.
  - The repo is public: Actions minutes are free; CI ran on every integ-s66 push (the "minutes used up" note in s65 was wrong or stale).
  - The laptop bridge mounts folders as `Documents--RTS_2027` etc. once a second folder with the same name is connected.
  - Session clock: `date -u` on the laptop bridge, not the sum of sleeps (the lead's estimate was off by three hours mid-session).

- Session 65 lessons:
  - **Run missions with the real AI, not only the MissionBot:** the bot sweep (SeedSweep) has no AI driver, so the tutorial's tick-0 attack
    never showed. `Game.dll --mission-check <id> <ticks> [tier]` with an idle player across every mission (k3s-cluster `claude/rts/s65/mc65.sh`,
    amd64, ~20 s a piece) is the check; compare old and new builds line by line.
  - **A renamed title needs its glyphs:** the main menu's block letters (src/Game/Menu/TitleArt.cs) only hold the title's characters; a
    test now checks every character of LobbyMenuView.Title.
  - **Builds wait behind their own series on the x86 nodes:** with the UI pods (2 CPU each) plus a series on huntsman/prince, a 2-CPU build
    sat Pending; set the series' parallelism to 0 until the build starts (`kubectl patch job ... parallelism`).
  - **Actions logs:** the session proxy refuses /actions paths; check-runs give status only. Read a failing job's log in the built-in
    browser (signed in): the job page lists the [FAIL] test names.
  - **Cross-arch determinism as a release check:** run the same piece list as an arm64 job and an amd64 job and `cmp` the outputs (sk65).
  - The cloud box can install .NET 10 with dot.net's dotnet-install.sh (allowed host); Game.Tests then runs in ~1 min (28 LFS asset
    tests fail without LFS, as expected).

- Session 64 lessons:
  - **Prove a data move with identity, not a new table:** when a change only re-routes existing settings, run the new build against the old
    build with each old data set on one 8-seed chunk per row and compare every game line (`claude/rts/s64/p64.py`); 16 rows took ~20 min and
    made a 256-game re-measure unnecessary.
  - **Moving shipped data breaks tests that pin it:** three AI tests pinned the D-396 rows and the matchup-table count (Windows CI caught them);
    `grep -rn` the moved keys and table names in tests/ before pushing a data move.
  - Matchup tables only apply with a generator layout (AiDriver.MapLayout > 0): campaign missions and maps without generator data keep the
    faction tier rows.

- Session 63 lessons:
  - **The game client runs on the cluster in a virtual screen.** k3s-cluster `claude/rts/s63/ui/`: `gamebld63.sh` (Game + Tools for linux-x64,
    LFS data pulled for data/ only, ~2.5 min on huntsman), `ui63.py up huntsman,prince` (host-network pods with Xvfb, PulseAudio null sink,
    xdotool; PriorityClass `ui-test` preempts batch pods, which rerun), then `ui63.py sh <node> 'game'`, `k <keys>` (each key held 0.25 s;
    the software-rendered game polls once a frame), `c <x> <y>` (click), `ui63.py shot <node> file.jpg`, stage, look. One window: ~5 GB, 2-3
    cores. Keep each exec under ~90 s (the SSH channel dies, exit 143) and never `pkill -f` a pattern that appears in your own command line.
  - **Menus drift when keys are sent blind:** the main menu's first-run dialog and "Continue" change what Return does; click by coordinates
    from the last screenshot instead.
  - **Cut a running screen by editing its configmap** (new pods read it): a `[ $CH -lt 4 ] || exit 0` or biome filter line after the `read`;
    finished pieces stay. With ~34 slots a 640-piece row screen takes ~4-5 h; plan 32 seeds a row and two biomes first.
  - **Agent worktree isolation was refused**; `git worktree add -b wp/<id> <dir> integ-sNN` by hand and name the directory in the brief.
  - **A stronger tier needs its ladder rows next to it** (again): L1t1 lifted the tier-1 Left Behind and broke 2 v 1 (96.9 -> 52.3).
- Lessons of sessions 61-62: docs/archive/HANDOFF_LESSONS_s61-s62.md.
