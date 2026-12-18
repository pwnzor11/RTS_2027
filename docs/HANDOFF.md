# Handoff: Session 68 — owner review, then a release candidate
Last commit: `docs: Session 67 handoff` on integ-s67w3 (PR #157 to main; the merge commit lands it). Laptop folder: `git checkout main; git pull`.
Where things stand: the 2026-12-17 playtest report (161 items) is fixed in three PRs: #155 (wave 1), #156 (wave 2), #157 (wave 3 and these
docs). Decisions up to D-430. **No release tag exists yet for this code:** `v1.0.0-rc1` (aae8049, session 66) was never pushed and is now
stale; the owner tags a new candidate on the #157 merge commit (the session proxy refuses tag pushes).
OPEN_QUESTIONS Q-s67-1..4 are owner reviews; nothing in code waits on them.

## Start here (session 68; shown to the user as the plan; nothing starts until they say go)
**Ask first (one round):** Q-s67-1..4 (the two change lists, the two Authority option-B captions, the Part V DRAFT stamp, the new voices).
0. Owner: tag the release candidate on the #157 merge commit: `git tag -a v1.0.0-rc2 <sha> -m "1.0.0 release candidate 2"; git push origin
   v1.0.0-rc2` (release.yml builds the zip and installer as a pre-release); check the release run and its installer.
1. Owner checks that gate `v1.0.0` (D-405): M9-15 two-PC LAN with the Firewall prompt and Wi-Fi; M7-14 a human game as the Expedition; M10-27
   one mission with sound on the candidate; USER_CHECKS sessions 66 and 67.
2. Apply the owner's answers to Q-s67-1..4 (put back any line they reject; swap voices; remove the Part V stamp if approved, then rebuild the
   Field Manual: `python3 tools/booklet/full/book.py` after `git lfs pull --include "art/booklet/**"`).
3. Leftovers from the report, by choice: #69 AI.Wave zones per call (needs AiHookState + mission save format), lb_11b's freed walk home by
   themselves like lb_11 did (#32 pattern), #41 for exp_01 and exp_06 (idle never ends), #58 seed-8 game 2 (both sides mined out, a harvester
   left: still a draw), PT-101 long key descriptions, PT-102 validation header, PT-112 drill title twice and Settings font size.
4. Tag `v1.0.0` with the owner's go (annotated, notes from docs/RELEASE_NOTES_1.0.md).

## Half-finished work
- Nothing in code. Tier 4-5 walk rows that do not win are measured only (D-420); see the cluster table in the s67 job outputs.
- Cluster scripts for s67 are in k3s-cluster-code `claude/examples/rts27/s67/` (build, walks, voices; the full-suite job `tst67.sh` is in the
  laptop folder `claude/rts/s67/` only).

## Waiting on the user
- Q-s67-1..4; the release-candidate tag; the owner checks above.
- Delete merged branches on GitHub (the session proxy refuses deletes): integ-s67, integ-s67w2, integ-s67w3, and every `wp/s67-*` pushed.
- Cluster: huntsman and queen stay cordoned (Q-s66-7; queen for Tdarr). Check huntsman's power brick and fan before uncordoning.

## How to run this session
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

- Session 62 lessons:
  - **Trace one game before screening levers:** the building count (18 v 10) pointed at the build order in one run; four blind lever screens in s61 had not.
  - **Every strength change at one tier needs the ladder rows beside it** (n v n-1 and n+1 v n): a stronger tier 1 or 2 breaks the order quickly.
  - **Count list lines times chunks before submitting** (s62f was submitted with --n 208 of 256; s62g ran the rest with an index offset).
  - The Expedition's navy helps against the Directorate and costs against the Authority and the Left Behind: matchup-scoped build orders would
    need per-tier matchup keys (not built).

- Session 61 lessons:
  - **Check a ROADMAP item against git before planning it:** M15-11 had been done for 11 sessions (`git log --grep` on its BACKLOG id found it).
  - **Fresh-seed checks beat delta estimates:** s60's "~62-63" cells were 57-59 on 256 fresh games.
  - A per-faction tier key can look like the cause (cap 10 < wave 12) and still not be it: screen before concluding; watch the ladder row too.
  - Contact sheets from the shipped sheets: `scratch/s61/contact61.py` (reads the sprite manifests, recolours house paint, 8 facings + walk).

- Session 60 lessons:
  - **A headless two-process LAN test needs pods on the host network** (`hostNetwork: true`, `nodeName` per pod): then nodes are on the home subnet and
    discovery broadcast works. k3s-cluster `claude/rts/s60/lan60.py <name> <bin dir> <host node> <join nodes> "<host args>" "<join args>"`; one LAN pod per
    node (port clashes); request 150m CPU so a pod fits beside a full series (20 ticks a second needs little CPU).
  - **Force-deleting a pod can leave its process running** on the node (it held UDP 47270): check with `cl.py run <node> 'pgrep -af Tools.dll'`.
  - **Builds when every slot is full:** a Tools build can be done in the cloud (24 s) and shipped: commit it to the laptop in parts under ~19 MB
    (device_commit_files refuses larger staged files), `cat` them, `kjob.py put`, untar in the toolbox. Framework-dependent .NET output runs on both arches.
  - **Cut a running series by editing its configmap** (`kubectl patch configmap job-<name> --patch-file ...`): new pods read the new script, running pods
    keep the old one. Used to stop chunks 4-7 mid-run.
  - **Re-check every 64-game flag on a fresh seed block** before tuning: of eight flagged cells, six moved the other way on seeds 33-64.
  - **A rule change reshuffles which seeds a bot walk wins:** dir_11 stayed 9/12 in the sweep but the fixed-seed walk lost; garrison probes (6-9 marines:
    8, 7, 9, 5 of 12) showed no trend. Move the mission seed rather than the design strength when the sweep is unchanged.
  - Sim.Tests' `CombatFixture.Loaded` reads tests/Sim.Tests/Fixtures/rules, not data/rules: a test of shipped values uses `RulesLocator.FindRulesDir`.
  - The reseed fires on the first regrowth interval too (ticks 0-1 199), then every period.
  - `git worktree add` by hand works when the Agent tool's worktree isolation is refused; a Sonnet helper built M9-16 in ~11 minutes from a 60-line brief.

- Session 59 lessons:
  - **Probe win and loss, not just "it changed", before a screen.** The first late-tech rule changed a local game from a draw to a loss; the lead read
    "the key moves games" and screened it (0 of 115). Four local games per arm (2 minutes) compare the result, and they caught the narrowed rule's 4/4.
  - **Retreat floors cut differently per faction:** a floor on the Directorate weakens it; the Expedition has a built-in floor of 40, so a lower floor
    strengthens it and a higher one weakens it. Probe the direction with one CLI game per faction (s59 §4 table).
  - **Split slow games from stalemates with a 60 000-tick copy of the rows** (v59X.sh): paired with the 30 000-tick table it showed 15.8 % -> 5.9 % draws.
  - **New `Setup.Rules.` reads in src/Sim** need a line in tests/Sim.Tests/M4/RulesOfSweepGrepTests.cs (Windows CI caught a missing one).
  - **Builds when the x86 slots are full:** an `--arch amd64` build sat Pending 44 min; `--arch any --cpu 800m --mem 2Gi` started at once on a Pi (~2 min
    for Tools with -m:1 here). Delete and resubmit rather than waiting.
  - kjob job names must be lowercase (Kubernetes); `kjob.py put` takes single files (put a .tar and untar it in the toolbox).
  - **Laptop folder pull without git-lfs:** `git -c filter.lfs.process= -c filter.lfs.smudge=cat -c filter.lfs.clean=cat -c filter.lfs.required=false merge --ff-only origin/main`
    is safe only when no LFS file changed (`git diff --name-only HEAD origin/main | xargs git check-attr filter`). A failed pull leaves new files untracked:
    remove only those whose blob equals origin/main's before retrying.
  - Branch deletes on GitHub are refused by the session proxy (REST and git push --delete): list them for the owner.
  - A Haiku helper built the 4-item QoL wave in ~12 minutes with a 60-line brief (pattern files named, Alt chords listed); no fix round needed.

- Session 58 lessons:
  - **Check main before briefing.** The laptop folder lagged one session behind GitHub; the first briefing listed work already done. Attach the repo
    (or `git fetch`) and compare HANDOFF's `Last commit:` with origin/main, not only with the laptop's log.
  - **Copy the model's habits as seeded arms before changing obedience.** `--random-only none --habits <x>` isolates one habit; `--habit-permille
    sonnet` uses the model's own rates. The habit arm showed a 30-point loss that random-field ablation (s57) hid, because a random mix is
    rarely strong anti-infantry many minutes in a row.
  - **A fix that helps a control may not move the model.** The counter fix gave +11 on the habit arm and 0.0 on Sonnet's own games: always re-run the
    model arm before claiming the gain.
  - **Measure obedience variants as separate commits.** Branches s58-cv2..cv4 (measurement only) built in ~100 s each on huntsman with
    `--arch amd64`; four variants x three arms ran in ~40 min next to an opener screen.
  - **Never lower a running job's parallelism to make room:** Kubernetes deletes pods, their retries start while the old process may still hold the
    replay file on NFS ("being used by another process"), and the arm gets error lines. Submit builds before series, or let a series drain.
  - `--fast` can still land on a Pi when the x86 slots are full of series pods; `--arch amd64` waited correctly.
  - Game.Tests asset tests fail in a cloud clone without LFS (pointer stubs); expect ~28 such failures locally, CI has the files.
- Session 57 lessons:
  - **A bug can look like a balance problem.** Every Expedition opener lost; a copy of the faction's own default order lost 8/8 on the cloud box in
    80 s. That one probe turned a tuning round into a bug hunt (D-374). Run the "opener = default order" control before tuning a faction's openers.
  - **Re-screen everything after an AI fix.** The share-yield fix moved every plan game: turtle_economy 48 -> 80 %, dead openers 0-12 -> 55-65 %.
    The round running on the old build was stopped and rerun.
  - **Check loader ranges before a variant.** fast_permille is capped at 1000 (slow 500-3000): the slow-tempo variants never started and the old
    tally counted the errors as draws. tally57.py now reports E (no winner line).
  - **The random pick draws the tempo:** a fixed-tempo test sets both tempo values (fast: both 800); slow needs fast at 1000 and a split by the
    logged tempo (directives.log "random plan ... tempo=").
  - **32-game blocks of one opener swing up to 25 points** between seeds 1-16 and 17-32; ship only on 64-game pools (D-375).
  - `expansion_tick_permille` does nothing when the opener already lists two refineries (identical games).
  - Mechanism tests now load a fixed s56 Authority catalog (S56BuildPlanAiTests.S56AuthorityOpeners); only S56OpenerCatalogTests pins the shipped
    menu (ids per faction, parked count).
  - Cluster pattern for opener screens: k3s-cluster `claude/rts/s57/scr57d.sh` (list lines "<var> <faction> <seed offset>", "plain <faction> <offset>"),
    mkvar57*.py writes the variant files, tally57.py / s57pl.py (plain md files) / s57pair.py (API arms paired, tokens, picks).
  - Throughput on the s57 cluster (queen cordoned, par 32): 14-25 tier-5 games a minute; a 1 000-game round took 40-85 min. API arms: 32 Sonnet
    games at par 6 in ~30 min.
- Session 56 lessons:
  - **Computer use cannot drive the game.** Explorer grants are click-only (no starting programs, no dragging windows), and clicks and keys sent
    to the MonoGame window did not register. A UI check needs the owner at the keyboard; plan it as owner time.
  - **The cloud box cannot run two game windows:** one instance takes ~6 GB under the software renderer and the 7 GB box kills it. Headless
    multi-window tests need an x86 cluster node or the owner's PC.
  - **Screen openers before any model test.** The first A-09 build lost 32 of 32 with three openers because the opener cut the tier's later build
    steps; a 160-game screen on the cluster (~10 min) found it before the API runs. The pilot (one game per model) showed all three models picking
    the same opener and dying on the same tick, which pointed at the opener, not the models.
  - **Separate the plan from the directives:** the random-opener control also sends random directives; the no-plan arms (ctlnoplan, sonnetnoplan)
    were needed to see that the plan adds ~nothing. Always run the matching no-plan arm.
  - **Anthropic API on the cluster:** the key goes into a Kubernetes Secret piped over SSH stdin from secrets.env (never printed or written to a file),
    and `kjob.py --secret-env ANTHROPIC_API_KEY:anthropic-key:key` maps it into the pod. Reading secrets.env needs the owner's explicit OK in chat.
    `ai commander` now prints tokens in/out per game. A full tier-5 game averages about 50 000-57 000 input and 3 600-8 200 output tokens (Sonnet lowest output, Haiku highest); the short pilot games used about 23 000 in.
  - Re-pins after a new state part: goldens (RTS_UPDATE_GOLDEN=1), CombatTests final hash, WaveCommitTests, SkirmishDefaultHashTests, every
    `Equal(17, Replay...)` version pin (Sim and Scripting tests: grep `Equal(1[0-9], .*Version`), ReplayTests' "reads versions" text and its
    InlineData list, MissionHeaderTests' future version.
- Session 55 lessons:
  - **Prove every balance key per faction with one CLI game before a screen.** The first biome screen (13 variants, 104 pieces) was identical to
    the baseline because matchup keys never reached factions with their own tier tables (fixed, D-366). Pattern: copy data/, append one table,
    `dotnet Tools.dll ai match ... --seeds 1 --first 65 --ticks 20000 --ledger 1`, compare with the plain copy.
  - Retreat floors are the strongest per-cell lever for tier-3 Directorate / Authority / Left Behind (they never retreat by default): 15-40 %
    moved a cell 14-40 points. Build levers (adapt_*, army_before_tech) moved less and often the wrong way.
  - pair55.py (k3s-cluster claude/rts/s55/, and pair55b.py with OFF=0 for chunks 0-7) pairs a variant directory with the l2b55 baseline piece
    for piece; a C0 on a new build proves the pairing in one round.
  - Co-op packages split cleanly by file ownership: lobby (C-04-01) / session + setup codec (C-04-02) in parallel, then flow (C-04-03), then
    drops (C-04-04) / lobby choice view (C-04-05) in parallel. Byte-probe tests on lobby blobs break whenever a block is inserted: grep them.
  - The two-window test on one PC shares one settings folder: both windows write the same co-op file.
- Session 54 lessons:
  - **Merging PRs:** the session's safety check refused the lead's merge call until the owner asked for the merge in chat; ask in the briefing.
  - **Grep tests before changing a data field:** adding par_seconds broke four S53 tests that pinned 0 (`grep -rn ParSeconds tests`).
  - **Full campaign sweep is cheap:** 56 missions x 3 tiers x 12 seeds = 504 pieces in ~45 min (claude/rts/s54/sw54.sh, bld54.sh); compare each
    row with the earlier sweeps' lines on /work/out (sw47a/b, sw49, sw50, sw53, sw53b).
  - (Superseded in s55 by replay format 17, D-363: mission replays now carry tier, choices and start tech.) A value a mission reads at start
    (tier, choices) lives in the mission state.
  - Lua has no actor removal: make an actor conditional by spawning it in OnInit instead of mission.toml; walks/tests that count it need a
    2-tick wait.
- Session 53 lessons:
  - **Unlanded branches:** the laptop's HANDOFF was two sessions old; `git fetch` showed integ-s51/s52 waiting as PRs. Always fetch and compare
    `origin/integ-*` with main before briefing.
  - **Push access** came from the owner's "give yourself push access" in chat; ask for it in the briefing when the session will land work.
  - **Matchup tables make balance cells cheap:** a data-only patch on an existing build (64206eac) paired with an older table (l2f1, l2v) needs
    no new control; one C0 on the decide seeds proved the pairing game for game. Screen 6 variants x 32 pieces in ~75 min, decide 3 x 32 in ~60.
  - **Parallel mission helpers and CampaignWalks.cs:** make the class partial and pre-add each mission's switch case, TickLimit hook
    (`<Name>Limit` const) and a stub method in its own file before the wave; seven helpers then merged without a conflict.
  - **Run the S18 audits after merging missions:** ActorPlacementAudit failed only on Windows CI (a pre-placed unit on rock) because the
    helpers' scoped filters skipped it. Add `S18` to the lead's post-merge filter.
  - Alternatives must be known to tests that walk the campaign: CampaignOrder.SlotOf/RewardOf, MissionLinksTests (alternatives belong to
    their slot), S48UpgradeGate (an alternative is gated like its slot).
  - The Field Manual full build works in the cloud (Playwright, Graphviz, fonts present): run `tools/booklet/data/resolve_rules.py --strict`
    and `techtree.py` first; ~6 min for 148 pages.
  - Sweep a C-03 alternative at 12 seeds before trusting a helper's 1-2 seed probe: tier 5 came back 1/12 (dir_11b) and 12/12 with tier 5
    easier than tier 3 (exp_08b, dir_08b). Check every tier-5 Pick value is >= tier 3.
  - Seven Sonnet helpers on the 2-CPU box took 30-95 min each (dotnet lock); the server restarted once and helpers resumed from transcripts.
- Session 51 lessons:
  - **Push access:** add_repo with push is refused unless the owner asks for it in chat; ask at the start of a session that will push.
  - **Windows runner stalls:** test processes on windows-latest stall for 5-10 s while the Sim/AI suites run beside them. Any test with a wall-clock
    deadline or a short real timeout (UDP pumps, discovery windows, a 5 s LLM stub timeout) fails there. Use virtual clocks and iteration caps;
    prove on Windows CI (CI runs on `integ-*` pushes).
  - **Shipping a layout-2 table re-pins tests:** MapGenLayout2KeysTests now builds the v6 defaults from the shipped file minus its layout2 tables
    (BaseText); harvest-distance band and the Glass money pin follow F1. A layout check that every attempt fails makes generation run all 40
    attempts: check `map report` timing after a mapgen data change.
  - **Diagnosis tools that answered the Dir v Exp question fast:** `ai match --ledger 1 --income 1` (units made/lost, income at 3/5/10 min),
    `--trace 1500 --game G --econ 1` (per-side economy lines; `--game` 0/1 gave the same game here), `ai duels --units "a;b;c" --budget 4000` on the
    cloud box (seconds). The ledger prices the free Supply Tenders at 1500: subtract them before comparing spend.
  - F1 Expedition rows equal I1's, so l2v (I1, seeds 1-64) and l2f1 (F1, seeds 65-128) are paired controls for any Expedition variant on build 3b50e60e.
  - Runner/scripts: k3s-cluster `claude/rts/s51/` (v51.sh layout 2 chunks 8-15, v51L.sh layout 1 chunks 0-7, v51G.sh, diag51.sh, tally51.py; inputs
    in/, inL/, inG/ uploaded to /work/in/s51d, s51L, s51G).
  - Do not run long local test filters (the sweep tests take ~12 min per biome set) while helpers wait on the dotnet lock.
  - **An AI created before the driver starts keeps its construction profile:** anything the driver changes in the profile at Start must also
    be taken by the AI in its own Start (RecruitAi.Start takes the matchup faction keys). Prove a new AI lever moves something with one local
    `ai match --ledger 1` game before a cluster screen (build 6802a8ec's screen was a no-op).
  - Paired controls on a new build: `pair52.py <var dir> <l2f1 dir> <tag> [row filter]` compares result rows piece for piece (C0 64/64, MN
    Auth v Exp 32/32 identical = the default and untouched rows are byte-identical in play).
- Session 50 lessons:
  - **Read HANDOFF from origin/main**, not the laptop folder: it was 48 commits behind (sessions 48-49). `git fetch` in the laptop folder leaves
    tmp_pack/tmp_idx files under .git/objects/pack (no delete permission in the bridge): harmless, but ask for delete permission if git complains.
  - **Bot-deterministic missions:** many story missions give the same bot result on every seed with a one-unit cliff between 12/12 and 0/12; the
    D-234 band cannot be hit there (D-349). Probe 1-2 seeds, find the cliff, step back one unit. Missions whose bot walk never meets the tier-5
    force (exp_07/09/12) cannot be tuned by the bot at all: do not accept large unmeasured increases from helpers.
  - Four helpers editing MissionParTests.cs (timer list, withPar count) conflict at merge: the timer-mission count is computed now (`timers`).
  - A control on a new build (C1) reproduced l2v I1 game for game: a map-generator build that leaves defaults byte-identical needs no new control.
  - Layout-2 runner variants: v50.sh (build d16844), v50b.sh (waits for .built), v50e.sh (fresh chunks 8-15 via FIRST=1+(CH+8)*8).
    Pairing scripts: k3s-cluster laptop /tmp/p50.py, p51.py, p52.py (lost on a laptop reboot; the pattern is in docs/balance/s50_layout2.md).
  - A `--fast` build stayed Pending while series pods filled huntsman/prince and series pods waited for it: delete it and submit
    `--arch any --cpu 800m --mem 2Gi` (sneezy built Tools + Scripting.Tests in ~4 min).
  - Windows CI Net.Tests UDP fails 5-7 tests per run now on every branch, main included (T-12); Linux runs pass 196/196.
- Session 49 lessons:
  - **Account usage limit:** 16-20 Sonnet helpers at once hit the account's 5-hour limit twice. Run at most ~8 helpers at a time on long
    packages; stopped helpers resume from their worktrees with SendMessage after the reset.
  - **The 2-CPU box is the bottleneck:** with more than ~8 helpers the dotnet lock queued 12-19 deep (20-30 min per test run). Tell helpers to
    keep builds few and filters narrow; run 12-seed sweeps on the cluster.
  - **Lead merge tooling** (kept in the session only; rebuild from this note): resolve conflicted mission-id lists as an ordered union in play
    order, treating a run of ids as one token (`"a", "b"` vs `"a", "b", "c"` are the same line); never concatenate both sides of a list hunk
    (that produced 7 stacked `$missions =` lines and broken `AllMissions`). For CampaignWalks.cs take ours and inject the branch's rows and
    any methods missing by name (check name, not signature: a duplicate NearestFoe broke the build). Regenerate the campaign files, the sweep
    list and `next` links from the folders in play order instead of merging them.
  - Tests that pin campaign order, previous/next missions or upgrade sets should compute them from data (tests/Scripting.Tests/CampaignOrder.cs).
  - Check an owner answer against the code before building on it: Q-100 (b) assumed a harvester search radius that does not exist.
- Session 48 lessons:
  - **Parallel mission packages and shared test files:** a generic "keep both sides" conflict merge interleaves C# methods (CampaignWalks.cs
    bot walks) and duplicates dictionary rows. Merge the list files with an ordered-union script, but for CampaignWalks.cs take the
    integration branch's file and inject each new mission's pieces (Campaigns row, TickLimit row, switch case, walk method extracted from its
    own branch by brace matching). Check each walk method is byte-identical to its branch before building.
  - Pinned counts that every package bumps (MissionParTests withPar) are better as computed counts (S48: 13 + existing wave-1 folders).
  - Packages that change shared data (the gate helper added upgrade ids to every mission) must run Game.Tests too: three Game tests and every new
    mission's allow-list test pinned the old lists.
  - A helper wiring mission N+1 before mission N exists cannot use `requires = ["N"]` (the campaign loader rejects unknown ids): tell it to require
    the built predecessor and fix the chain at merge.
  - **Correction to a session-47 lesson:** the layout-1 ocean edge is drawn whenever `ocean_width` > 0, in every game (ProceduralBuilder.Build);
    the Expedition only adds the extra sea skin behind the starts. Rust Belt now has a sea ring in all games (f1).
  - Authority ash resist moves Authority v Directorate on every map with a cliff between 750 and 900; Directorate anti-ship damage does not move
    Glass Coast Directorate v Expedition (s47 and s48).
  - Story missions are mostly seed-independent for the bot (identical win ticks over 12 seeds): a 12-seed sweep is 12 copies; a single seed run
    on the cloud box answers a tier question in seconds (an inline probe test that prints Won/Tick/Outcome per tier found dir_05's tier-4 cliff).
  - Build pods still deadlock behind sweep pods waiting for them: submit the build with `--arch any --cpu 800m`, and if it stays Pending set the
    sweep's parallelism to 0 until the build runs (a lowered parallelism kills running pods; they rerun).
  - Windows CI: a virtual-clock rewrite of the UDP tests (T-12) passed 20x on Linux but failed on Windows, including an untouched handshake test;
    reverted. Prove Net test changes on Windows CI before merging them.
- Session 47 lessons:
  - **biomes.toml is read beside the binaries** (BiomeCatalog walks up from AppContext.BaseDirectory). A map variant must get its own bin folder
    with its own `data/mapgen` (s47 runner `s1b.sh` pattern: copy the bin's files, symlink every data folder except mapgen); rules data still comes
    from the working directory. Check a new kind of variant moves something before a long screen.
  - `ocean_width` 1, 2 and 3 are the same map at size 96. (Corrected in s48: the ocean edge exists in every game when ocean_width > 0.)
  - The cloud box plays ~9 Pi slots' worth (2 cores, ~140 s per 8-seed piece): build the same commit there (`dotnet build src/Tools -c Release`,
    24 s) and run a share of a screen with the same patch (`/home/claude/loc/mk.py`, `run1.sh`); upload md files through the laptop
    (device_commit_files into k3s-cluster, then `kjob.py put`) and pair on the toolbox.
  - A running variant job can be shortened by truncating its `/work/in/s47/<set>/list.txt` (indices past the end exit at once).
  - Builds: with the Pis full of series pods a `--cpu 2` build never schedules; submit builds with `--cpu 800m --mem 2Gi` (dopey took it) or
    set the series parallelism to 0 until the build starts. Lowering parallelism kills running pods (they rerun).
  - Key defaults: nearly every plain key is taken (QoL helper's audit); `/` was the last free one. A test (S47TechTree) checks for clashes.
  - Windows CI Net.Tests UDP/discovery tests can fail on a docs-only push and pass on rerun (`gh run rerun <id> --failed`).
- Session 46 lessons:
  - **r45 is a ready-made paired control:** a data variant on build 8d4b009 run on any chunk 0-31 pairs with r45's file for that row and chunk
    (pair46.py), so no separate control runs are needed. After a new main build, run one 512-game main table first and use it the same way.
  - Screen one key per variant on the rows it can touch, then combine; decide on all 32 chunks. Screen winners do shrink on fresh seed blocks
    (Authority v Directorate: Rifle 9 alone +3.2 on seeds 1-64; Marine 130 + Rifle 9 +2.4 on seeds 65-128), and effects add up only roughly (c4 differed from the sum of its parts by several points).
  - Cheap levers that help one faction everywhere drag a third pairing (Glide 900 pulled Directorate v Expedition down 4-9); fix it with a lever on
    the other side aimed at the armour class the third pairing fields (Directorate rockets v Light), not by shrinking the first lever.
  - Cliffs: Directorate rockets v Light 75 -> 85 moved two pairings by ~20 points; 78 was right. Delver cost 800 -> 880 made the Directorate much
    stronger (the AI buys other units): a cost rise is not always a nerf.
  - Tier-5 campaign cases whose enemy is the buffed unit fall first (dir_02's reserves are all Riflemen): sweep, then retune that mission's tier-5 sizes.
  - Data that ships with tests: a unit used as a test's "unprotected" fixture (the Rifleman in the ashfall tests) breaks when its stats change;
    run the whole suite on the candidate before the decide finishes.
  - Builds stay Pending behind series pods: lower the series' parallelism (kp.py pattern in the laptop's $HOME), or submit with `--arch any --cpu 1`.
    A NotReady node leaves pods Terminating forever: force-delete them (`kubectl delete pod --force --grace-period=0`) so their indexes rerun.
  - The auto-mode check refuses `kjob.py prune`; `kjob.py delete <job>` for this session's own jobs is fine.
  - Kokoro voice lines in the cloud: Python 3.13 cannot build spaCy; `uv venv -p 3.12` + `uv pip install kokoro soundfile imageio-ffmpeg`, run
    kokoro_batch.py with VIRTUAL_ENV set (it downloads en_core_web_sm through uv). Move the old .ogg aside to make only that line.
- Session 45 lessons:
  - **Pair every variant with main on the same seed chunks.** Unpaired fresh-seed screens misled this session (Scrap Plate looked neutral, M-22
    looked neutral): give each variant block its own OFF and run a `main` control on the same OFF (c45 pattern), then `pair45.py`.
  - Bisect inside a merge by building its member commits (two extra builds settled the Diver v Left Behind upgrades question in ~40 min).
  - Per-faction tier tables cannot set `focus_fire` (loader refuses it); use the global tier table.
  - Windows CI runs on `integ-*` pushes now (T-03): use it instead of a cluster full-suite pod when x86 slots are full of renders.
  - x86-only art jobs (bpy) and builds compete for huntsman/prince (queen is cordoned): pause waiting series (parallelism 0) until builds start;
    series scripts can wait longer for a binary (`seq 360`).
  - Fetch cluster outputs: `kubectl cp <toolbox pod>:/work/... /tmp/x` on snowwhite, then `rts/s43/rget.py /tmp/x <local>` (touch the local file
    first), then device_stage_files. /work is not mounted on snowwhite.
  - The cloud box can install dotnet 10 (dot.net install script into ~/.dotnet) and `pip install bpy` for previews.
- Session 44 lessons:
  - Orphan `VBCSCompiler` servers inherit a `flock` file descriptor and hold the lock forever: use `flock -o <lock>` plus
    `--disable-build-servers`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`, `UseSharedCompilation=false` (docs/process/s44_wave_rules.md). With that, 12
    helpers built and tested one at a time on the 2-CPU box without starving.
  - Pre-add step hooks and stub partial files for every new sim system before the wave; helpers then only touch their own files. Expect
    conflicts in RulesHash.cs, UnitRulesLoader key lists and UpgradeType: keep both sides.
  - Every new state part shifts tail-indexed part-order pins (M3/M4 contract tests use `^n`), the save and replay versions, and the golden/
    ScriptedBattle/SkirmishDefaultHash/WaveCommit pins: re-pin once after the last merge (RTS_UPDATE_GOLDEN=1 for goldens).
  - A blanket .gitattributes LFS pattern re-flags every tracked non-LFS file of that type (D-321).
  - Series pods waiting for a binary hold the x86 slots their own build needs (and a piece that waits 30 min "completes" with no result): submit
    builds first, wait for them, then the series; if stuck, set the series parallelism to 0 until the build is done and re-run the job clean.
  - Bisect a balance regression over the merge commits (first-parent), 2 rows x 128 games per commit, 8 commits in one round (~45 min).
  - A mechanic that looks neutral can move balance a lot through the AI: measure AI-use changes separately from the rule itself.
- Session 43 lessons:
  - The cloud box has 2 CPUs / 7 GB. Never let helpers run dotnet test in parallel: they starve on one lock and their runs are killed at 30 min.
    Helpers compile once at most; the lead runs full suites on the cluster (`claude/rts/s43/test43.sh`, `--arch any --cpu 3 --mem 6Gi`, or
    `--cpu 2 --mem 4Gi` when series pods fill the nodes; failure messages from `$OUT/trx/*.trx`).
  - The laptop bridge drops large SSH/SFTP packets: kjob.py `cl_put` falls back to chunked base64; download big files with
    `PYTHONPATH=. python3 rts/s43/rget.py <remote> <local>` (resumable, 256 KB pieces, ~95 s per call). Copy both into k3s-cluster-code.
  - bpy runs on the x86 nodes only (huntsman, prince; queen cordoned): ~4 min per building, 8-35 min per vehicle with a move state, ~5 min
    per infantry at 1 CPU. The bpy venv needed scipy (art43.sh installs it).
  - A per-mechanic or per-asset helper must not delete module constants: dir_rad_mortar lost `ID` in the fan-out and failed on the cluster.
  - Audit accounting must only count `A43-`-tagged commits on the target branch; S18 ids collide with S43 ids.
  - `git stash` is shared across worktrees: tell helpers never to stash.
- Session 42 lessons:
  - `start_row_shift` accepts 0..24 only; check a key's range in BiomeCatalog.cs before screening (a variant fails at once, not silently).
  - Lowering a running job's parallelism kills running pods (their pieces rerun); prefer submitting new jobs with a small --par and raising them.
  - The 3-CPU full-suite pod cannot land while series pods and the `whisper` app fill huntsman/prince: the cloud box ran the full suite per project in
    ~75 min (`/tmp/suite.sh` pattern: build once, `dotnet test tests/<P>.Tests --no-build` per project, sums in one file) — keep the turn alive with sleeps.
  - Reuse earlier tables: s41's ref41 + f41 (main, seeds 1-128) plus new chunks made the 512-game table; tab42.sh merges by chunk range and tag.
  - 64-game map screens swing up to ~24 points on the same build between seed sets; take screen winners only as candidates and decide on 256-512 games.
  - Map-hash pins are hex in MapGenOceanTests/OtherBiomePinTests/Layout2Tests: convert the decimal Actual from the test log before replacing.
- Session 41 lessons:
  - **One seed set is one set of maps.** Rows differ by ~13 points between seeds 1-8 and the 128-game table, and by 7.6 between seeds 1-64 and 65-128.
    Never run a sweep's variants all on the same seeds; spread variants over different seed chunks (or anchor at a many-seed reference) and decide
    on >= 256 games. Unit levers of 4-8 % move a row only 1.5-4 points.
  - `Tools ai duels` answers "is this unit worth its money" in ~0.2 s per fight in the cloud; use it before any game screen of unit numbers.
  - mkvar.py (s41 copy at /work/in/s41/mkvar.py) has op `~` for raw TOML values (arrays): `ai difficulty.toml [faction.authority] vehicle_tier2 ~["a","b"]`.
  - v41.sh takes OFF= (chunk offset) so fresh seeds are one variable away; tally41.py dumps tag,row,w,l,d for scripts.
  - Background runs in the cloud container stop when a reply ends: use send_later check-ins for long cluster jobs and keep cloud work inside a turn.
  - Git LFS: the cloud clone skips smudge; `git lfs pull` (~1 min) before Game.Tests or 28 art/audio tests fail on pointer files.
- s40: biome keys only change their own biome: screen biomes separately and compose (no combined screen needed). Screen winners regress on fresh
  seeds; decide on chunks 4-7. Use `/work/in/s40/tab40.py <dir> <tag> [chmin chmax]` and `cmp39.py var ref` (ref dir with main__ names, e.g. ref41).
- s40: the laptop can drop off the bridge for hours; cluster jobs carry on. Keep cloud work (tests, ladder runs) going meanwhile; checkpoint early.
- Session 39 lessons:
  - Keep the sum of all running jobs' parallelism at or below the free slots (~36 with queen cordoned): over-committed jobs left new jobs' pods
    Pending for 30+ min (scheduler backoff); a --fast build landed on a Pi once slots were freed. Lower parallelism, then restore.
  - Per-faction AI constants as data keys (FactionTuning init properties, defaults = the constants) make every variant data-only: one build per round.
    `/work/in/s39/mkvar.py` appends a missing `[section]` (e.g. `[faction.expedition.tier4]`).
  - Screen 64, decide 128 by running chunks 4-7 of the same seeds in a second job (`CH=$((CH + 4))` after the `read` line, see v39f.sh); cmp39.py merges dirs.
  - A per-tier ladder change touches no tier-3 table row and a handicap-gated change touches no handicap-100 game: prove it with two rows game for game.
  - Never write a file from a Python expression that can be None (`open(p,'w')` truncates first); a weapons.toml edit emptied the file once.
- Session 38 lessons:
  - Check for an unlanded earlier session before planning: session 37 ran overnight on integ-s37 and sat as a draft PR (`git ls-remote origin '*s37*'`,
    open PRs). Read its HANDOFF from that branch. Undraft with `gh api -X POST repos/pwnzor11/RTS_2027/pulls/<n>/ccr/ready_for_review` (GraphQL is blocked).
  - GitHub shows no Windows CI runs since Nov 12 (check-runs empty for every recent commit): verify with a cluster full suite (`claude/rts/s38/test_*.sh`,
    `--fast --cpu 3 --mem 6Gi`, ~18 min) before merging.
  - Map-generator data (`data/mapgen/biomes.toml`) is read next to Tools.dll, not from the working tree: a variant needs its own copy of the binary folder
    (`claude/rts/s38/var2.sh` does it). Rules and AI data come from the working tree. Check a variant moves at least one row before trusting "no effect".
  - `claude/rts/s38/var2.sh` takes per-line tiers ("tag biome FA TA FB TB"); `/work/in/s37/mkvar.py` now edits `mapgen` and string values
    (`symmetry_2p =rot2`). Helpers on the toolbox pod: tally.py, cmp.py (v the s37 table), cmp2.py (v any reference dir), inc.py (income), led.py (ledgers), sw.py (sweep).
  - Per-faction tier tables MERGE with the shared tier (keys not set keep the shared value); `respond_to_attacks` is now an allowed key.
  - `attack_ratio_pct` is inert for the Authority (as for the Expedition, s28). The Rocket Truck cost is a cliff.
  - A build pod waits behind series pods that wait for it: set the waiting job's parallelism to 0 until the build finishes.
  - Throughput: ~5 pieces (16 games) a minute on the whole cluster; plan ~25 000 games for a full day.
- Session 37 lessons:
  - The laptop folder mounts are named by path now (`$HOME/mnt/Documents--RTS_2027`, `$HOME/mnt/Roaming--RTS_2027`, `$HOME/mnt/k3s-cluster`).
  - Data-only variants need no build: `claude/rts/s37/mkvar.py` copies data/ from a built tree and edits keys; `var.sh` runs `ai match` from that
    tree with the same Tools.dll (rules are found by walking up from the working directory). One job per variant set (`SET=`), CHUNKS 4 screen /
    8 decide. `sum.py`, `pivot.py`, `ana.py` (variant v baseline per row), `/tmp/mad.py`-style table metrics.
  - Patch a running job's script by patching its configmap (`job-<name>`, key run.sh) with kubectl `--patch-file`; new pods read it.
  - A build pod (2 CPU) stays Pending behind a series on x86: lower the series' parallelism first (`kubectl patch job ... parallelism`).
  - gpt-oss:120b runs on the NAS's Ollama (80 GB limit): unload qwen3:30b first (`/api/generate` keep_alive 0); first load ~7 min; ~74 s per
    commander call; one 16-game set ~4 h. The proxy sends `"think": "low"`.
  - The Rocket Truck cost is a cliff lever; screen cost steps of 2-4 %, not 15 %.
  - Mirror-x maps with mid-row starts exposed an AI bug the diagonal maps hid: test new layouts with incomes per faction (`--income 1`), not only
    win rates.
- Session 36 lessons:
  - `Tools ai mirror` now follows the map's symmetry; a first divergence on an early building placement points at a map/exit asymmetry.
  - Every building exits and docks south: any top/bottom start layout leans to the top base. Check a new map layout with the mirror probe
    and a 4-faction mirror screen (128 games per faction) before shipping it.
  - Map changes move balance rows that play on that map: re-run those rows before landing (Glass Coast mirror_x looked fair in mirrors but
    broke Expedition v Authority).
  - `ai commander --random-only <fields>` gives paired ablations (same random stream): 128 games per row resolve a 10-point effect; compare
    each row game for game with the "none" row. Many small cluster jobs (16 games per index) on all nodes finish 2 000 games in ~40 min.
  - A full-suite test pod (3 CPU x86) stays Pending while a series fills the x86 slots: submit it before the series or lower the series'
    parallelism. `kjob.py fetch` into an existing folder fails on overwrite (no delete permission in the bridge): fetch into a new folder.
  - The NAS's Ollama runs one commander game set in ~4 h: start the model run early in a session.
- Session 35 lessons:
  - The cluster now includes queen (8-vCPU VM on the TrueNAS box) and /work lives on the NAS (file locks work there). The NAS's Ollama
    (port 30068) runs local models: the commander needs a localhost proxy (KeyPolicy only sends a key over http to loopback) that maps the
    OpenAI chat call to `/api/chat` with `think: false` and `format: "json"`, plus `timeout_seconds = 180` in providers.toml
    (`claude/rts/s35b/cmd_model.sh`). Without JSON mode qwen3 writes until the token cap.
  - Debian Blender (Pis) in the `python:3.13-slim` image could not import numpy (it took /usr/local's Python); setup-tools.sh now installs
    a wrapper, and Pi sheets match x86 ones. setup-tools.sh runs under `set -e`: a failing pipe in the job script ends the job.
  - Unit sheet re-render: one shared claim list for x86 and Pi jobs (`claude/rts/s35b/u32/units32.sh`); 77 items took ~2 h on the x86
    nodes alone. Verify against the previous sheets by script (states, origin, px_per_cell, shared facings' alpha).
  - Files committed to the laptop folder through device_commit_files can be read one version late by the next device_bash call (twice
    this session): edit job scripts in place on the device with sed/python, or check the content before submitting.
  - kjob gives each job its own `$OUT`: jobs sharing a claim list set `OUT` themselves; setup-tools sets `ARCH`, so use `MYARCH`.
- Session 34 lessons:
  - `build_vehicle.py <id> --facings ...` writes straight into data/sprites/vehicles, even for an existing id and a facing subset: it
    overwrote the live auth_bulwark sheets. Copy the outputs to scratch, then `git checkout -- data/sprites/...` and remove candidate sheets.
  - The anonymous git lane cannot see PRs or CI (api.github.com refuses unattached repos): attach push access (owner asked in chat) to read
    PR state and merge.
  - Warzone weapon .pie models are very low-poly (gnhcan 8 points, gnhvcan 14) and carry their detail in the CC BY-SA weapon page: not worth
    another kitbash attempt (D-274). Cloud Blender (pip bpy 5.3) renders a 4-facing two-layer vehicle preview in ~20 s.
  - A docs-only PR's Windows CI takes 10-15 min: poll check-runs in one foreground loop under 600 s, then poll again; do not end the turn on it.
  - The owner's folder had ~170 untracked run/transfer leftovers at the root: future laptop scripts should write into scratch/ (git-ignored).
- Session 33 lessons:
  - Read the roadmap critically: four "open" M10 items were already done in earlier sessions (session logs and decisions said so). Grep
    SESSION_LOG/DECISIONS for an item before planning work on it.
  - With push access attached, LFS uploads from the cloud worked again (151 hero PNGs; checked with an LFS batch "download" request).
  - Cluster Blender: `bpy-python` needs `pip install pillow numpy` for our tools; a 5-CPU pod cannot schedule beside another 5-CPU pod on one
    x86 node (allocatable 6 / 4): use 2-3 CPU pods or the second node; prince has 4 cores. Directorate still scripts write to scratch/stills.
  - kjob.py has no --env: prepend `export VAR=...` to a copy of the script. A fixed ids[IDX::N] split under-uses mixed-speed nodes.
  - Fetching large outputs through the device bridge is slow (~150 KB/s): split on snowwhite into 1 MB parts and pull with several sftp
    threads in <170 s calls (resume by .ok markers), then stage one .tar into the cloud.
  - Booklet: `.unit .art img` was `image-rendering: pixelated`, which made the hero renders look blocky when zoomed; fixed. The PDF is plain
    git (38.6 MB): keep embedded pictures at 900/560 px.
  - The owner reviews art by before/after sheets and answers quickly; "full send" = finish without another review gate.
- Session 32 lessons:
  - The owner gave Claude rights to delete cluster jobs ("give yourself access"); `kjob.py prune` at session start, jobs self-delete after 2 days.
  - Cluster: Pis fit 4 x 800m pods (Longhorn takes 444m); submit a build and let it start BEFORE series or traces that wait on it (trace pods on
    huntsman starved their own build); `--cpu 100m` for single-thread side jobs on a full cluster. A 135-index campaign sweep takes ~14 min.
  - device_commit_files called in parallel with the Bash edit that writes the file can upload the old version: commit in a later call.
  - A variant that changes one faction's key leaves rows without that faction game-for-game identical: run only the rows it can touch, and a
    code variant with the rule switched off (e0) is a free control (it matched main game for game).
  - 64-game screens can mislead by ~7 points (shepherd s1: -7 on 64, -1.4 on 128): decide on 128.
  - Built-in Agent worktree isolation is refused: create worktrees under /home/claude/wt yourself and give each helper its path.
  - Merging a PR needs the owner's OK in chat ("merge N" / "land it").
- Session 31 lessons:
  - Cluster changed at the end of s31 (pi-cluster skill updated): x86 node **huntsman** (6 fast cores, 15 GB) joined; `kjob.py submit` now runs
    on every node by default (`--arch any`; `--arch arm64|amd64`, `--fast` to prefer huntsman for builds, `--scratch` for its 234 GB NVMe at
    `$SCRATCH`, deleted after 7 idle days). Series scripts work unchanged (portable Tools.dll); give the Tools/Scripting build `--fast`.
  - The laptop folder lagged main by two sessions; always read HANDOFF from origin/main (clone first) before briefing.
  - Destructible props change generated skirmish maps (props are on them): any sim change that touches props or land voids the balance baseline.
    Re-measure main with the change before judging variants (s31base pattern, 72 indices x 8 seeds).
  - A per-faction tier table ([faction.<id>.tier<N>]) replaces the whole tier for that faction: tests that edit a profile with `with { }` must
    apply the edit to `ForFaction` too (TierCapabilityTests.WaveProfile).
  - Build pods: request 1 CPU (not 3) while a series fills the cluster, or they stay Pending; a 1-CPU Tools build takes ~15 min.
  - Campaign sweep on the cluster: 135 indices in ~70 min at 8-22 parallel; sweeps on the 2-CPU box time out (helpers: walks + 6-seed scouting only).
  - Three server restarts this session: helpers resumed by themselves; nothing committed was lost. Check worktrees with git log/status after each.
- Session 30 lessons:
  - Screen a new key's smallest setting first: the "one Sparker allowed" mode behaved like the full key, so a cap (dial) was the useful form.
  - A rule-change screen of 9 variants x 4-6 rows (200 indices) takes ~2 h on 22 cluster cores; drop the series' parallelism to 16 before submitting
    builds (3-CPU build pods then schedule at once), and restore it after.
  - Merge helpers that add per-faction keys one at a time: FactionAiKeys/DifficultyLoader conflict every time (new ctor params at the end).
  - The sum28.py baseline is the 64-game main table (seeds 1-32); it is enough to reject variants on the screen.
- Session 29 lessons:
  - With push access attached (owner asked in chat), LFS uploads from the cloud worked: a branch with 4 new atlas PNGs pushed, and the LFS batch
    API listed all objects. Check with a "download" batch request before assuming the bundle route is needed.
  - Variant scripts: insert keys after the exact header line, never after a text match (the comment block names `[faction.expedition]`); check one
    variant's file before building nine.
  - Cluster: build pods (3 CPU) stay Pending behind a series of 1-CPU pods; drop the series' parallelism (kubectl patch job, via `cl.py run
    snowwhite`) before submitting builds, and set a waiting series to parallelism 0 until its build finishes (pods give up after 30 min).
  - 64-game screens of 16 variants took ~4 h of cluster time in three batches; screen only rows the change can touch.
  - Land finished non-balance work in its own PR while the balance series runs (PR #95 merged mid-session).
  - Sonnet helpers on the 2-CPU box with traces took 100-150 min each; ask for the default-identical proof and one trace per lever, then measure
    on the cluster yourself instead of waiting for the helper's variant step.
- Session 28 lessons:
  - A 64-game `ai match` row moved up to 7 points between seed sets on rows a variant could not touch: screen on 64, decide on 128 games (seeds 1-64,
    `CHUNKS=8`) against a 128-game main table. Rows untouched by a variant reproduce main game for game, a free consistency check.
  - The cloud box plays a 16-game row in ~2.5 min per core (one game ~10 s), about 5x a Pi core; use it for traces and quick checks.
  - Per-faction tier keys: `attack_ratio_pct` is inert for the Expedition (identical games); `attack_threshold`, `harvester_target`,
    `expansion_tick` work. Check a knob changes games before measuring it on every row.
  - Cluster: build first, then submit the series (pods wait 30 min for Tools.dll, then fail). Never run a script that `rm -rf`s
    /work/src/rts/<sha> while a series uses that tree; build Scripting.Tests in place (`tools/measure/cluster/README.md`).
  - The owner's laptop pushes LFS: for new sounds hand him one script that pulls main, picks on a branch and pushes (scratch\s28_sfx.ps1 pattern),
    then open the PR from the cloud.
- Session 27 lessons:
  - Cluster (D-253): the k3s-cluster-code repo has `claude/examples/rts27/` (build-any.sh, var27.sh + mkvar.py for rows x seed chunks,
    sweep27.sh, skins27.sh, summarize.py, varsum.py-style tallies). A 17-row x 64-game series takes ~65 min on 24-28 cores, the 45 x 12 campaign
    sweep ~25 min, a 9-row variant ~35-50 min when two variants share the cluster. Results are seed-for-seed identical to x64.
  - Run `Tools.dll` from the source tree (`cd /work/src/rts/<sha>`): it looks for data/rules above the working directory.
  - The Pi Blender (Debian 4.3) renders our bpy scripts through a runpy wrapper and matched Blender 5.3 to <1/255; a 128-sample skin took ~32 min
    on a shared Pi. Skin PNGs are not LFS, so they push from the cloud.
  - `harass_min_army` does nothing at tier 3 (the veteran table has no `harass` flag): check the tier's flags before tuning a per-faction knob.
  - A per-faction tier-3 army cap moves the target row a lot and the neighbours too; always measure all nine cross rows.
  - Windows CI: `UdpTransportTests.ByeEndsTheConnectionAndSilenceTimesOut` failed once on timing; a job rerun
    (`gh api -X POST repos/pwnzor11/RTS_2027/actions/jobs/<id>/rerun`) passed.
  - Merging PRs: the owner approves in chat ("send it" / picking "Land VE"), then `gh api -X PUT .../pulls/<n>/merge` after CI is green.
- Session 26 lessons:
  - Compute: CPU batch work (ai match series, campaign sweeps, test shards) can run on the owner's Pi cluster (7 Pi 4 nodes, 24
    worker cores, arm64, no GPU); use the `pi-cluster` skill. GPU work uses Anthropic-side resources or the laptop. Blender bpy
    has no Linux-arm64 wheel, so art renders stay on the laptop.
  - The owner's folder can lag main by a whole session (it was on art/s25 with the session 24 HANDOFF): read the handoff from
    origin/main, and check the laptop branch before giving him commands.
  - A laptop render that stops silently (sleep) shows as no new file in scratch for more than 35 min: check the output folder's
    newest file time, and give `powercfg /change standby-timeout-ac 0` with overnight runs.
- Session 25 lessons:
  - A balance claim from 16 seeds can flip when the AI seeds change: the Left Behind cap 4500 gave 47 % LB on the old seeds and 33 % on new ones.
    Use 32 seeds (64 games) for any row you keep a change on, and let the laptop series confirm.
  - Data files are copied into src/Tools/bin at build time: rebuild Tools after every data edit or the run measures the old data.
  - The building depth pass takes 10-35 min per building on the laptop (~20 h for 69), not minutes: plan it as an overnight run.
  - SoundBankTests caps one-shots at 270 000 bytes (about 6 s at 22 kHz mono); make_sfx.py --pick now trims, but check new long sounds.
  - Git in the device bridge is slow on this repo (git diff over the mount timed out at 120 s): use `git diff --cached --name-only` with a timeout.
  - The owner's laptop can push LFS; the cloud cannot. If the owner's commit fails, read `git diff --cached --name-only` and hand him the two lines.
- Session 24 lessons:
  - Laptop art renders read the scripts from the working tree for 20-60 min: tell the owner not to switch branches until a render finishes (a
    `git checkout main` mid-run swapped build_structure.py and the run failed halfway).
  - Placeholder art committed by an art helper into data/ goes live as soon as the loader code lands (flat-colour skin): keep placeholders in
    scratch or tests until the owner approves the real render.
  - A new state part changes every pinned hash even when empty (its name is hashed): plan the re-pin into the package.
  - The device bridge has numpy and Pillow (Python 3.10): audio/image screens can run there on the owner's files without staging 100+ files.
  - Cloud measurements of AI tweaks on 8 seeds are noisy; keep a change only if it is not worse, and let the laptop series confirm.
- Session 23 lessons:
  - add_repo can fail for a while ("service temporarily unavailable"); retry later in the session rather than switching to bundles at once.
    Without it, gh, LFS and pushes are all refused (the anonymous clone still works).
  - Files copied to the owner's PC with device_commit_files can be re-encoded by type (PNG LFS objects arrived with other hashes): ship LFS
    objects inside a .zip and check SHA-256 against the oid in push_art.ps1.
  - A server restart stops helpers mid-run and leaves their test processes orphaned and still holding the dotnet lock: kill them by pid
    (never pkill -f), then SendMessage each helper to resume. Two tier-5 helpers had made no commits despite the brief: say "commit each
    mission as soon as it is measured" and check `git status` in their worktrees after any restart.
  - Campaign tier-5 sweeps are steep and some missions are all-or-nothing (one unit flips 12/12 to 0/12): budget 6-seed scouting, then a
    12-seed confirm; when a band is unreachable, report the edge and leave the mission (owner accepted for lb_04/exp_02).
  - `ai match --ledger` has no kill attribution and counts transforms (tenders, rigs, Command Ship) as losses; read loss rates with that in mind.
- Session 20 lessons: (1) a single fixed-seed bot walk is not a balance measure: the campaign walks flip with the seed; judge a mission-tier
  by wins over 12 seeds (scratch/s20-ash-diag S20Sweep, ~2 h for all 45 on the 2-CPU box). (2) To split a rules effect, run the variants
  separately (ash damage only vs path cost only) before tuning. (3) Another session may land on main at any time: fetch main before opening
  or refreshing a PR, and pick D-/Q-numbers from origin/main at wrap-up, not from the session start. (4) A PR whose branch conflicts with
  main gets no CI run at all: check `mergeable` when CI doesn't start. (5) Tools tests that print to the console must be in the
  ToolsConsole collection, or they leak into another test's captured output on Windows CI.
- Lead: Opus for build sessions (the owner wants long unattended overnight builds); Sonnet for a pure review/question session. Helpers: Haiku default; Sonnet for sim core,
  determinism, serialisation, movement, combat, AI, scripting, and all Blender art.
- Repo clone: `/home/claude/rts_2027` (remote URL github.com/pwnzor11/RTS_2027.git; re-set it after a container restart); main has no branch protection, but land through a PR so Windows CI runs first
  (`gh pr create` fails — use `gh api repos/pwnzor11/RTS_2027/pulls -f title=… -f head=… -f base=main`); GitHub marks the
  PR merged when main fast-forwards to its head. Tag pushes are blocked: use `restore/<name>` branches.
- Setup: `apt-get update && apt-get install -y dotnet-sdk-10.0`; Blender `pip install bpy --break-system-packages`
  (got 5.2.3 on Python 3.13). Fonts come from apt (fonts-noto-core, OFL).
- Shallow clone: add fetch refspecs for other branches, e.g.
  `git config --add remote.origin.fetch '+refs/heads/wp/*:refs/remotes/origin/wp/*'` (and `integ-*`), so pushed
  branches get upstream tracking (the stop hook checks it).
- Helpers: worktrees under /home/claude/wt (create them yourself, from the integration branch that holds the contracts);
  wave rules in docs/process/HELPER_WAVE_RULES.md (copy docs/process/HELPER_WAVE_RULES.md to /home/claude/wt/WAVE1.md at the start of a session); build with
  `-m:1` (2 CPUs). Lead writes contracts first; helpers own files by function; expect merge-time fixes (late spawns in
  new tests, pinned hashes, golden regeneration, part-order tests).
- Art: renders take 5–20 min and share ONE lock — wrap each render in exactly one
  `flock -o /home/claude/wt/blender.lock …` (scripts must not self-lock). Art helpers run out of turns while queued: brief
  them to commit after each asset, and be ready to finish contact sheets yourself. Owner approves a pilot before any
  fan-out; send contact sheets with SendUserFile (tall sheets get scaled — split them to review).
- Windows CRLF: raw string literals in tests keep CRLF on a Windows checkout — normalise before searching for "\n".
  To check, convert all tests/*.cs to CRLF locally and run the suite.
- Sim rules: every new field hashed or allow-listed with a reason in HashCoverageTests; state parts are append-only
  (… players, economy, production, then extension parts such as "mission"); setup calls throw after the first Step (tests
  use Debug/Place commands); golden: `RTS_UPDATE_GOLDEN=1 dotnet test tests/Sim.Tests --filter Golden`.
- Never copy EA code (D-050). AI never runs inside Step (D-051). Lua only via ISimExtension (D-071). No floats or
  dictionary iteration in src/Sim. Scheduling tools stay forbidden for helpers (one created a stray task this session).
- Session 14 lessons:
  - 2 CPUs + 6-8 code helpers = 30-90 min dotnet lock waits. Brief helpers to run builds/tests in the FOREGROUND with a 600 000 ms timeout
    (or poll); a helper that backgrounds a queued test and ends its turn hands back "unverified" work. Stop such helpers and verify at merge.
  - Give every helper a private scratch dir (/tmp/claude-0/<pkg>/): one overwrote another's measurement script in the shared /tmp.
  - Overlapping UI packages: let ONE integration package merge them, build, and fix (s14-ui3 did ui1+ui2+obj+scale cleanly).
  - The game runs under xvfb for screenshots (recipe in the UI audit "Method"; box-drag needs xdotool mousemove_relative while held).
  - Stills: Cycles renders ~10 min each on one blender lock; three faction helpers in parallel worked (scenes built while others render).
  - Safety check refused: bulk deletes of CI artifacts, force-push, installing binaries on the owner's PC. Don't retry; hand the owner the command.
  - D-173 lesson: check what a diagnosis actually measured (here "13-15 structures" included the shaft and factories) before recommending a rule.
- Session 5 lessons:
  - Always `flock -o` (D-096) and install the dotnet wrapper first: /usr/local/bin/dotnet sets DOTNET_CLI_USE_MSBUILD_SERVER=0,
    MSBUILDDISABLENODEREUSE=1, UseSharedCompilation=false, then execs /usr/bin/dotnet. Without it VBCSCompiler holds the lock.
  - After cloning or creating worktrees run `git lfs pull && git lfs checkout` (pointer PNGs break Game tests).
  - Check what the remote integration branches already hold before launching a package (M3-16 was built twice).
  - Base every wave-2 worktree on the integration branch AFTER wave 1 merged (M4-12 missed the generator).
  - `git diff origin/main..` not `main..` (the local main ref goes stale after fast-forward landings).
- Session 4 lessons:
  - .NET builds also share ONE lock: wrap every dotnet build/test in `flock /home/claude/wt/dotnet.lock …` (D-090). Full
    suite ≈ 8 min; with 8 helpers queued, expect 30–60 min waits. Merge in batches and run one full suite per batch.
  - Helpers hand back while still queued, or re-send the same report many times: verify with git log, then TaskStop them.
  - Never `pkill -f` with a pattern that also matches your own shell command (killed the lead twice).
  - Shared enums are a collision point (two helpers both took FxKind = 3). Pre-assign enum values in briefs.
  - Art branches cannot be pushed from the cloud (LFS, D-084): keep them as `wp/art-*`, and at wrap-up rebuild
    `_art_push` in the owner's folder (LFS objects + bundle + push_art.ps1) through the device bridge.
  - Address SendMessage notes to the right helper id (a sprite note went to the audio helper).
  - The owner likes to see art: send every finished contact sheet for approval with a 1-line read per asset.
- Session 6 lessons:
  - Helpers get cut off mid-task while queued on the dotnet lock and hand back uncommitted work. Brief them to commit after
    each step, and when one reports "not finished", either resume it once with numbered steps or finish it yourself.
  - A helper that touches AI managers must also add any new long-lived field to that manager's Snapshot/Restore (M3-21 save
    format); the AI save→load determinism test catches it only for the paths it plays.
  - Mirror-symmetric AI placement stalemates identical AIs (D-104). Any symmetry fix in AI code needs the Directorate mirror
    test (ADirectorateMirrorAtVeteranDoesNotFreeze) and the pinned default-skirmish hash run before merging.
  - `ai match` now seeds each game of a pair separately; numbers from before session 6 are not comparable.
  - Remote branch deletion and folder requests outside RTS_2027 are blocked by the session safety checks: ask the owner.
  - The owner's RTS_2027 folder can be linked through the desktop app (device bridge); read-only checks of it are fine.
- Session 7 lessons:
  - Every helper test command gets a hang guard: `flock /home/claude/wt/dotnet.lock timeout 580 dotnet test ... --blame-hang-timeout 5m`.
    One deadlocked test (an awaited hand-made Task) held the shared lock and stalled the whole wave; kill only that testhost by pid.
  - Helpers that queue on the lock hand back early or reach for scheduling tools (three created "placeholder" reminders even
    though the brief forbade it). Brief them: run builds as FOREGROUND calls with a 600 000 ms tool timeout, rerun if still queued,
    never hand back while queued, no monitors, no scheduling, no mcp__remote-devices__* tools.
  - Haiku managed well-bounded packages (personas, chat panel) but gave up on the setup/save package while queued; Sonnet finished it.
  - After cloning, run `git lfs install` BEFORE `git lfs pull`; check `git lfs ls-files` shows `*` (not `-`) or the scene/menu proof
    tests fail with DivideByZero.
  - A worktree for measurements: `git worktree add --detach /home/claude/wt/measure <branch>`, Release build of src/Tools; each
    16-game `ai match` cell takes 1–2.5 min, the whole M4-16 set about 15 min with two lanes.
  - New sim state parts move the golden hashes, SkirmishDefaultHashTests and CombatTests' final hash; re-pin those only, and only
    after checking that the part sub-hashes other than the new one are unchanged.

- Session 8 lessons:
  - `gh pr checks` uses GraphQL, which is blocked: poll `gh api repos/pwnzor11/RTS_2027/commits/<sha>/check-runs` instead (a watcher
    on `gh pr checks` silently waits forever).
  - GitHub's GH008 hook rejects a push that references any LFS object it lacks anywhere in history; `lfs.allowincompletepush` does not
    help. Rewrite the offending commits (filter-branch index-filter to existing blobs) and check objects with the LFS batch API
    ("download", real sizes, at most 100 objects per request).
  - Building sprite manifests need a [house] block (HouseRamp.Standard) and fx anchors inside the frame, or Game tests fail.
  - `ai match` cells need 64 games (32 seeds x 2 sides): a 16-game cell resolves only about +-12 points; a 32-seed cell takes 8-10 min.
  - Background runs must use run_in_background directly; a trailing `&` inside the command is killed.
  - `ai match --trace N --game G` prints per-side army, income, tier and wave lines for one game (M4-16 diagnosis).
  - Fetch refspec for integration branches: `+refs/heads/integ-*:refs/remotes/origin/integ-*`.
  - When checking on a helper, cd back to your own worktree afterwards: the stop hook checks the current folder and will flag the
    helper's uncommitted work.
  - CommanderReplayAndSaveTests can time out under heavy CPU load (passed 3/3 alone).

- Session 9 lessons:
  - Direct pushes to main are refused by the session safety check even as a fast-forward: land with
    `gh api -X PUT repos/pwnzor11/RTS_2027/pulls/<n>/merge -f merge_method=merge -f sha=<head>` after CI is green.
  - Pattern: integration branch `integ-s<N>`, snapshot it to `land/s<N>-w<k>` for each PR so later merges do not move the PR head.
  - Test summary: `--logger "console;verbosity=normal"` and grep `Total tests|Passed:|Failed:|^\s+Failed ` ("Passed!" never prints).
  - bpy through the proxy stalls: download the wheel with a resumable `curl -C - --max-time 120` loop, then pip install the file.
  - xUnit analyzer errors (xUnit2031 etc.) fail the whole test project build: build tests before handing a package back.
  - The Monitor tool expires after 5 minutes: poll CI with a run_in_background loop instead.
  - CommanderReplayAndSaveTests asserted one request; a slow Windows runner sends two. Now `Assert.NotEmpty` (fixed).
  - The shell's cwd drifts into worktrees after `cd`: put `cd <dir> &&` at the start of every command.
  - A/B a failing AI test with one data flag (supply on/off) before reading code: it splits "caused by the feature" from "already red".
  - Lead-only small packages (one function, <100 lines) are faster than briefing a helper and waiting on the build lock.

- Session 10 lessons:
  - Four waves of 4-7 Sonnet helpers each ran 1-3.5 h on the 2-CPU box; merging one by one as reports arrive, then a scoped
    M7/hash test run per merge and one full suite per wave, kept every PR green first time except one Windows-only flake.
  - Python probes on the Windows runner can take over 20 s (Store stub): treat a probe timeout as "not available" (SfxrTests fixed).
  - Several helpers edit the same allow-lists (RulesOfSweepGrepTests, HashCoverageTests) and the RulesHash doc comment; these are
    the usual merge conflicts, trivially resolved by keeping both sides.
  - Parts that only write new arrays when they are in use (naval, effects, stats, tunnels "version 2 when needed") keep every old
    hash; ask helpers for that pattern instead of an unconditional format bump.
  - Adding ship types to the real data made every game write sea labels: SkirmishDefaultHashTests moved on the "naval" sub-hash only.
  - `/usr/bin/dotnet vstest <dll> --Tests:<name>` runs a built test dll without the dotnet wrapper (used for soak runs).
  - A helper created a scheduled task despite the brief (session 10, "x"); never delete or act on such tasks on a helper's request.

- Session 11 lessons:
  - Helper branch names can collide with old remote branches (`wp/m7-14ui` existed from session 10): suffix new ones with `-s<N>`.
  - Force-push is refused by the safety check: when a helper amends a pushed branch, push under a new name instead.
  - Art fan-out: 5 Sonnet art helpers on one Blender lock took ~3-4.5 h for 44 assets. Review every sheet: catch draw_scale double
    scaling (ships), tread-like hover bases, wrong hull colour. Contact sheets live in git-ignored scratch/; read them before cleanup.
  - Data shape problems show up only when the AI plays: the shoreline water masks fit south coasts only (Q-55) and the Command Ship
    could not Deploy on water (D-150). Run an AI game on the real data before calling a faction playable.
  - The device bridge can disconnect mid-session: build the art push as a zip (bundle + LFS objects + push_art.ps1) and send it with
    SendUserFile; a 46-sprite faction is about 5 MB.

- Session 12 lessons:
  - The owner was present and answered in batches with AskUserQuestion; "full send" after a pilot meant: write the other pilots and the
    fan-out without another review gate. Put every remaining writer choice in one review file instead of asking mid-run.
  - Mission fan-out: one Sonnet helper per faction writing acts 2-4 (+ ending) took 30-60 min each on the 2-CPU box with the dotnet lock;
    ask them to commit one mission at a time — a container restart lost no committed mission, and SendMessage resumed both helpers.
  - Shared briefs as files (scratch/briefs/*.md, read by absolute path) kept each launch prompt to ~15 lines.
  - Tests that pin "which missions exist" or placeholder text break the moment content lands: use a temp data folder or an inline fixture.
  - Ids in data (`next`, campaign lists) need a cross-check test; helpers guessed `left_behind_02` and `expedition_02`.
  - Missions ran without player factions in the sim until s12 (faction rules silently off): any new mission-only setup path must reuse
    MissionSession.MakeSetup.
  - Windows CI: `VSTEST_CONNECTION_TIMEOUT=600` in ci.yml; a test-host connect timeout is a runner problem, re-run once, then fix the env.
  - GitHub Actions minutes ran out once; the repo is public since (D-159), so Actions are free.

- Session 15 lessons:
  - New sprites (LFS) cannot be pushed from the cloud. Package them for the owner: `git bundle create <zip>/x.bundle <base>..<branch>`, copy EVERY
    LFS object referenced by any commit in the range (not just the tip: `git lfs push` checks history; the first packs package missed 9 versions),
    and a push_art.ps1 that fetches, verifies the bundle, copies objects into .git/lfs/objects, `git lfs push origin <branch>`, `git push`.
    Ship it as a .zip (the owner's browser refuses a bare .ps1). Keep art commits off branches you need to push until the owner has pushed.
  - Licences: OpenGameArt and kenney.nl block automated reads. Read the packs' own licence files; get verbatim licence texts from GitHub
    (raw.githubusercontent.com/spdx/license-list-data/main/text/<id>.txt works). CC-BY-SA 3.0 is not GPL-compatible: keep such art as separate,
    separately licensed data files (0 A.D. props) and never in GPL sprite sheets; avoid it in tooling that mixes (Warzone page-6/17/30, wheels).
  - Enum-count pins live in several contract tests (M4, M6, M7): grep for `Enum.GetValues<CommandKind>().Length` when adding a command.
  - Windows CI catches file-lock bugs Linux misses (a test deleted a replay file still open): close sessions (SaveReplay) before deleting.
  - A container restart lost nothing committed; helper reports can be recovered from the end of their task transcripts.
  - When a re-rendered asset and a renderer-side scale option overlap, give the asset a manifest flag (figure_scale_permille) so they do not stack.
  - The owner answered every question within minutes; batching 2-4 questions with AskUserQuestion and sending contact sheets first worked well.
- Session 13 lessons:
  - The auto-mode safety check refused `gh api -X PUT …/pulls/<n>/merge` ("merge without review"). Do not look for a way around it;
    leave PRs open, stack later work on the same integration branch, and ask the owner to merge (or to allow merges) at the end.
  - Squashing a helper branch with `git reset --soft <integ>` after the integration branch moved on silently REVERTS everything merged
    since the helper's base. Squash against the merge base (`git reset --soft $(git merge-base …)`) or apply the helper's diff
    (`git diff <base> <tip> | git apply --index`) onto the integration branch, and check `git diff --stat` before landing.
  - The repo moved to github.com/pwnzor11/RTS_2027 ("This repository moved" on push): `git remote set-url origin` fixed it.
  - LFS pulls in the cloud need the repo added to the session (add_repo, push access); then all LFS files check out.
  - The device bridge VM has no git-lfs: pulls in the owner's folder fail; the owner pulls on Windows.
  - Helpers on the shared dotnet lock could not finish Sim.Tests/Tools.Tests inside 580 s: the lead runs one full suite per batch.
  - The solution file is `RTS_2027.slnx` (dotnet test RTS_2027.slnx …).
- Session 17 lessons:
  - A container restart stops running helpers; nothing committed or on disk is lost and SendMessage to the same helper resumes it with its context.
    Brief every helper to commit after each numbered step, and push helper branches when they have commits (the stop hook asks for it).
  - The owner's laptop runs a 16-row, 64-game series in about 90 minutes; the 2-CPU cloud box needs that long for one row. Put measurement scripts
    in tools/measure, hand them over, and read the results from his folder through the device bridge (logs are ASCII with CRLF; PowerShell `*>`
    logs such as the re-render logs are UTF-16).
  - Measure the baseline before setting a blocker: layout 1 fails the 60 % start limit itself on two biomes, and the plain 10-minute income mean
    tracks game length, not income.
  - A stall with "0 structures, 0 units" for BOTH sides is a setup problem (start units), not an AI problem: check SkirmishStart before the tactics code.
  - Art drift: when a full re-render differs from committed sheets, compare render-commit times with later edits to shared material tables
    (`lb_common.py` MATERIALS) before touching a script; here the sprites were stale, not the scripts.
  - To read LFS files from a local-only branch in the owner's folder (no git-lfs in the bridge VM): `git cat-file -p <branch>:<path>` gives the
    pointer, the object is at `.git/lfs/objects/<aa>/<bb>/<oid>`. In the cloud, `git lfs fetch origin refs/remotes/origin/<branch>` (the short name fails).
  - A helper made one stray device-bridge call despite the brief (no effect). Keep "no mcp__remote-devices__* tools" in every brief.

- Session 19 lessons:
  - Local merge batches must include Scripting.Tests (or the campaign bot classes) whenever a change touches movement, combat, economy or
    infantry rules: the campaign bots swing on small changes and Windows CI found ashfall and path regressions only after the PR.
  - Bisect campaign regressions with temporary rules switches (e.g. `ashfall_damage = 0` locally) and per-merge-commit checkouts before reading
    code; it split "ash" from "path" from "data" quickly. Never commit the local switch.
  - A full Scripting.Tests run plus Sim/AI/Game takes well over an hour on the loaded box; the background run limit (2 h) killed one batch.
    Let Windows CI verify slow projects in parallel by pushing a land/ branch early.
  - The safety check refuses force-pushes even to our own land/ branches: open a new land branch and PR instead (#66 superseded #62).
  - Helpers' "assumed" picks that touch player-visible behaviour go to OPEN_QUESTIONS as "assumed — confirm" (Q-72).
  - The owner answers phone pushes quickly: batch 1-5 picks per push with a recommendation each; PushNotification works.
- Session 22 lessons:
  - add_repo (push access) is refused by the auto-mode check unless the owner asks for it in chat; once added, git push and LFS *downloads* work,
    but LFS *uploads* from the cloud are still refused (S3 "Forbidden"). Keep new LFS files off branches the lead must push, or hand the owner a
    package: bundle + a push script. Do NOT send LFS objects through SendUserFile/device_commit_files: WAVs arrived re-encoded (checksums broke).
    Rebuild objects on the owner's side from his own working files (git show HEAD:<path> | sha256) instead.
  - git commands in the device bridge leave .lock files (no delete permission): use `git show`/`git cat-file`, not status/diff/checkout, and move
    any stray `.git/index.lock` aside.
  - The owner's Windows has Python 3.13 (art venv) but no 3.11; laptop setups now try py -3.11, then uv, then winget's Python 3.11.
  - Laptop scripts written blind need one quick dry run by the owner before a long run: missing packages (torchsde) only show at model load.
  - Never put credentials in docs/briefs; when the owner pastes one, don't use or store it and ask him to rotate it.
  - Art: the owner judges heroes by eye; a quick 24-sample cloud preview sheet per round, then full renders on the laptop, worked well.
- Session 21 lessons:
  - Check GitHub for a parallel session before starting (`git ls-remote origin 'refs/heads/*s<N>*'`): a whole session 20 had run overnight;
    build on its PR and handoff instead of redoing it.
  - Owner policy (D-220): never spend time keeping development saves or replays loadable; re-pin hashes freely.
  - The owner wants campaign sweeps and skirmish series on his laptop, not the cloud box: write a tools/measure script, he runs it and says
    "done"; read the summary through the linked folder. The laptop runs all 45 campaign mission-tiers in ~21 min (cloud: 1-2 h per pass) and
    gives seed-for-seed identical results.
  - Find root causes with the per-unit trace before scaling numbers: three missions lost to the same weapon-range gap, fixed once in the sim.
  - A sim rule change voids every earlier sweep: re-sweep all missions, keep only retunes that are still needed (dir_04's round-1 change was not).
  - Brief retune helpers: don't shorten visible timers, keep each tier's identity, set TMPDIR for the trace probe; tier-5 cliffs are common
    (several missions are all-or-nothing for the bot).
  - Don't merge into the folder a running test reads its data from; don't wrap long test runs in the shared build lock (helpers queue behind it).
  - The proxy blocks Actions caches and numeric-id artifact pagination; page artifacts with &page=N.
- Session 18 lessons:
  - Helpers cannot write report .md files (the harness refuses "report files from subagents"): brief them to hand back the full text, and save
    it from the task transcript (the lead used a small script that pulls the SubagentHandback text out of the .output JSONL).
  - The 5-hour usage limit cut off 5 helpers twice; SendMessage after the reset resumed every one of them with its context and commits.
  - "Verify only" packages that pin today's behaviour (`Audit_` test + skipped `Desired_` twin) let a whole audit land without moving a hash,
    and give the fix session ready-made acceptance tests.
  - A full-suite run in the background on a box loaded with live-play helpers hit the 1-hour background limit: run it per project
    (`dotnet test tests/<P>.Tests --no-build`) after the helpers finish, with run_in_background and a 2-hour timeout.
  - Live play under Xvfb found the worst UI bug (structure-lane soft-lock); code reading alone had missed it. Keep one live-play reviewer.
  - Wave-1 static estimates were wrong both ways when measured (path stall 3 s estimated, 22.6 s measured; hash cost 9-15 ms estimated, 3-5 ms
    measured; Mountains Expedition "3 of 8 seeds" was 80-98 % of maps). Always measure before ranking.
