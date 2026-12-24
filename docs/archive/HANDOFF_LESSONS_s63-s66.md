# Handoff lessons of sessions 63-66 (moved here in session 71)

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
