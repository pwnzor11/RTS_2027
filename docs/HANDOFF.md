# Handoff: Session 75 — the owner's play-test, then the release candidate and 1.0.0
Last commit: `docs: Session 74 handoff` (in PR #168). Laptop folder: `git checkout main; git pull`.
Where things stand: beaten AIs surrender (D-456), the AI of tiers 2-5 on generated maps builds walls and gates (D-457), researches most of its upgrades and digs a Bore Head (D-458), mined-out ore comes back after 5 minutes (D-459), and the balance was brought back in line (D-460, docs/balance/s74_session.md).
**No release tag exists for this code:** the owner tags `v1.0.0-rc2` on main.

## Start here (session 75; shown to the user as the plan; nothing starts until they say go)
**Ask first:** Q-s74-1 (the numbers of D-456 to D-459), Q-s74-2 (the wider AI on hand-made maps too?), then what the play-test turned up: does the AI give up too early or too late, do the walls look right, is the ore generous enough?
0. Owner: play a skirmish at Veteran or Elite (USER_CHECKS session 74).
1. Owner tags the release candidate: `git fetch origin; git tag -a v1.0.0-rc2 -m "1.0.0 release candidate 2" origin/main; git push origin v1.0.0-rc2`. Then check the release run.
2. Owner checks that gate `v1.0.0` (D-405): M9-15 two-PC LAN with the Firewall prompt and Wi-Fi; M7-14 a human game as the Expedition; M10-27 one mission with sound; USER_CHECKS sessions 66-74.
3. Fix what the checks turn up (developer notes: Debug build, Ctrl+F1, then `/process-new-notes`). Tag `v1.0.0` with the owner's go (annotated, notes from docs/RELEASE_NOTES_1.0.md).
4. Leftovers by choice: single maps that are not even (every row is in the band only as the mean of its maps); the campaign walk script does not win 36 of the 96 tier 4-5 walks (measured only, D-420); #58 (one seed that draws).

## Half-finished work
- None. All cluster jobs of session 74 are finished and in the balance report.

## Waiting on the user
- Q-s74-1 and Q-s74-2; the release-candidate tag; the owner checks above.
- Delete merged branches on GitHub (the session proxy refuses deletes): integ-s65 to integ-s74, docs-s71-answers, docs-s72-wrap, integ-s67w2 to w4, docs-s69-answers, docs-s66-tag, wp/s67-voice, wp/s65-tut, exp/s66-a11k.
- Cluster: huntsman has been off the network since 2026-12-20: check its power brick and fan. queen stays cordoned for Tdarr.
- Laptop folder k3s-cluster: `claude/rts/s73/voice/nomodem-nrf46/` and `voice73.tgz` there are stray copies and can be deleted.

## How to run this session
- Session 74 lessons:
  - **Judge a rule on recorded games before shipping it:** `Tools ai match --standing <file>` writes army, money and base of both sides each 10 s; the surrender rule was chosen on 640 such games, with no wrong call.
  - **Submit the build, wait until it is done, then the series.** Series pods that wait for a binary took every slot, and the build waited for them (25 minutes lost).
  - **The ledger does not see a building that changes type in place** (a Hatch that becomes a Bore Head keeps its slot): count by type in a test instead.
  - **`Wall` is also true for gates** in the rules; ask for `Wall && !Gate`.
  - **A planner that looks its types up on first use must do so in every entry point:** after a load the first call can be the placing, not the planning.
  - **More ore helps the cheap factions:** the Left Behind and the Authority gain, the Directorate loses. Cash reserves above about 1 500 act like a switch: 1 900 to 2 400 credits took one row from 51 to 11 %.
  - Scripts: laptop folder k3s-cluster `claude/rts/s73/` (sur2.py surrender rules, und.py endless games, upw.py upgrades and walls, never.py).
- Session 73 lessons:
  - **Count what is built before tuning what is bought:** `Tools ai match --ledger` now counts structures too; a count over the old games found 17 units and 13 structures no AI had ever built.
  - **A frozen winner looks like a balance problem:** a side with 28 000 credits bought nothing for 44 000 ticks because it was over its supply cap and the build order waited for a harvester. Trace one drawn game (`--frozen N`) before changing numbers.
  - **"Undecided at 30 000 ticks" is not a draw:** most of those games finish by 60 000. Quote both.
  - **Ships are wasted on strips of sea:** the Expedition lost 83-100 % at tiers 4-5 on Mountains and Ash Plains because a third of its money went into a navy.
  - **The Left Behind answers to an early `army_cap`, hardly to `unit_reserve`;** the other factions the other way round, but on Ash Plains the reserve is a cliff too (20 credits moved one row from 6 to 76 %). Biome tables beat layout tables.
  - **An AI feature must not draw from the shared random numbers when it is off,** or every old game changes. Prove it: keys off, same games as main.
  - **Tests that wait for the AI to do something must look through several seeds** (`SupportHarness.ShowsUp`), or the next balance change breaks them.
  - **A new `[regular]` key reaches the campaign too:** put skirmish-only behaviour behind the skirmish / LAN check.
  - **Two projects share the cluster:** `kjob.py put/fetch` used one temp name and swapped files between them; it now uses a new name per call. Compare md5 after a copy, and never type a base64 blob by hand.
  - **The real game runs in the cloud box** (Xvfb, a throwaway worktree with the LFS pointer files removed from its output folder). Focus the window with `xdotool windowfocus` and hold each key and click for about 0.35 s.
  - Scripts: laptop folder k3s-cluster `claude/rts/s73/` (sub.sh, dtl.py tally per map style, late.py, never.py, dtrace.py).
- Session 72 lessons:
  - **Try `unit_reserve` before `army_cap`:** the reserve is a slope (500 to 2500 credits), the cap a cliff (18 to 22 units) that also makes stalemates.
  - **Screen on 64 games, confirm the pick on 256 fresh seeds:** one pick of five did not survive that.
  - **Measure every row before writing "all in the band":** the seven Zoned rows left out of session 71 held three that were out of the band (10, 18 and 32 %).
  - **Strengthen the loser first, then weaken the winner:** Directorate 4 v Authority 4 was fixed by giving the Directorate its plain unit mix back; the Expedition had no such lever.
  - A matchup tier subtable cannot set the naval keys or `aa_cap_before_air`; those go in the table without a tier.
  - Scripts: laptop folder k3s-cluster `claude/rts/s72/` (gen72.py variants, dt.py tally).
- Session 71 lessons:
  - **A counter that wins nothing still costs army:** detectors and anti-air bought by the AI lost 5-20 points wherever the enemy did not bring what they counter. Buy expensive specialists only while ahead (`_planner.Ahead`).
  - **Measure "without" on the same seeds before blaming a change:** Authority 4 v Expedition 4 on layout 2 read 93 % on 48 games and looked like the new types' fault; without them it is the same.
  - **Never edit data while a suite runs from that tree:** one baseline run showed 61 false failures.
  - **New mission rewards break the exact reward pins** (tests/Scripting.Tests S48-S53): `grep -rn UnlocksOnWin tests` before pushing.
  - **Render work can be judged without the game:** `tools/terrain_dump` writes a baked map; a small program that bakes one test field per density shows the whole range in a second. Then one real run in Xvfb: the full game needs more than the
    cloud box's 8 GB, so use a throwaway worktree with most unit sprites deleted from its output folder.
  - **A texel may read only the 3x3 cells around it** (`CellGrid.RepaintSet`), or mining leaves stale edges; TerrainFieldTests proves it.
  - New detector or gun that needs water, power or set-up: see `SpecialistManager` and D-444.
- Lessons of sessions 67-70: docs/archive/HANDOFF_LESSONS_s67-s70.md.
- Lessons of sessions 63-66: docs/archive/HANDOFF_LESSONS_s63-s66.md; of sessions 61-62: docs/archive/HANDOFF_LESSONS_s61-s62.md.
