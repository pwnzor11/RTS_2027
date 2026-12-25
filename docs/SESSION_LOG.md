# Session log
One short entry per session, newest last. Only the latest entry is read on resume.

## Session 1 · 2026-11-02
**Goal:** Bootstrap the project: handoff docs, clone the EA reference source, study it, research RTS
architecture / maps / resources / AI / campaign / art / technology, study five more open-source RTS
repos the owner supplied, synthesise, and run the design rounds.
**Done:** Handoff doc set, GPL v3 LICENSE, LICENSING.md with EA additional-terms rules, CLAUDE.md.
19 research files in `docs/research/` (01–06 EA code, 10–17 web, 20–24 other repos) plus
`00_SYNTHESIS.md`. Three design rounds completed in chat; decisions D-009..D-034 logged; design docs
`docs/design/01_architecture.md`, `02_game_design.md`, `03_setting_and_factions.md` written.
Setting chosen: alt-history atompunk (1962 exchange, set c. 2001); resource: ashfall + pitchblende;
factions: Continental Reconstruction Authority vs Directorate of the Interior.
**Commits:** 083c46c..(wrap-up commit), ids M0-01..M0-10b.
**Decisions:** D-001..D-035. D-033 is "assumed — confirm". D-006 was lead-proposed and the owner did not
object when told; treated as confirmed.
**Helpers:** 14 first wave (6 Sonnet code studies, 7 Haiku web research, 1 Sonnet technology options)
+ 5 second wave (2 Sonnet, 3 Haiku) + 1 Sonnet fact-check at wrap-up. No escalations. One launch
blocked by the auto-mode classifier for proposing to execute repo code; relaunched read-only.
**Reference clones (cloud workspace, read-only):** `/home/claude/ref/CnC_Remastered_Collection`,
`openage`, `freeaoe`, `ageServer`, `AOEMods.Essence`, `aoc-mgz`.
**Problems / notes:** Haiku helpers hit bot walls on Spring/0 A.D./OpenRA wikis; affected facts are
marked unverified in the files. Several research files run over the word target because of tables.
**User check:** see USER_CHECKS.md, Session 1.
**Next session should:** 1) ask about the setting doc and D-033; 2) M0-11 repo skeleton; 3) M0-12 art
pilot; 4) checkpoint.

## Session 2 · 2026-11-02 → 2026-11-03 (overnight)
**Goal:** M0-11 repo skeleton, M0-12 art pilot, then (owner's call) M1 planning, art polish and all of M1
in one unattended overnight session.
**Done:** .NET 10 solution with deterministic `Sim` (Fixed32, facings, slot arrays, Step, xxHash64 state
hash, save, replay), Roslyn determinism rules test, TOML rules + rules hash, Tools CLI, MonoGame window,
Windows CI (M0-11). Art pilot: one original tank in three arms at 48/64 px; owner picked arm B at 64 px
(D-039); v2 polish (M1-ART-01, D-043). M1 planned in four waves and built: map model/files/generator
(M1-01), rules schema v1 (M1-02), missions + infantry (M1-03), debug view on the real sim (M1-04), path
service (M1-05), buildings + one-cell gap rule (M1-06), fog + ghosts (M1-07), movement/blocking/crushing
(M1-08), combat (M1-09), desync tooling + headless match (M1-10), battle sandbox + overlays (M1-11).
**Commits:** 76b3983..(handoff commit), ids M0-11, M0-12, M1-ART-01, M1-01..M1-11.
**Decisions:** D-036..D-047. D-043..D-047 are "assumed — confirm" (overnight choices).
**Helpers:** 18 launches + 1 follow-up: Sonnet 11 (math, sim core, determinism rules, art, A0 migration,
map, missions, paths, buildings, movement, combat), Haiku 7 (data/CLI, game window + CI, rules schema,
debug view, fog, desync tooling, sandbox). No failed rounds, no escalations.
**Problems / notes:** tag pushes blocked by the workspace proxy (restore point is branch `restore/pre-m1`);
Windows CI caught a line-ending test bug (fixed with `.gitattributes`); a helper scheduled a stray "noop"
message (harmless, fired once). Headless match on test_64 favours the (4,4) start corner (geometric; mirror
duels are exactly symmetric) → M2-01.
**User check:** see USER_CHECKS.md, Session 2 (M1 block).
**Next session should:** owner tries the sandbox, confirm D-043..D-047, M2-01, plan M2.

## Session 3 · 2026-11-03
**Goal:** resume, confirm overnight decisions, adversarial review, M1.5 hardening, then all of M2.
**Done:** D-043..D-047 confirmed (D-049). Five-lens adversarial review (docs/reviews/2026-11-03_adversarial) with lead
verification; MonoGame licence finding corrected → D-050 (never copy EA code), D-055 (GPL §7 linking permission), D-060
(GPL-3.0-or-later, SPDX headers). M1.5 hardening (relations/teams/neutral, player state, actor view, boundary guards,
replay/save v6, publish + notices, test fixtures + golden, AI host + tier harness, debug console). M2 complete
(M2-01..M2-20): schema v2, SimHost + screen stack + menus, Noto UI font, GPU house colours, economy, production,
Authority roster, Rust Belt map, sidebar + minimap + real skirmish, Recruit AI, simultaneous damage, sprite rendering,
real Blender art for all 13 types with owner-approved pilots (Refinery, Rifleman), pixel-art effects, balance pass,
campaign pilot (MoonSharp host + "Survey" mission), sim fixes, art polish. Decisions D-049..D-072.
**Commits:** f10ac5f..(handoff commit); PRs #1..#6 (Windows CI before every landing).
**Helpers:** ≈ 40 launches (reviewers 5; builders mostly Sonnet, Haiku for data/fonts/console/map/publish). Art helpers
repeatedly ran out of turns waiting on the shared Blender lock; the lead finished three of them. One self-deadlock on the
lock (build_infantry re-locking under an outer flock) — fixed. One helper created a stray one-shot scheduled task (fired
once, harmless).
**Problems / notes:** LFS uploads blocked by the workspace proxy (owner converts). Windows CRLF broke raw-string tests
twice (now normalised; whole suite verified with CRLF test files). Mirror AI games were perfectly symmetric after D-065,
so Recruit gained seeded variation. Pilot cost: ≈ 10–12 h per future mission.
**User check:** USER_CHECKS.md, "Session 3 · M2 playable skirmish slice".
**Next session should:** owner play-test report → fixes; plan M3 (Directorate faction needs Q-29 tunnel spec; audio Q-31).

## Session 4 · 2026-11-03 → 2026-11-04 (evening into overnight)
**Goal:** play-test report, M3 planning with the owner, then a large overnight M3 build.
**Done:** owner play-test ("looks awesome") and Git LFS conversion; D-063 confirmed; M3 plan (docs/design/05_m3_plan.md)
with the tunnel spec, hardening + gates, radiation/Blackout, Directorate roster, audio sourcing (D-073..D-081). M3 wave 0
(contracts) and wave 1 (M3-02..M3-09) merged with lead integration fixes; PR #7 opened for Windows CI. Wave 2: M3-10
Directorate AI, M3-12 follow-ups (mission replays deferred), M3-13 Sunrise Device, M3-17 Archive with the owner-approved
lore, M3-INT integration gaps. Art: Directorate palette, pilot (conscript, vent ×3 rounds), 4 infantry, 9 vehicles
(turret layers reworked after owner feedback), dir_shaft structure pilot rev 2 — all owner-approved except the turret
rework and the shaft (morning review). New requests logged: main menu lobby (M3-16, running at wrap-up), Archive, and an
expansion plan — 4 factions, skirmish depth, LLM commander, spectator, procedural maps (D-085..D-088).
**Commits:** 94a16b9..(handoff commit) on integ-m3; art on wp/art-* (local only until the owner runs push_art.ps1).
**Helpers:** ≈ 30 launches (Opus 3: contracts, tunnels, hardening; Sonnet ≈ 22; Haiku 2). Lock queues (Blender and the
new dotnet lock) dominated wall time; several helpers handed back while still queued, and two kept re-sending reports
until stopped.
**Problems / notes:** LFS upload blocked → D-084 morning script. Two helpers collided on FxKind = 3 (fixed: InstantHit = 4).
Lead sent M3-08's sprite-layer notes to the audio helper by mistake → M3-18. pkill with a pattern matching the lead's own
shell killed the lead's command twice — don't pkill by command line.
**User check:** USER_CHECKS.md, "Session 4 · M3 so far".
**Next session should:** see HANDOFF (finish M3, then M4 skirmish depth + new-faction design and lore overnight).

## Session 5 · 2026-11-04 (overnight, unattended)
**Goal:** land M3, finish M3, M4 skirmish depth, M6/M7 design wave.
**Done:** M3 landed (PR #7, D-097) and M3-14 balance (PR #8). M3-11, M3-18, M3-19 (D-092), M3-20 (D-093) and M3-ART (lead-reviewed,
D-091; art on local integ-art) done. M4 plan (08_m4_plan.md) with every Q-M4 answer assumed (D-095); M4-01..M4-15 built and
landed (PR #9, D-094, D-098); M4-12 AI in PR #10. M6-01/M7-01 design docs + lore drafts. Decisions D-091..D-098.
**Commits:** 1a468e9..7696ca2 on main + PR #10 (AI) + this handoff; art on local wp/art-* + integ-art (owner pushes).
**Helpers:** ≈ 30 launches (Opus: M4-02, M4-04, M4-12; Sonnet for most sim/UI/art; Haiku for data/stats).
**Problems / notes:** the dotnet lock was starved by VBCSCompiler holding the inherited fd → `flock -o` + wrapper (D-096).
Fresh worktrees had LFS pointer PNGs (Game test DivideByZero) → `git lfs pull` + `git lfs checkout`. A helper duplicated
the already-merged M3-16 menu (stopped). One helper created a one-shot "check" scheduled task (deletion was blocked; it fired
once, harmless). M4-12 worked on an older base without the M4-02 generator, so its 4-player numbers used a stand-in map.
**User check:** USER_CHECKS.md, "Session 5 · M3 finished + M4 skirmish depth".
**Next session should:** see HANDOFF (owner review + art push, M4-16 balance, M3-21, then M5 LLM commander / M6 contracts).

## Session 6 · 2026-11-04 (attended; owner answering from a phone)
**Goal:** owner review and art push, M4-16 balance, M3-21 follow-ups, then M5 LLM commander foundations.
**Done:** owner answered every open question (D-099..D-103). M4-16 round 1: five start-bias sim fixes and per-game seeds in
`ai match` (D-104), AI finish-won-games + 4-player targeting with the tech hold off, garrison counters 50 % and Seismic Mortar 28
(D-105), 8× spectator benchmark. M3-21 done (D-106; AI state in saves, header v3). Faction.Neutral (D-100). Lore approvals
(D-101). M5 plan approved (09_m5_plan.md) and M5-00/03/04/08 built: src/Llm with contracts, providers, reply parser,
fog-honest summary, LLM settings page and DPAPI key store. Landed on main via PR #11 after Windows CI (D-107).
**Commits:** 6624e50..55a3a27 on main (PR #11) + this handoff.
**Helpers:** 11 launches (Opus 1: start bias; Sonnet 9; Haiku 1: lore). Lead finished the M4-16b AI package (committed, added the
new AI fields to the save snapshot, merged).
**Problems / notes:** the art is still not on GitHub: the owner re-ran the session-4 `_art_push`; only art_objects.tar (session 5)
reached the RTS_2027 folder, rts_art.bundle and the session-5 push_art.ps1 are still missing. Remote branch deletion and a
Downloads folder request were blocked by the session's safety checks (owner deletes old branches on GitHub). Helpers were
repeatedly cut off mid-task while queued on the dotnet lock; several handed back uncommitted work and needed a resume. The
mirror-symmetric AI placement patch made AI mirrors stalemate and was reverted (D-104). The full suite moved to 1 997 tests.
**User check:** USER_CHECKS.md, "Session 6 · M4-16 round 1, M3-21, Neutral, M5 settings".
**Next session should:** see HANDOFF (art push + reworks, M5-01/02/05 sim wiring, AI re-measure).

## Session 7 · 2026-11-04 (owner at work; said "do as much as you can, you decide the order")
**Goal:** M5 sim wiring and as much of the LLM commander as possible; Q-40 model lookup; AI re-measure. Art push waits on the owner.
**Done:** Q-40 answered from the live docs: Haiku 5.5 default, Sonnet 5.5 strong, effort low, first text block after thinking (D-108).
M5-01 directive command + "directive" state part, save format 9 (D-109). IDirectiveSource on AiDriver. M5-02 DirectiveBias in the
tiered AI (behaviour tests: all-in attacks earlier, turtle later, anti-air mix and tech focus shift as asked; plain games unchanged). M5-05 commander loop + real Test connection;
M5-06 eight leader personas; M5-07 chat panel (Enter, /to N); M5-09 Cmdr toggle, save header v4, spectator "LLM" tag; M5-10 replay
and save tests, loaded saves rebuild commanders (CommanderSet). Chat lines stay out of the sim/replays (D-110, assumed). M4-16 round 2
re-measured: tier ladder flat or inverted, target not met (docs/balance/m4_16_round2.md). Landed via PR #12 after Windows CI.
**Helpers:** 6 launches (Sonnet 3: M5-02, M5-05, M5-09 retry; Haiku 3: M5-06, M5-07, M5-09). The Haiku M5-09 gave up while queued and
was replaced by Sonnet. Three helpers created one-shot "placeholder" reminders against the rules (all fired harmlessly); one tried a
device call on the owner's laptop (refused before running: no folder linked).
**Problems / notes:** an M5-05 test deadlocked while holding the shared dotnet lock and stalled every helper for ~10 min (lead killed
the testhost); LFS images were pointer files until a second `git lfs pull` (scene/menu proof tests failed until then). Two pinned
hashes and the goldens moved for the new state part only. Art still not on GitHub.
**User check:** USER_CHECKS.md, "Session 7 · M5 LLM commander".
**Next session should:** see HANDOFF (art push + reworks, owner LLM play-test, M4-16 diagnosis, M6 contracts).

## Session 8 · 2026-11-04 (art push, reworks, M4-16 round 3, M6 contracts)
**Goal:** get the session-4/5 art onto GitHub and main, the ART-S6 reworks, M4-16 diagnosis, M6 contracts.
**Done:** the owner pushed the art from the PC; six lost first-draft LFS images blocked the push (GitHub GH008), so the two draft
commits were rewritten to the current images (D-115). Art merged to main via PR #13 with renderer support for the session-4
companion turret/shadow sheets (D-114) and [house] blocks on 20 manifests. ART-S6 reworks piloted (Seismograph, owner approved)
then fanned out: Searchlight, Gate open state, Assembly Bore, Hatch cage, Rad Mortar with the radiation green (D-116, D-117);
PR #14. M4-16 round 3 diagnosis (docs/balance/m4_16_round3.md): higher tiers lose by sending small timed waves into a bigger home
army; tech spending second; round 2's 2 v 1 inversion was noise. The owner set the tuning rule (D-113). Tech hold measured: no effect.
A wave strength gate + escalation helps (Authority 2v1 50 -> 62 %, 3v2 34 -> 45 %, 4v3 26 -> 32 %, 5v4 not improved); the owner
asked to wrap up before it was made real code, so it is saved as scratch knobs on `wp/m4-16r3-wip` (untested, not on main). M6 plan
(docs/design/10_m6_plan.md) and M6-02 contracts landed via PR #15 (D-118, save format 10).
**Commits:** ed79d8c (PR #13), dfd2bc7 (PR #14), 6da7931 (PR #15), plus this handoff (which also carries the M4-16 round-3 docs and
`ai match --trace`).
**Helpers:** about 9 launches (Sonnet: companion-sheet renderer, three art rework lanes, M4-16 round 3, M6-02; pilot by the lead).
**Problems / notes:** the cloud cannot upload LFS objects (D-084), so art went through the owner's PC twice; `lfs.allowincompletepush`
was a wrong suggestion (GitHub checks server-side). A container restart killed one art helper after its render finished (lead
committed it). CommanderReplayAndSaveTests failed once under load and passed 3/3 alone (flaky under CPU pressure). `gh pr checks`
uses GraphQL, which is blocked: use `gh api repos/pwnzor11/RTS_2027/commits/<sha>/check-runs`.
**User check:** USER_CHECKS.md, "Session 8 · Art on main, reworks, M6 contracts".
**Next session should:** see HANDOFF (M4-16 fixes, M6 wave 2, owner LLM play-test).

## Session 9 · 2026-11-05 (unattended overnight: Left Behind playable, veterancy, supply, M7/M8 plans)
**Goal:** the owner's overnight plan (Project doc claude/session9_overnight_plan.md): M6 waves 1-3, M4-16 round 4, M7 plan with
supply and veterancy designs, art push, wrap-up.
**Done:** Wave 0 logged decisions and cleared the lore DRAFT banners (D-119..D-124). M6-03..08 (rigs, salvage, raiders, auras,
storm, faction data) and the M6-09 game layer, M4-16 round 4 (wave strength gate lands, D-131; Q-43 measured, within noise) and the
M6-10 Left Behind AI. Designs: docs/design/11_m7_plan.md, 12_m8_plan.md, 13_supply_cap.md, 14_veterancy.md (D-125..D-130).
Veterancy VET-1..5 (save format 11). Supply SUP-1..3 + SUP-5, held off by default (D-133) because three AI tests fail with it on.
Left Behind Archive/lore (27 entries), Expedition lore (40) and 7 personas, all assumed — confirm. Left Behind art (pilot approved by
the lead, then 14 structures, the packed rig and 16 units) on local branch `art-s9`, staged in the owner's `_art_push` folder.
Balance tables for the owner: docs/balance/s9_tables.md, m4_16_round4.md, m6_10_ai.md.
**Commits:** PR #17 (6883266, M6 sim + data + plans), PR #18 (d88515a, M6-09 + M4-16), PR #19 (wave 3), plus this handoff.
**Helpers:** about 16 launches: Sonnet for sim, AI, game layer and the two art lanes; Haiku for the tables doc; the lead wrote the
lore/design merges, SUP-5 and the merge-time fixes. The owner answered three kickoff questions before bed (D-129).
**Problems / notes:** a direct push to main was refused (use the PR merge API); one flaky Windows test fixed; the Directorate
mirror test was relaxed with measurements (draws 12 vs 13 of 32); the Second Drift could never fire (entrance range copied from the
Sunrise) — fixed; supply on slows the AI (3 tests) — parked per the guard rail.
**User check:** USER_CHECKS.md, "Session 9 · Left Behind playable, veterancy, supply cap".
**Next session should:** see HANDOFF (art PR, supply on, M6-12 acceptance, VET-6, M7-02).

## Session 10 · 2026-11-05 (supply on, veterancy AI, M6-12 acceptance, M7 naval systems)
**Goal:** HANDOFF "Start here": art PR, supply on (SUP-4/6), M6-12 acceptance, VET-6 + info panel, M7-02 contracts, then M7 water
locomotion and the Expedition skeleton. The owner confirmed every session-9 assumption and the play-test (D-134).
**Done:** Left Behind art PR #20. Wave 1 (PR #21): SUP-4 sidebar, supply on by default (D-135), VET-6 AI and the info panel (D-136),
M7-02 contracts (D-137, save format 12). Wave 2 (PR #22): M7-03 ships, M7-06 shipments, M7-07 beachhead (D-138..D-140), M6-12
acceptance (216-game soak, 0 desyncs, Left Behind golden replay), Left Behind salvage AI fix (D-141), SUP-6/VET-7 tables. Wave 3
(PR #23): M7-04 landing, M7-05 submarines, M7-08 Expedition data, M7-12 Salvo Array, M7-13 ocean maps (D-142..D-145), fixes (D-146).
Wave 4 (PR #24): M7-09 carrier, vehicle passengers, M7 UI, skirmish Ocean option, start kit/ship exit/effects/building sonar (D-147).
Owner questions Q-52..Q-54 (balance); no rules numbers of existing factions changed.
**Commits:** PR #20, #21 (8621f5d), #22 (9cae9e1), #23 (d8cc460), #24, plus this handoff.
**Helpers:** about 24 launches, all Sonnet except fix10 (Haiku); the lead merged, resolved two trivial conflicts, filled the Salvo
data and wrote the docs.
**Problems / notes:** one helper created a stray scheduled task ("x") despite the brief (refused to act on it for the helper); a
Windows-only SfxrTests flake (Python probe timeout) failed PR #23 once, fixed; CommanderReplayAndSaveTests flake fixed for good
(waits on the request task). Balance: Left Behind early income 20-31 % under the others (Q-52); supply win-rate spread unresolved
within noise (Q-54); rank 3 rare outside the Directorate (Q-53).
**User check:** USER_CHECKS.md, "Session 10 · Supply on, veterancy AI, naval groundwork, ocean maps".
**Next session should:** see HANDOFF (owner answers, M7-10 Expedition AI, M7-14 faction pick and acceptance, M7-11 art pilot).

## Session 11 · 2026-11-05/06 (Expedition playable: AI, faction pick, income, acceptance; Expedition art)
**Goal:** HANDOFF "Start here": owner answers, M7-10 Expedition AI, M7-14 faction pick and acceptance, M7-11 art pilot. Unattended
except for the art approval.
**Done:** owner took every recommendation (D-148; Q-52..Q-54 answered). Wave 1 (PR #26): Expedition Recruit AI with naval deploy and
tender-lane fixes (D-150, D-151), Expedition in skirmish setup with coast rules, ship/hangar sidebar, tooltip and editor-marker fixes,
Archive entries (campaign-gated secrets), LLM summary naval fields. Art pilot: owner picked variant A for both (D-149); hover-skirt and
scale fix; fan-out of all 44 remaining sprites by five helpers, lead-reviewed with fix rounds (ships), combined on `wp/art-exp-all`.
Wave 2 (PR #27): Expedition income tuned (D-152) and naval strikes; Expedition golden replay with save/load; 210-game soak with
Expedition (0 desyncs, 0 exceptions, 0 stuck ships); Q-54 re-measure (spread 14.1 off / 13.3 on, no change).
**Commits:** PR #26 (c32b6ab), PR #27 (this handoff), art bundle `rts2027_art_push_s11.zip` for the owner.
**Helpers:** 12 launches (Sonnet: AI, art ×6, balance, acceptance; Haiku: game layer, Archive, LLM); fix rounds for the AI (×1),
Archive (×1), Glide Tank (×1), warships (×2).
**Problems / notes:** shoreline buildings fit only south coasts → Q-55 (stop-gap: South default); a stale session-10 branch name
collided (`wp/m7-14ui`); force-push refused (stale `wp/m7-arch`); device bridge disconnected, so the art goes to the owner as a zip.
§6 bullet 1 (Expedition beats every tier) is not shown yet.
**User check:** USER_CHECKS.md, "Session 11 · The Overseas Expedition is playable".
**Next session should:** see HANDOFF (art PR, Q-55, Expedition per-tier AI).

## Session 12 · 2026-11-06/07 (owner answers, M7 close-out, LLM commander tests, tier 5 fix, the whole M8 campaign)
**Goal:** HANDOFF "Start here" (art PR, Q-55, Expedition per tier), then M7 close-out and M8. Owner at home and answering all session.
**Done:** owner answered every open question (D-153..D-155, D-158..D-163). Expedition art landed (PR #28, #34 docks variant C). Wave 1-2
(PR #29-#33): floating docks (D-156), aircraft ammo and rearm, dived-sub visuals, Left Behind income fix (D-157), AI ladder levers,
Expedition AI per tier, LLM commander CLI with `--swap` and an OpenAI fix (owner ran four API tests: reliable, no strength gain; D-160,
D-161), M8-02..M8-08 mission systems and campaign screens, M8-16 ending sequence (PR #35). Tier 5 diagnosis and fix (PR #36:
army before tech; CI test-host timeout raised). Expedition per tier judged on 20-minute games (D-162, M7-18). M8-09 tutorial,
Survey Convoy on schema 2, HUD timers and locale labels, M8-13 Archive unlocks (PR #37). Owner approved the template (D-163):
first missions D1/L1/E1, M8-17 API follow-ups (Player.Funds, wins on the elimination tick), missions pass player factions to the sim
(PR #39); acts 2-4 for all four factions and DRAFT endings (PR #40). 16 campaign missions + tutorial, all bot-tested.
**Commits:** PR #28-#40 (main 5d0a54b before this handoff).
**Helpers:** about 30 launches (Sonnet for missions, AI, balance, scripting; Haiku for Archive and data); fix rounds: Archive (×1),
Player.Funds contract (×1); one container restart mid-fan-out (Left Behind and Expedition helpers resumed with their context).
**Problems / notes:** GitHub Actions minutes ran out → repo made public (D-159); Windows test host timed out twice (VSTEST_CONNECTION_TIMEOUT
600); campaign tests that assumed unwritten missions broke as missions landed (now fixture-based); `next` ids had to match campaign files
(new test). M4-16 is still open (tier 5 vs tier 1 is 55 % decisive in Authority; tier 3 still beats tier 4; docs/balance/s12_tier5_diagnosis.md).
**User check:** USER_CHECKS.md "Tutorial and Survey Convoy rework", "First missions of the Directorate, Left Behind and Expedition",
"Full campaign, all four factions"; owner review list docs/missions/s12_owner_review.md.
**Next session should:** see HANDOFF (owner campaign review, M8-14 stills, M8-15 acceptance, M4-16).

## Session 13 · 2026-11-07 (owner review answers, M8-15 acceptance, still hook and pilot, balance table, tier ladder)
**Goal:** HANDOFF "Start here": owner review answers, bot-found balance table, M8-14 still pilot, M8-15 acceptance, M4-16. Owner answered the
briefing, then the run was unattended.
**Done:** owner review applied (D-164: Strand decides, all ten writer choices, atomic battery unlock kept, endings/briefings/radio lines
signed off). M8-14: briefing still hook (`still` key, 12 ids on act 2-4 openers, height capped at a third of the window) and a two-style
pilot (A game / B poster, contact sheet sent; Q-59). Balance table for the three bot-found issues, measured only (Q-60). M8-15: shared bot
walks, 16-mission play-through test, mid-mission save/load for every mission, 42-run tier table (all won; Q-62). M4-16: tier 4 beats
tier 3 again in both factions (D-165).
**Commits:** PR #42 (land/s13-w1, CI green, not merged) and PR #43 (integ-s13 with the ladder fix and this handoff).
**Helpers:** 5 packages (still hook, still pilot art, balance, acceptance, ladder); one container restart mid-wave (helpers resumed).
**Problems / notes:** the session's safety check refused merging PRs without review, so both PRs wait for the owner; the repo moved
(remote URL updated); LFS needed the repo added to the session; the owner's folder pull failed (no git-lfs on the bridge), so the owner pulls
on Windows; a lead squash on a stale base reverted earlier merges and was caught by `git diff --stat` before anything was pushed.
**User check:** USER_CHECKS.md "Session 13 · Campaign acceptance, briefing stills hook, tier ladder".
**Next session should:** see HANDOFF (merge PRs, Q-59..Q-62, still fan-out, mission tiers, M4-16 mop-up).


## Session 14 · 2026-11-07 (owner picks, balance numbers, 12 act-break stills, mission tiers, M11 UI overhaul)
**Goal:** HANDOFF "Start here" (merge PRs #42/#43, Q-59..Q-62, still fan-out, mission tiers, M4-16), then the owner's campaign feedback
turned into M11 (UI and input overhaul, built before M9 LAN, D-171).
**Done:** PRs #42/#43 merged at the start. Decisions D-166..D-173. Q-60 numbers (ash 20, Conscript 50 HP). Q-61 per-faction raid key.
M8-14: style C "mix" (D-169), Cycles kit v3, all 12 act-break stills. Q-62: nine missions tuned; objective targets in all 17 missions;
M8-15 table re-measured. M8-18: Wyoming Piper batch tool for voice lines, OGG voice playback. M11: owner feedback doc, adversarial UI/input
audit with screenshots, edge scroll, Controls page, full key rebinding, debug keys gated, Home/bookmarks, order rings, rally flag,
attack-move cursor, health-bar setting, power readout, no-power icon (D-170), minimap fit, calmer building animations, units 1.25x,
objective guidance (bar, marker, edge arrow, minimap ping, J/Tab/O, camera cue), bottom-centre selection card (D-172 B), polish pass.
M4-17 no-rebuild defeat rule (D-173). CI artifact retention 3/7 days. Owner's laptop ran 384 AI games (docs/balance/s14_laptop_baseline.md).
**Commits:** integ-s14 (many merges), PR #44 to main: Windows CI green, local full suite 3 254/3 254; the merge was refused by the session safety check (no review), so the owner merges it.
**Helpers:** about 20 packages (Sonnet for code and art, Haiku for small jobs); several were cut off while queued on the dotnet lock and
were finished by follow-up packages or the lead.
**Problems / notes:** the 2-CPU box made the dotnet lock the bottleneck (waits of 30-90 min); helpers that background a queued test and end
their turn report "unverified" - brief them to stay in the foreground. Helpers share /tmp/claude-0 and one overwrote another's script:
give each a private scratch dir. The mop-up AI did not help (shipped off) and D-173 barely changes the draws: Directorate draws are base
stalemates (the loser still has a shaft and factories), so the real fix is AI siege behaviour (Q-64). Bulk artifact deletion, force pushes
and installing a tool on the owner's machine were refused by the session's safety check; the owner has the artifact clean-up command.
**User check:** USER_CHECKS.md "Session 14".
**Next session should:** see HANDOFF.

## Session 15 · 2026-11-07/08 (play-test fixes, M11 batch 3, siege AI, laptop balance series, maps M12 waves 1-2, art pass and open-licence imports)
**Goal:** HANDOFF "Start here" (owner UI play-test, Q-64 siege, Q-65, M11 batch 3, M11-07/08, Q-66). The owner was present all session and added
maps (OpenRA map study) and art (OpenSAGE study, infantry, open-licence packs, Warzone/0 A.D./Kenney) along the way.
**Done:** play-test fixes (harvest/return orders, windowed edge scroll). M11 batch 3: selection toolkit, alert stack + pings + End, cursor per action,
placement ghost, cameo tooltips + shift-queue, production hold, one UI scale rule + text size. Q-66 auth_01..03 tiers. Laptop series (17 rows,
1 088 games, docs/balance/s15_laptop_series.md). Q-64 siege mode + stall/rescue fixes (draws down in most cells, Directorate v Authority not yet).
Q-65 Directorate tier 4-5 economy (5 v Authority 5: 23 -> 46 %) and Left Behind tier-3 early army cap (68 -> 53 % v Authority). Terrain look C,
M12 waves 1-2 (decals, land-linked and blocking props, map format 4, decoration pass, map report/render, old-save message). Map study of 15 OpenRA
maps (design 17) and art guidance from OpenSAGE (design 18). Look pilot (damage tiers, remains, dust, mood tint), all 18 infantry re-rendered,
imported FX/props with credits, Warzone importer. Decisions D-174..D-190.
**Commits:** PR #45-#49 merged to main (main b45630b before this handoff); the Left Behind cap and this handoff land in the next PR.
**Helpers:** about 30 packages (Sonnet for code, AI, art; one container restart, all work survived). Fix rounds: UI scale sidebar (x1), art-packs (x2).
**Problems / notes:** LFS uploads from the cloud are refused, so new sprites went through owner-run push packages (art_push_s15*.zip, bundle +
LFS objects + push_art.ps1); the first packs package missed intermediate LFS versions (collect every version in the range, not just the tip).
OpenGameArt and kenney.nl block automated reads; licences were checked from the packs' own files, GitHub copies (SPDX texts, Warzone COPYING)
and the owner's downloads. Two enum-count pins (M4/M7 contract tests) missed the new Hold command until the full suite. A Windows-only test
failure (replay file still open on delete) was caught by CI and fixed.
**User check:** USER_CHECKS.md "Session 15".
**Next session should:** see HANDOFF (Q-67 Directorate early game, M12 wave 3 zones and lanes with an income re-measure, art follow-ups).

## Session 16 · 2026-11-08/09 (Q-67 Directorate early tech, vehicle team colours, map layout 2 v5, PRs #51-#53)
**Goal:** Q-67 target band (D-191: Left Behind 3 v Directorate 3 at 50-65 % decisive, no rise in draws), the vehicle team-colour pass, and
map layout 2 (M12 waves 1-3). The owner was present all session; map and art pilots stopped for his look before any fan-out.
**Done:** Q-67: Directorate tiers 2-3 hold the Isotope Works and Rad Mortar until 18 units (D-194), tier 5 until 24 units (D-195); the owner's
64-game laptop run closed Directorate tuning (D-196). Team-colour pass: house paint on every facing of the flagged vehicles and turrets (D-192).
Map layout 2 (M12-07..M12-12): zone skeletons, per-seed variety, half-turn 2-player seeds (Medium and Large), 4-player geometry, sea, convoy
cells and landings in every biome, income trims (D-197); 2v2 teams default to 1+2 v 3+4 on layout 2 (D-193). `ai match`, `ai matrix` and
`ai timeline` take `--layout` and `--biome` (docs/balance/s16_layout2.md).
**Decisions:** D-191..D-197 (D-191 Q-67 band and run mode; D-192 vehicle team colours; D-193 2v2 default teams on layout 2; D-194 Q-67 Directorate
tiers 2-3; D-195 Directorate tier 5 ladder; D-196 Directorate tuning closed, art renders on the owner's PC; D-197 layout 2 status after v5).
**Not done / open:** Q-68 (Ash Plains fairness vs two different crossings) and Q-69 (layout 2 income lever) were open at session end; answered
at the start of session 17 as D-198 and D-199. Ash Plains Expedition stall (the AI places nothing on that skeleton; cause not found). Mountains
start skew for Directorate and Left Behind (57 % pooled larger share). Layout 2 stays off by default (`CurrentLayout = 1`): income and fairness
not yet within limits. The owner's PC re-render (branch art/pc-rerender-<date>, local only) and the owner's s15-series regression run came back after
the session; see docs/balance/s16_laptop_regression.md.
**Lessons:** render art on the owner's PC (D-196); the layout-2 income rate follows harvest distance, not field money; mirror-diagonal skeletons
favour start 1.
**PRs:** #51 (Q-67 hold, tier-5 hold, team-colour pass), #52 (map layout 2 v4, all biomes, off by default; 2v2 default teams), #53 (layout 2 v5:
coast for the Expedition, biome skeletons, half-turn 2p, income trims). All three merged to main.
**User check:** USER_CHECKS.md "Session 16".
**Note:** no wrap-up was run; this entry was written at the start of session 17 from the commits and decisions.

## Session 17 · 2026-11-09/10 (session 16 records, Expedition start units, map layout 2 v6, art baseline, layout 1 laptop baseline; PRs #54, #55)
**Goal:** close out session 16 (no wrap-up was run), fix the Ash Plains Expedition stall, build layout 2 v6 from the owner's Q-68 and Q-69 answers,
and resolve the PC re-render drift. The owner was present; the session spanned two days and two container restarts.
**Done:** session 16 log entry, user checks and laptop regression table (docs/balance/s16_laptop_regression.md). Expedition start units:
`SkirmishStart.SpawnUnits` places units the strict ring pass left over, out to ring 16 (6 new tests that fail on the old code); this fixes the
Ash Plains layout 2 stall (tests) and the same stall on Mountains layout 1 found by the baseline (checked by games, no test yet). Layout 2 v6: Ash Plains half-turn with the bridge +
causeway pair on both decks, main fields about 9 cells from the start with a harvest-distance band test, per-start harvest distance in `map report`,
Mountains starts proven exact images; layout 2 stays off by default. Laptop scripts `run_s17_layout1_base.ps1` and `run_s17_layout2.ps1`. Layout 1
baseline on the owner's laptop (16 rows, 64 games each, docs/balance/s17_layout1_baseline.md). Art: the re-render drift was stale sprites, not
scripts (four Left Behind rigs rendered before the shared pad colours changed; `auth_turret` pad-edge rounding); the owner pushed his re-render and
it is the baseline (PR #54).
**Decisions:** D-198 Ash Plains half-turn (Q-68); D-199 fields further from the refinery spot (Q-69); D-200 art baseline = the owner's PC re-render,
dark rig pad; D-201 income test counts the 10-minute point over live games only.
**Not done / open:** the owner's 64-game layout 2 v6 run (script handed over, not yet run); Q-70 (income lever: on 16 sides per biome v6 is within
10 % at 3 minutes, +13 % rust_belt and +28 % glass_coast at 5 minutes); layout 2 default decision; Mountains start skew (not the map); Glass Coast
layout 1 Expedition 55 v 5 by start and the `ai timeline` sea gap (M12-12b). Art follow-ups and the Editor props tool were not started.
**Lessons:** HANDOFF "Session 17 lessons".
**PRs:** #54 (art baseline), #55 (Expedition start units, layout 2 v6, session 16 records, baseline docs), then the handoff PR. Windows CI green on #54 and #55.
**User check:** USER_CHECKS.md "Session 17".

## Session 18 · 2026-11-10/11 (adversarial audit, clear-bug fixes, Field Manual pilot)
**Goal:** owner brief: deep code audit (bugs, issues, optimisation), adversarial UX/UI review, faction units/buildings/upgrades audit,
QoL research from other RTS games, then a 1990s-style game booklet. Three rounds of questions first; owner present throughout.
**Done:** wave 1, 18 read-only reviewers (sim x3, AI/LLM, data/mapgen/tools, scripting/missions, render/audio, screens/saves, in-game UI,
tests/CI/repo, three faction audits incl. a computed rules resolver, text/onboarding, live play of menus and matches, two QoL research
passes). Wave 2, six helpers: verification tests on the real data for most sim/faction/AI findings (Audit_ tests pin today's behaviour,
mostly with skipped twins; numbers measured by duels), fixes for about 45 clear non-sim bugs, duels and matches, a start-skew experiment, and the laptop series
`tools/measure/run_s18_audit.ps1`. Field Manual pilot (9 half-letter pages) with generator scripts; hero render mode and laptop script.
Report and decision table: docs/reviews/2026-11-11_s18_audit/README.md.
**Decisions:** D-202..D-206 (audit rules; dying actors in scripts with exp_04 balance kept; mission replays watchable only; all decision-table
recommendations taken, numbers applied now, QoL list; Field Manual).
**Biggest findings:** Expedition broken on 80-98 % of Mountains layout 1 maps; Expedition with no building never defeated; tender spawn favours
the north-west start (Glass Coast skew cause, measured); garrisoned soldiers walk out invisible; 20 units attacking a building stall all pathing
for 22.6 s; unplaceable ready structures block a lane for the match (UI soft-lock fixed, sim cancel pending); Atomic Battery never fires;
campaign tech lists leave out core units.
**Helpers:** 25 packages (Fable, Opus, Sonnet); several cut off by the 5-hour usage limit and resumed with SendMessage; helpers cannot write
report .md files, so the lead saved every hand-back from the transcripts.
**Problems / notes:** the baseline full-suite run on untouched main hit the 1-hour background limit on the loaded box; the full suite ran
once on integ-s18 instead: 4 110 tests, 4 070 passed, 40 skipped, 0 failed.
**Next session should:** see HANDOFF (M13 batch, owner's laptop series and render pilot, then M14).

## Session 19 · 2026-11-11/12 (M13 audit fix batch, Field Manual renders, README)
**Goal:** build the session 18 audit fixes (M13, D-205) in waves A, B and C, unattended; owner at work, questions by phone.
**Done:** M13-01..10, 12, 14, 15 done; M13-11 and M13-13 mostly (open items listed in ROADMAP); goldens/baselines re-pinned per batch.
Wave A: Expedition edge sea on Mountains L1, founder counts as a base, tenders spawn nearest the dock, carried units ignore orders and
selection, path stall (retarget, 4x cap, group heuristic, D-209) plus a harvester head-on deadlock and goal-held waiting fix, ready-structure
cancel with refund + AI cancel, StoreFull, Atomic Battery range 0, campaign allow-lists, LB lanes pause while packed. Wave B: mission script
fixes (MIS-06..20, owner picks), menus/window (confirms, focus pause, borderless), in-match UI (autosave, F5/F9, control groups in saves,
two-click Sell, edge scroll), splash/subs/stealth, landing craft/rigs/morph/harvester/kill value/Kite, ashfall hazard + attack ground +
power checks, naming pass and honest tooltips, numbers pass (D-208), start-side tie-breaks. Wave C: game speed, idle buttons and alerts,
cameo hotkeys, repeat production, range rings, strong/weak tooltips, stances, shift waypoints, handicap and starting conditions.
Field Manual: render fix (LB structures), all 124 hero renders approved and on main, pilot PDF in docs/field_manual. README rewritten
spoiler-free in the Gnomestead shape with the booklet link. Laptop: s18audit "before" series read; s17l2 read (Q-70).
**Decisions:** D-207..D-211 (owner picks, numbers, path cap, renders, ashfall vs campaign: detour + step-off, missions run with ash off
until the retune M13-17).
**Helpers:** about 25 packages (Sonnet; Opus for path and the campaign bisect); several fix rounds; all reports kept in the session.
**Problems / notes:** the 2-CPU box with 6-9 helpers queued every test run behind one lock (10-15 min each); local batches skipped the slow
Scripting project, so Windows CI found the campaign regressions (ashfall, path) late. lb_03 and exp_04 tier 5 are known skipped shifts until M13-17.
**Next session should:** see HANDOFF (campaign retune with ash on, after-series, follow-ups, then M14).

## Session 19p · 2026-11-11/12 (parallel to session 19: M9 + M10 design, M14-06 art scripts, M9 + M10 code overnight)
**Goal:** owner asked for the M9 LAN design round, then the M10 round, the 26 missing art scripts, a music pipeline, and finally M9 + the
code-only M10 built overnight and landed after session 19.
**Done:** design 20 (M9, D-213) and design 21 (M10, D-214), PRs #64/#65 merged; D-212 confirmations; M14-06 scripts for all 26 ids (pilot
approved, D-215, draft PR #67, laptop render script); ACE-Step 1.5 set up on the owner's CPU-only laptop (UHD 620; ~13 min of compute per
minute of music) with an overnight batch of 20 tracks (tools/audio/ace_step); overnight build (D-216): wave 1 = src/Net (codec, UDP with
reliability, discovery, lockstep core, loopback, soak) + every code-only M10 feature, PR #69 merged; wave 2 = lobby + browser + handshake +
map transfer, in-game LAN (overlay, chat, pause, drop to AI, desync reports + resync, continue vs AI, LAN replays), UDP soak, and 8 fixes from
an independent review; landed as PR #71 (Windows CI green). Both waves are on main; restore branches restore/pre-m9m10-land and
restore/pre-m9m10-w2. Music: 19 of 20 tracks (take 1) done by morning, credits rendering.
**Helpers:** Sonnet for art (6 batches) and most packages, Opus for the lockstep core, in-game LAN, the review and the fixes, Haiku for music states.
**Problems / notes:** the ACE-Step batch first failed on a UTF-8 BOM in the job files, then on an emoji print under cp1252, then on ACE-Step's
600 s generation timeout (raised with ACESTEP_GENERATION_TIMEOUT). A build started while a merge was still writing files reported missing
types: never build until a merge has finished. The lan-soak repeat test failed on a fresh Windows runner (first-run "wrote <map>" note).
**Next session should:** see HANDOFF "Parallel session additions".

## Session 20 · 2026-11-12 (M13 follow-ups; campaign retune baseline, D-217, D-218)
**Goal:** campaign retune with ash on (M13-17), the M13-11/13/18 follow-ups, then M14 if time; unattended after the go-ahead. Mid-session the
owner moved the campaign retune itself to the next session and asked for a wrap-up.
**Done:** wave 1 (four Sonnet helpers): SP-03 big groups through a one-cell gap all arrive (QueueSlowdown); SIMDET-03 path leak closed
(PathService.ReleaseMember); SP-04 harvesters skip an unreachable field (economy part stays v4 unless a skip is active, no hash moved); item 19
melee acquire on attack-move and guard; AI placement lane outlet toward the map centre; ClearBuildArea removed. LB Still Rigs measured (14-18,
all used; a cap of 8 was tried and reverted). LB yard dock livelock not reproduced in the open; the dead-end corridor case is pinned (Q-76).
Tools test isolation: AiMatchLayoutTests joined the ToolsConsole collection (it printed into the M9 LAN soak capture on Windows CI).
Campaign: ash-on walks run for all 45 mission-tiers and the rest of Scripting.Tests; diagnosis showed the fixed-seed walks are seed coin-flips;
12-seed win-rate baseline with ash on in docs/balance/s20_campaign_seed_baseline.md (5 mission-tiers below the proposed targets, Q-75).
exp_04 tier 5's stall was an ash-off artefact (wins 5/12 with ash on). Not done: the retune itself, the after-series (owner's PC not linked), M14.
**Decisions:** D-217 (owner answers Q-71 (a), Q-72 keep; committed as "D-212" and renumbered at the merge with the parallel M9/M10 session),
D-218 (the follow-up fixes and the 12-seed measure).
**Helpers:** 4 Sonnet packages (path, harvest, melee, ai), two sent back once (economy part version, supply cap revert).
**Problems / notes:** a parallel session landed M9/M10 (PRs #69 and wave 2) while this one ran: main was merged into integ-s20 twice, and its
D-212..D-216 and Q-73/Q-74 clashed with ours (renumbered here). The single ash-on Scripting run plus the sweeps held the build lock for hours
on the 2-CPU box. Diagnostics live only on branch scratch/s20-ash-diag (local ash switch, trace, sweep probe; never merge).
**Next session should:** see HANDOFF (campaign retune to the Q-75 targets with ash on, after-series, then M14).

## Session 21 · 2026-11-12 (campaign retune with ash on, sight-range engagement, M14-06 art, after-series)
**Goal:** owner: start with the campaign retune (M13-17); accept every recommendation. A parallel session 20 had already done the M13
follow-ups and the 12-seed baseline overnight, so this session built on PR #70 and its handoff.
**Done:** campaign missions run with ash on (CampaignRules removed). Owner targets (Q-75): tier 1 >= 10, tier 3 >= 8, tier 5 >= 3 wins of 12.
Pilot auth_01 t3 found units only acquire inside their own weapon range (a raider parked just outside it won); the owner then chose a sim rule:
the default stance engages hostile units in sight and returns to its post (D-219). Re-swept all 45 mission-tiers; retunes of auth_01, auth_03,
auth_04, dir_04, lb_03, exp_03 (D-222, docs/balance/s21_campaign_retune.md). The owner's laptop sweep confirmed 45/45 on target, seed for seed
identical to the cloud. Tier-5 fixed-seed walks only need a clean run (D-221). Dev saves/replays are disposable (D-220). M14-06: the owner's 26
laptop renders landed, no rules id left without art. Tools: SeedSweepTests (kept probe), run_s21_campaign_sweep.ps1, run_s19_after.ps1
-OutName/-Only, run_s21_ab.ps1. After-series on the s21 code read (docs/balance/s21_after_series.md, Q-77). Deleted 107 old Actions artifacts
(owner). PR #74 merged by the lead on the owner's word (also landed #70 and #67).
**Decisions:** D-219..D-222.
**Helpers:** 9 Sonnet packages (two retune rounds); one handed back early on a busy build lock and was resumed.
**Problems / notes:** helpers' tier-5 picks overshot or cut visible timers (auth_03 tide 9000 -> 2780 rejected); several missions are
all-or-nothing for the bot (auth_04, dir_04); lb_01's idle player no longer loses (D-219). Sweeps on the 2-CPU box took 1-2 h per pass;
the laptop did all 45 in 21 min.
**Next session should:** see HANDOFF (Q-77 balance round starting from the owner's A/B, then M14).

## Session 22 · 2026-11-12 (Q-77 balance round, mop-up AI, Q-76 dock lanes, radio lines, audio pipeline, wall art)
**Goal:** owner: A/B on the laptop first; meanwhile mop-up AI fix, missing radio lines, Q-76; then audio for the laptop and the balance round.
**Done:** A/B (balance_runs\s21ab_nod219) ruled out D-219 for the Authority's slide. Diagnosis (docs/balance/s22_balance_options.md): Expedition
shipments, Rocket Truck splash, two mirror-map handedness bugs; owner took all picks (D-223) incl. 9 M13-13 data items; SkirmishStart.KitFlip and
Simulation.OrientedOffset follow mirror symmetry. Mop-up AI back on in skirmish (MopupPlan, D-224). Dead-end dock lanes (D-225). Radio lines on
every unannounced and announced wave (M13-21, 22 new radio lines incl. the exp_04 march warning, plus 6 ticker texts). Audio (D-226): music export (20 tracks, take 1, in LFS), Kokoro
voices (164 slots, 11 leaders, owner auditioned), Stable Audio Open SFX generator (80 jobs) for the laptop, sound keys by faction/class/weapon,
biome ambience loops, audio WAVs and music OGG through Git LFS. Wall/gate heroes turned -35 deg with half sky light and models detail-passed
(D-227, laptop renders). Directorate lore draft approved; Q-78 confirmed (D-228). Hero yaw support in tools/booklet.
**Decisions:** D-223..D-228.
**Helpers:** 11 Sonnet packages (mopup, radio x2, dock, baldiag, balance, wallart x2, audio, sfx, sfxcode).
**Problems / notes:** add_repo was refused until the owner asked for push access; cloud LFS uploads are still refused (the owner pushed the
LFS audio commits with a bundle package; the file transfer re-encoded the WAVs, so the LFS objects were rebuilt from his clone's own files).
The owner pasted a Hugging Face token into chat; not stored anywhere, he was asked to rotate it. Windows had no Python 3.11 (setup now falls
back to uv/winget); SFX setup missed torchsde (fixed). Helper cloud smoke (16 games/cell, figures from the helper report, not in the repo) after the picks: Auth v Exp Rust Belt 7-8, Glass Coast 8-8,
Auth v Dir 8-6; LB mirror income ratio 0.78 before the OrientedOffset fix, 0.95 in its trial run.
**Next session should:** see HANDOFF (read the laptop series s22after / s22mopup / campaign sweep, then SFX picks, PR to main).

## Session 23 · 2026-11-13 (s22 series read, Rocket Truck splash, Left Behind cap, lore, nightly CI, mop-up, draws, Grapeshot, tier 5, Directorate)
**Goal:** owner: read the s22 laptop runs and fix what they show; then (round 4) answer Q-79..Q-83 and act on them while the laptop re-ran s23after.
**Done:** rounds 1-3 (PRs #77-#79 on main): Rocket Truck splash back to 1 (D-229), `ai match --ledger`, Left Behind tier-3 cap until 4800 (D-230),
Left Behind and Expedition lore approved (D-231), rolling nightly pre-release (D-232), mop-up trigger loosened (D-233). Round 4 (PR #80,
land/s23-r4): owner answers (D-234); draws diagnosed as mined-out maps (`ai match --econ 1`, docs/balance/s23_draws.md) and four AI endgame fixes
(D-235; cloud draws 12/56 -> 8/56); Expedition tier-2 hover anti-infantry unit Grapeshot (exp_canister_skiff: data, AI use vs infantry-heavy
enemies, Glide Tank upgrades, archive entry; D-236/D-237) and its art pilot (approved, waiting for the owner's LFS push); campaign tier 5 raised
in six missions to 4-9/12 (D-238); tut_01 instructor voice slots for the Kokoro audition (M10-24); s23after read: Directorate too strong after
D-229, diagnosis and probes (docs/balance/s23_directorate.md), Rocket Truck cost 950 (D-239).
**Decisions:** D-229..D-239.
**Helpers:** round 4: 8 packages (draws, endgame, skiff, art pilot, two tier-5, tutorial voice, Directorate diagnosis); Sonnet except the voice (Haiku).
**Problems / notes:** add_repo failed for the first hours (no gh/LFS/push); a server restart stopped three helpers mid-run (resumed; orphaned test
processes killed); two tier-5 helpers had not committed; PNG LFS objects copied to the owner's PC were re-encoded (shipped in a zip instead);
lb_04 and exp_02 tier 5 are all-or-nothing for the bot and stay 12/12 (owner).
**Next session should:** see HANDOFF (PR #80, laptop campaign sweep and s23d series, Grapeshot art merge, next balance round).

## Session 24 · 2026-11-13/14 (s23d read, Grapeshot 11, editor props/decals/stamps, commander orders, UI skin, portraits, deaths, art pilots, SFX review)
**Goal:** owner: merge PR #80 and the Grapeshot art, approve the field note, read the laptop runs, then work on everything not waiting on balance
(editor props and stamps, art pipeline items rendered on the laptop, commander directives, draws) while the laptop ran.
**Done:** PR #80 merged (CI flake re-run), PR #81 (Grapeshot art, field note approved, Q-73 deferred to play, D-240; CanPlace timing test made
robust). Campaign sweep: all 45 mission-tiers on target. s23d read (docs/balance/s23d_read.md): Rocket Truck 950 worked; Grapeshot overshot ->
damage 11 (D-244). Round 2 (PR #82): editor Props tool + decal brush (M12-06b), stamp library + generator pass (off) + editor Stamp tool (M12-13),
commander orders all four ideas (D-241: CommanderOrder command and state part, LLM side, random control, AI military and economy orders, counter
mixes), UI skin loader (M10-15), portraits in the card (M10-16), death animations by cause (M10-14b; death fx carries the warhead, not hashed),
`ai match` adjudication column (D-242), EconomyRescue production-stall fix (M13-23). Art scripts for the laptop (D-243): depth pass, Authority skin,
portraits, death frames; two laptop pilot rounds, all approved (D-245). SFX review of the laptop run: 62/80 sounds done, 15 drone-only; anti-drone
prompts and a catch-up script.
**Decisions:** D-240..D-245.
**Helpers:** 13 packages (Sonnet; Haiku for the LLM side and the adjudication column); several resumed for fix rounds; one server restart (resumed).
**Problems / notes:** the owner switched branches during the first laptop art render (files changed mid-run: rerun). Commander orders' new state part
moved every pinned hash (re-pinned, D-220). Endgame launch and lost-factory rebuild were measured and dropped. Placeholder skin files kept out of data/.
One helper made a stray read-only device-bridge call (no effect).
**Next session should:** see HANDOFF (read s24after and the SFX run; install approved art from the laptop; next balance round).

## Session 25 · 2026-11-14 (s24after read, balance round, AI seed fix, laptop art and sound picks, tutorial voice)
**Goal:** owner: merge the s24 PRs, read the laptop runs, fix Glass Coast and the Left Behind ("just fix it and test"), give the art scripts for the
laptop, accept the recommended sounds.
**Done:** PRs #82/#83 merged; push access added. s24after read: Grapeshot 11 barely moved Expedition; Glass Coast was the Expedition problem.
Laptop run script (run_s25_laptop.ps1, render_s25_depth_all.ps1, PR #84): sound picks, Authority skin, portraits for every unit, death frames
(PR #85, with the owner's tutorial instructor voice am_adam), depth pass running overnight. Balance (docs/balance/s25_balance.md): shipment value
1200 (D-246), Left Behind cap until 3600 (D-247), late all-in (D-248), Authority refinery 1700 (D-250); more ore on Glass Coast tried and dropped.
The Left Behind "slot bias" was correlated AI random streams by game-seed parity: AiRandom per-slot seed mixed (D-249). Laptop summary
adjudication columns (M13-30). die_ship left out (over the size cap); --pick trims long one-shots (D-251).
**Decisions:** D-246..D-251.
**Helpers:** 5 Sonnet packages (glass, lb, draw, glass2 probe, authglass); one server restart (all resumed).
**Problems / notes:** PR #85 failed CI on die_ship's size and a test pinning pre-generated sound resolution (fixed in the cloud). The 4500 cap result
did not survive the seed change (16-seed noise). Depth pass is ~20 h, not 3-6 h. The owner's voice commit needed a second try (staged, not committed).
**Next session should:** see HANDOFF (laptop campaign sweep and s25after series, depth art PR, SFX catch-up, UI skins).

## Session 26 · 2026-11-14/15 (resume, depth pass restart, Pi cluster built for CPU work)
**Goal:** owner: resume, decide CPU-cluster vs GPU offload for slow work, keep the art going overnight, then build his Pi k3s cluster.
**Done:** briefing from origin/main (owner's folder was one session behind). The stalled depth pass (laptop slept) restarted with
`run_s25_laptop.ps1 -Skip sfx,skin,portraits`; it finished and pushed art/s25 (PR #88). Pi cluster (pwnzor11/k3s-cluster-code):
reflash, 7 of 8 nodes up, k3s + Longhorn + MetalLB + Portainer + Argo CD, owner handed it to Claude for all projects; batch-job
base and the project-agnostic `pi-cluster` skill (saved by the owner). k3s Indexed-Job scripts for the s19-style AI series written
and smoke-tested pattern (not yet run on RTS rows).
**Decisions:** none for RTS_2027 (cluster decisions live in the k3s repo, D-015..D-023).
**Helpers:** none.
**Problems / notes:** bpy has no Linux-arm64 wheel, so Blender renders cannot use the cluster. The router keeps managing IPs.
**Next session should:** see HANDOFF (merge PR #88, s25after on the cluster, campaign sweep, SFX, UI skins).

## Session 27 · 2026-11-15 (cluster offload, faction UI skins, balance round)
**Goal:** owner: resume, offload what can go to the Pi cluster, laptop script for the rest, then the cloud work; later a full balance round.
**Done:** s25after series (17 rows x 64 games, ~65 min) and the campaign sweep (45 x 12, ~25 min, all on target) ran on the Pi k3s cluster;
arm64 results identical to x64. Laptop: SFX catch-up command handed over (`run_s24_sfx.ps1 -From 2`, after `git checkout main; git pull`).
Faction UI skins: three Sonnet pilots (dir/lb/exp_skin.py), owner approved, 128-sample renders made on the cluster with Debian Blender 4.3,
installed (PR #90, D-252); "Interface skin" settings line. Balance round (cluster, 64 games per row): cause = Expedition Skimmers dying
(~12 per game v Directorate rust); variants VA/VB/VD/VE/VF/VG/VH measured; owner chose VE: Skimmer 360 hp + shipments 1100 (D-254, PR #91),
nine-row distance 109 -> 87; campaign re-swept after it, all 45 on target. Cluster (k3s-cluster-code): dev tools for jobs (audio, image,
Blender, Piper, git), Argo CD wired to the repo with Headlamp at .104, grumpy rejoined (7 workers), pi-cluster skill updated (owner saved it).
**Decisions:** D-252, D-253, D-254.
**Helpers:** 3 Sonnet (skin pilots), each about 10 min; no fix rounds.
**Problems / notes:** Windows CI Net.Tests UDP timing flake once (rerun passed). `harass_min_army` is inert at tier 3. Busy Pis made MetalLB
pods restart (CPU reservation for system pods still to do in the cluster repo).
**Next session should:** see HANDOFF (Directorate v Expedition traces, remaining rows, SFX picks, cluster art passes).

## Session 28 · 2026-11-15/16 (balance round on the cluster, stamps switch, SFX picks)
**Goal:** owner: resume; "just do the balance and land the fixes", leave the mirror bias for later, run what can go on the cluster, take the rest.
**Done:** Balance (docs/balance/s28_balance.md): traces of Directorate v Expedition rust, helper s28-auth traced the Authority rows; 15 data variants
screened on the Pi cluster (64 games per row), then main and the best three on 128 games: none beats main (row distance main 87, best 88), so no
balance change landed (D-255) and 128 games per row is now the bar. Main at 128 games: Authority v Directorate 44 %, Directorate v Expedition 70 %,
Authority v Left Behind 70 %, Expedition v Left Behind glass 67 %. M12-13b: "Map features: Off / Stamps" lobby switch (Skirmish Setup and LAN
host lobby; save header version 9). SFX: screened the catch-up run, owner pushed the 16 picks (PR #92, D-256); all 80 jobs have a sound.
Cluster series scripts kept in tools/measure/cluster/.
**Decisions:** D-255, D-256.
**Helpers:** 2 Sonnet (s28-auth diagnosis ~90 min, s28-stamps ~50 min); no fix rounds.
**Problems / notes:** one cloud restart (nothing lost). A series job whose pods waited on a slow build failed its first pods (30-min wait loop);
resubmitted. A Scripting.Tests build script that `rm -rf`s the source tree must never run while a series uses that tree (caught and stopped).
M5-13 needs an LLM API key (not available in the cloud). No art pass: the portrait and death-frame fan-outs are already done.
**Next session should:** see HANDOFF (src-level AI levers for the Authority, Directorate v Expedition rust, Expedition v Left Behind glass).

## Session 29 · 2026-11-16 (prop art, stamped data maps, AI balance levers, M5-13 control)
**Goal:** owner: resume; answers: landing rule for AI balance changes, M5-13 random control now, attach the repo with push access, Claude picks
the props (D-257). Then "go".
**Done:** PR #95 merged: M12-15/M10-07 Blender prop atlas (GlassCrest, IceSlab, WreckHulk, BrokenPylon; 3 variants x 4 theaters; D-258, three
lead review rounds); M12-14 data maps rebuilt from stamp plans (`map stamp`, D-259; rustbelt_m2 kept light, Q-85); per-faction AI keys, all unset
(army_before_tech, army_before_adapt, adapt_cash, adapt_max_production, tier2_gate_tick, adapt_build, siege_commit_ratio, aa_needs_air); M5-13
random-directive control on 128 games (21 % v the plain baseline 53 %, D-260). Balance: 16 variants screened on the cluster, none meets the landing
rule, no change (D-261, docs/balance/s29_balance.md). Full local suite 5018 passed / 5 skipped / 0 failed; Windows CI green.
**Decisions:** D-257..D-261. **Questions:** Q-85 (rustbelt_m2 showcase).
**Helpers:** 4 Sonnet (s29-auth ~100 min, s29-rust ~115 min, s29-maps ~150 min, s29-props ~70 min over 3 rounds); no Haiku packages (all four
were judgement-heavy). One fix round each for props (2) and none for the others.
**Problems / notes:** a variant script wrote the Expedition keys into the comment block (5 branches failed to load; rebuilt). Build pods with 3-CPU
requests stayed Pending behind a full 1-CPU series for 30+ min (lower the series' parallelism first). LFS upload from the cloud WORKED this session
(push access attached). The auto-mode check went without a verdict a few times; waiting and retrying worked.
**Next session should:** see HANDOFF (Expedition strength pass with aa_needs_air, Expedition retreat floor key, Mother Rig mop-up, M5-13 model run).

## Session 30 · 2026-11-16 (rustbelt_m2 full dressing, Expedition strength pass on the cluster)
**Goal:** owner: resume; answers: attach the repo with push access, Q-85 (b), skip M5-13; then "go".
**Done:** PR #97 merged: rustbelt_m2 full showcase dressing with tier-5 retunes of auth_01 (raid 1 5 -> 4) and lb_01 (second relief 4 -> 3), all six
missions on the map meet D-222 (D-262); new unset AI keys `aa_cap_before_air`, `retreat_floor_pct`, `mopup_hunt`. Balance: three cluster screens,
16 variants x 64 games per touched row; none meets D-257, no change (D-263, docs/balance/s30_balance.md).
**Decisions:** D-262, D-263. **Questions:** Q-85 answered.
**Helpers:** 2 Sonnet (s30-rust2 ~85 min, s30-mopup ~120 min); no fix rounds.
**Problems / notes:** the soft anti-air mode (one Sparker) was as strong as none, so it was replaced by a cap key before landing. The mop-up hunt helps
little: most glass draws are an Expedition collapse or a self-repairing Mother Rig, not a search failure.
**Next session should:** see HANDOFF (Directorate-side or siege levers for Directorate v Expedition; M5-13 when a key is set).


## Session 31 · 2026-11-16/17 (destructible props, two maps dressed, editor sprites, rad burst, first balance change since s27)
**Goal:** owner: resume; Headlamp token location; answers: balance and maps both, landing rule 5 points (D-264), offload to the cluster, wire
exp_rad_burst; map work = dress glass_coast_e1 and ash_reckoning, editor sprites, M12-16 destructible props (tiered, Rough, pathing only, everywhere).
**Done:** exp_rad_burst on radiation blasts (detonation fx carry the warhead). M12-16 destructible props + M12-16b repaint (helpers s31-destruct,
s31-redraw). Editor sprites (s31-editor). glass_coast_e1 and ash_reckoning full dressing (s31-glass, s31-ash; no retune). Balance: 10 variants
screened on the cluster, d4 (Directorate tier-3 attack_ratio_pct 140) passed on 128 games on old and new rules, lands (D-265). Campaign sweep 45/45
on the cluster, before and after D-265. Windows CI on PR #99.
**Decisions:** D-264, D-265.
**Helpers:** 3 Sonnet (destruct ~110 min, glass ~70 min, ash ~100 min), 2 Haiku (editor ~13 min, redraw ~9 min); no fix rounds. One lead test fix
(faction tier override in a test rig).
**Problems / notes:** laptop two sessions behind main (replanned after the clone); three server restarts (helpers resumed); 3-CPU build pods
starved behind a series (resubmitted at 1 CPU); the safety check refused deleting the old failed cluster job s29s.
**Next session should:** see HANDOFF.

## Session 32 · 2026-11-17 (cluster skill pass, Sparker cap, Left Behind screens, start-corner rally fix, Field Manual draft)
**Goal:** owner: resume; cluster skill pass (the s31 add/subtract list); then the balance plan; Left Behind levers one by one ("if not, live with
Auth v LB ~66-70 %"); start-corner bias; finish the game manual (accents: owner picks; review: one full draft PDF).
**Done:** s31s3 read; cluster: kjob prune/--keep-days/--quicksync/800m packing fix, Intel GPU plugin, setup-tools blender5/bpy/video/build/
pydata/node, measured speeds, pi-cluster skill rewritten (owner saved it), k3s-cluster-code docs (OPERATIONS.md, session 5+6 log). Balance:
k10 Sparker cap on top of D-265 lands (D-266, PR #101); Left Behind relocation, harvester target and harvester shepherd screened and rejected
(D-267, D-268, D-269; PRs #102, #103, #106). Start-corner bias: `Tools ai mirror` probe; AI rally bug fixed (D-270, PR #105). Field Manual:
full-build framework tools/booklet/full + six helper parts; 144-page draft and quick-reference card sent for review (branch integ-s32m, Q-86).
**Decisions:** D-266, D-267, D-268, D-269, D-270.
**Helpers:** 6 for the manual (5 Sonnet, 1 Haiku), 3-9 min each, no fix rounds; built-in worktree isolation was refused, so the lead made the
worktrees under /home/claude/wt.
**Problems / notes:** a series' trace pods took huntsman and starved the build they waited on (deadlock; resubmitted after the build); two
device_commit_files raced a parallel edit (resubmitted); the start-cell rounding change broke an AI test and moved Dir v Exp 6 points (dropped).
**Next session should:** see HANDOFF.

## Session 33 · 2026-11-17/18 (Field Manual approved and given a look pass; M10 audit; renders on the cluster)
**Goal:** owner: resume; Field Manual review (Q-86: love the draft, 144 pages, keep spoilers, accept design 13/14); "all the M10 items" on the
cluster; then "no pink", "the smoke looks terrible", "sprites look low poly"; branch clean-up commands; "full send"; wrap up.
**Done:** Q-86 answered (D-271). M10 audit: M10-08, M10-10, M10-11, M10-24 and the building-depth item were already done (ticked); M10-06
Warzone tracks piloted on auth_howitzer and dir_mole and dropped (D-272; helper tools/art/wz/wz_tracks.py kept). Manual look pass (D-273):
booklet-only colour grade (tools/booklet/full/grade.py), volumetric smoke in the 10 smoke stills (still_kit smoke_volume / cloud_volume),
hero polish + detail step in tools/booklet/render_heroes.py, booklet accents Expedition orange #D0702A and Left Behind teal #3F7C7A, smooth
picture scaling in the field guide (was `image-rendering: pixelated`). Cluster: 151 hero renders (1200 px, 96 spp, bpy 5.3 + OIDN) on huntsman
and the new x86 node prince (job re-split from another chat), 10 stills on huntsman/prince. Manual rebuilt: 144 pages + card, 38.6 MB.
Branch clean-up script for the owner (119 branches deleted on GitHub). pi-cluster skill change proposed: use the Pis too (owner rule).
**Decisions:** D-271, D-272, D-273. **Questions:** Q-86 answered.
**Helpers:** 3 Sonnet (s33-smoke ~80 min, s33-hero ~25 min in two rounds, s33-wz ~14 min); no fix rounds.
**Problems / notes:** the Directorate stills write to scratch/stills (not data/images/stills), so the first cluster run lost them (rerun);
a 5-CPU pod cannot schedule beside a running 5-CPU pod (the second still waited 35 min until resubmitted at 900m on prince); fetching 155 MB from
the cluster through the device bridge ran at ~150 KB/s (kjob fetch timed out; 1 MB split parts over 6 sftp threads, ~20 min); the Pis were
left idle for the hero renders (no OIDN, ~2 h per hero at 3 CPUs) and the owner then set the rule to use them anyway.
**Next session should:** see HANDOFF.


## Session 34 · 2026-11-18 (session 33 landed, M10-06b closed, README refreshed, laptop folder tidied)
**Goal:** resume, land session 33, clean up branches and the owner's folder, kitbash pilot (M10-06b).
**Done:** PR #109 (session 33) merged after green CI; #108 was already closed. 126 leftovers (1.3 GB: t1/t1b/t3/t3b runs, commander runs, art
push packs, scratch_s19/s33) moved to `_to_delete/` in the owner's folder; branch-delete commands handed over. M10-06b pilot on auth_bulwark:
B = Warzone hyper-velocity cannon (gnhvcan) for our sleeve/barrel/brake, C = B + Warzone MG (gnmmg1) on the cupola; sheet sent; owner closed
M10-06b (D-274, PR #110); candidates on wp/s34-kitbash. README refreshed (PR #111): status table as of session 34, known gaps, full Field Manual
and quick-reference links, still-to-come list. Play commands given to the owner.
**Decisions:** D-274. **Questions:** none new.
**Helpers:** none (lead-only small session).
**Problems / notes:** the pilot render overwrote the live auth_bulwark sheets (restored before any commit); the first PR checks needed push access.
**Next session should:** see HANDOFF.


## Session 35 · 2026-11-19 (M10-25: unit sheets at 80 px per cell, drawn 1:1)
**Goal:** owner asked whether the bigger cluster (new nodes queen and the TrueNAS box, Pis at 2.0 GHz) could raise sprite quality.
**Done:** measured on auth_scraper (cluster renders, before/after sheets sent): 128 v 24 Cycles samples changed 3 % of pixels as isolated
palette flips (no visible gain); a 96 px cell adds detail but needs 1.5x larger units or a zoom/UI rework (set aside); units are drawn at
x1.25 (D-172) with point sampling, which doubles every fourth pixel row and column. Owner: "just do the full batch, send it" (D-275).
Renderer: optional manifest key `px_per_cell`, `SpriteManifest.ArtScale` applied wherever unit-sheet pixels become world pixels;
ArtScaleTests. Pipeline: `common.UNIT_PX = 80`, build_vehicle.py / build_infantry.py / `pixelize.py unit` (tank) at 80 px, `--px-cell 64`
reproduces the old sheets. All 82 vehicle and 22 infantry sheets re-rendered on the cluster (77 jobs from one shared list in ~45 min:
44 on the Pis with Debian Blender 4.3, 33 on huntsman/prince/queen with bpy 5.3) and checked against the 64 px sheets (states, origin
x1.25, pivots, painted area x1.45-1.65, centroid within 2.7 world px). Whole test suite on the cluster (sdk:10.0 image): green apart from the
new data test before the sheets landed.
**Decisions:** D-275. **Questions:** none new.
**Helpers:** none (lead-only; renders and tests on the cluster).
**Problems / notes:** setup-tools.sh sets its own `ARCH` (dpkg name), so a job script must not use that name for `uname -m`; a deleted pod
left `/work/cache/apt/.lockdir` behind (removed by hand; the lock breaks itself after 20 min); kjob gives each job its own `$OUT`, so two
jobs sharing a claim list set `OUT` themselves. The cluster test kit is `claude/examples/rts-test.sh` in the owner's k3s-cluster folder.
**Next session should:** see HANDOFF.

## Session 35b · 2026-11-19 (compute upgrades: 32/16 facings, determinism, balance table, map fairness, M5-13 with a local model)
**Goal:** owner: "anything else in the game we can upgrade or improve with all this new compute?", then "do all of this" for five items.
**Done (PR #114, merged):**
- M10-26 / D-276 (changes D-032): vehicles 32 facings, infantry 16. Pipeline (`common.VEH_FACINGS` / `INF_FACINGS`, square sheets via
  `common.sheet_cols`, `build_tank.py --facings`); pilot (auth_bulwark, auth_rifleman) shown; all 84 vehicle and 22 infantry sheets
  re-rendered on the cluster x86 nodes; the facings both versions share match the 80 px sheets to 0.08 % of alpha pixels. Tests: new
  `Vehicle_sheets_carry_32_facings_and_infantry_16`; shipped tank and missile-sub tests now expect 32.
- `providers.toml` `timeout_seconds` (5-600, default 20) + ProviderTimeoutTests.
- docs/balance/s35_balance.md: balance table on main = s32 final game for game (no balance change, D-269); arm64 v x86 replays
  byte-identical (144 games); map fairness: Ash Plains layout 1 favours the top-left start (69 %, every faction) -> M13-31; M5-13 closed:
  qwen3:30b on the NAS's Ollama (no key) 6-19-7 v random control 6-24-2 v plain 13-12-7 on the same 32 games.
**Decisions:** D-276. **Questions:** none new.
**Helpers:** none (lead-only; renders, series and model run on the cluster).
**Problems / notes:** Ollama's qwen3 ran to the 1200-token cap until the proxy sent `format: "json"` (then ~20-30 s a call, 1.2 % HTTP 500).
Pi renders failed on "No module named numpy": Debian Blender takes its Python prefix from the first `python3` on PATH, which in the
`python:3.13-slim` image is /usr/local; fixed in the cluster's setup-tools.sh (a `blender` wrapper) and checked with real Pi renders, which
match the x86 sheets visibly (2-3 % one-shade palette flips). setup-tools.sh runs under `set -e`. Files committed to the owner's laptop
folder through the bridge can land one version late: edit job scripts there in place.
**Next session should:** see HANDOFF.

## Session 36 · 2026-11-19/20 (Ash Plains start bias fixed; commander directive guard; cluster fix committed)
**Goal:** owner: resume; "do both" (M13-31 Ash Plains start bias and the M5-14 commander follow-up); push access to RTS_2027 and
k3s-cluster-code (commit the cluster Blender wrapper fix); "give whatever you can to the cluster".
**Done:** PR #115 (session 35 handoff) merged. k3s-cluster-code main afbd978: the laptop-only s34-s35 cluster changes (setup-tools.sh
Blender wrapper and download-only lock, kjob.py threads, tn.py, win.py, tuning manifests, s34 change note, pi-cluster skill note).
M13-31: `ai mirror` now images by the map's own symmetry; cause found (buildings exit south; top/bottom starts); 160-piece screen: Ash Plains
mirror_x 50.6 % v 67.2 % (D-277); Glass Coast mirror_x tried and taken back (Exp v Auth glass 52.8 -> 19.8 %). M5-14: `ai commander
--random-only` paired ablation (17 rows x 128 games): hold, reserve, tech and focus cost the games; DirectiveGuard G1-G4 screened, G4 kept
(D-278): random control 23.0 -> 53.1 % (plain 52.7 %). docs/balance/s36_balance.md.
**Decisions:** D-277 (owner confirmed at wrap-up), D-278. **Questions:** none new. Landed as PR #116 (owner: "land it").
**Helpers:** none (lead-only; all measurement on the cluster: about 7 700 games across 10 nodes, Pis included, plus three full test runs).
**Problems / notes:** a full-suite pod (3 CPU, x86) waits until a series leaves an x86 slot free; `kjob.py fetch` into an existing folder fails
on overwrite (fetch into a new folder); `git cherry-pick -q` is not a valid flag (the chain stopped; edits re-applied by hand); a job
`scr36` from elsewhere ran on the cluster during the session. The model rerun (cm36, ~4 h on the NAS's Ollama) was still running at wrap-up.
**Next session should:** see HANDOFF.

## Session 37 · 2026-11-19/20 (campaign play-test fixes; Mountains/Ash Plains fixed; balance un-parked; cluster checks; LLM commander)
**Goal:** owner: briefing items 1-6 "go" (determinism soak, un-park and fix skirmish balance with cost/effect changes, all map fixes, campaign
sweep, par times, a stronger LLM after cm36), plus four campaign play-test complaints (dev-looking text, silent voice line, unclear objectives,
scrapers not harvesting after a refinery right-click); push access to both repos.
**Done:** M11-31 text pass (D-284), M11-30 objective guidance (D-283), M13-32 scraper orders (D-282), M10-27 voice diagnostics (not reproducible on
Linux; D-285). Cluster: campaign 45/45 and par table; 108 LAN soaks in sync; 160 replays identical arm64/x86; 80-row baseline on all four biomes
(found Mountains/Ash breaking LB/Exp); M13-33..36 map/AI fixes (D-281); 27-knob sensitivity screen; 5 packages; D-280 package (MAD 17.0 -> 13.3).
M5-14 closed: qwen3:30b and gpt-oss:120b equal the random control. docs/balance/s37_balance.md.
**Decisions:** D-279..D-285. **Questions:** none new in OPEN_QUESTIONS (owner asks listed in HANDOFF). Draft PR #118 (integ-s37).
**Helpers:** 9 (Sonnet: harvest, text, voice, mountains, dock orientation, Expedition lane, LB on ash; Haiku: objectives; Explore scouts x3 Haiku).
Two server restarts; helpers resumed. About 25 000 games on the cluster.
**Problems / notes:** voice silence not reproduced (owner on an old build); rocket truck cost is a cliff; remaining balance outliers are map-specific.
**Next session should:** see HANDOFF.

## Session 38 · 2026-11-21 (session 37 merged; Authority ladder fixed; Super hard (LLM) opponent; layout 2, Expedition per tier, draws; map balance screens)
**Goal:** owner: resume; "everything is just sitting idle today" — all pending/on-hold work the cluster can do; answers: unpark balance and fix it after
the health check, attach push access, "do all 8, full send"; "yes merge" for PR #118.
**Done:** found the unlanded session 37 (draft PR #118); cluster full suite on its head (0 failed) and merged it. Items 1-2 (commander rerun, health
check) were already done by session 37 on the same code. Item 3: 128-game AI ladder, Authority inverted, cause respond_to_attacks, fixed (D-287) +
tier-3 army cap 40 (D-288). Item 4: layout-2 table (stays off). Item 5: draws read from the s37 table (15.4 %, Glass Coast). Item 6: Expedition AI at every
tier on 4 maps. Item 7: map-specific rows screened (economy snowball, Bore waste, Glass Coast ore; tunnels, layout, navy ruled out or mixed); nothing
map-side landed. Item 8: "Super hard (LLM)" preset (D-286), calibrated at +50 %. Campaign sweep 45/45 on the Authority change. docs/balance/s38_balance.md.
**Decisions:** D-286, D-287, D-288. **Questions:** none new. Owner merged-OK PR #119 and confirmed D-286..D-288 (2026-11-21).
**Helpers:** 3 Sonnet (s38-llm ~8 min, s38-glass ~50 min no commits, s38-ladder ~63 min); no fix rounds. About 25 000 cluster games.
**Problems / notes:** GitHub shows no Windows CI runs since Nov 12 (cluster suite used instead); map-generator variants were inert at first
(biomes.toml is read next to Tools.dll) and were rerun; a build waited behind pods that wait for it (paused the series); `attack_ratio_pct` is inert for
the Authority.
**Next session should:** see HANDOFF.

## Session 39 · 2026-11-21 (Directorate Bores off + nerf; Expedition and Authority ladders; Directorate handicap edge; par times)
**Goal:** owner: resume; confirm all s37 assumed items; do the map-specific balance (read s38 leftovers, trace harvesters, Bore AI + Directorate nerf,
Authority/Expedition ladders), M13-38, par times ("bot time x"), everything on the cluster (queen cordoned), cluster full suite, PR, merge when green;
branch-delete commands; clear stale pods.
**Done:** cleared 20 finished jobs / ~300 pods. Leftovers read (layout 2 stays off; map variants mixed). Harvester trace (helper): losses are a symptom of
lopsided mid-map fights on mirror_x maps. Bore levers as data keys; no placement paid, so the AI buys none + Rocket salvo 84 (D-290): 24-row MAD 14.7 -> 11.9,
13 rows in 40-60 %. Expedition tiers 4-5 respond_to_attacks off (D-291), Authority tier 5 h4/t14 (D-292, 5 v 1 72 %, 90 not reached). M13-38: production
growth with an income edge only (D-293, +50 % 67.8 -> 79.0 %). Par-time medal (D-289). docs/balance/s39_balance.md.
**Decisions:** D-289..D-293; s37 items confirmed. **Questions:** Q-73 answered; none new.
**Helpers:** 3 (Sonnet: harvester trace ~36 min, M13-38 ~44 min; Haiku: par medal ~5 min); no fix rounds. About 13 000 cluster games.
**Problems / notes:** push access to k3s-cluster-code was refused (cluster scripts stay laptop-only); pods of new jobs sat Pending behind over-committed
parallelism (sum of --par > slots): keep the sum <= ~36 without queen; a weapons.toml edit by script emptied the file once (restored from git before commit).
**Next session should:** see HANDOFF.

## Session 40 · 2026-11-22/23 (D-290..D-293 confirmed; per-biome ore balance; Directorate power sales and harvester dock jam fixed; grow_bags key)
**Goal:** owner: resume; confirm all 4 (D-290..D-293); "use the cluster ... map side or AI side changes or unit changes, just finish the balance issues";
queen stays cordoned ("nas is busy"); mid-session: look at github.com/djeada/Standard-of-Iron for anything usable.
**Done:** D-290..D-293 confirmed. M13-39: real games affected; sales keep power (D-295). M13-40 (new): harvester dock-cell jam fixed (D-296, sim). Found
the Authority/Expedition AIs build tier-1 units only; grow_bags key (D-297) tested and not set (made the Authority weaker). Map balance: ore richness is the
lever; per-biome ore (D-294): 24-row MAD 14.6 -> 9.7, rows in 40-60 9 -> 15, all rows 29.5-69 %. Unit tweaks (Slinger, Grapeshot, Harpoon, Glide Tank,
Skimmer) and shipment rules screened: no gain. Full suite in the cloud on the final code (Sim, Game, AI, Scripting, Net, Llm, Tools: 0 failed). Standard of
Iron reviewed (MIT C++/Qt 3D: ideas, not code; summary in HANDOFF). docs/balance/s40_balance.md.
**Decisions:** D-294..D-297. **Questions:** none new in OPEN_QUESTIONS. PR #122 (integ-s40); owner OK to merge 2026-11-22, merged by the lead.
**Helpers:** 2 Sonnet (M13-39 ~30 min, harvester freeze ~49 min); no fix rounds. About 9 000 cluster games, ~1 000 cloud games.
**Problems / notes:** the laptop dropped off the bridge three times (hours once); cluster jobs carried on. Biome keys only touch their own biome, so
per-biome screens compose exactly (a combined screen re-ran identical games). Screen winners regress on new seeds (MAD 8.1 on screen seeds, 11.7 fresh).
**Next session should:** see HANDOFF.

## Session 41 · 2026-11-22/23 (finish line; unit duels + fixtures; AI lists as data; Standard of Iron ideas; joint sweep; Authority ladder cap)
**Goal:** owner: resume, "sort out balance for good" — took the recommendations (finish line 35-65 % + ladder + D-222; AI unit choice and unit tests
first, then a joint sweep; cluster without queen; push access, merge when green); mid-session: "implement those 5 ideas too" (Standard of Iron).
**Done:** found session 40 already merged (laptop folder behind). M13-43 `Tools ai duels` + data/balance/duels.toml + DuelFixtureTests (D-299).
M13-42: duels show grown AI lists beat tier-1 lists (D-297's reading was wrong); unit lists as data keys (D-300); Expedition lists rejected in games.
Standard of Iron: stuck clock + recovery ladder (D-301, off), committed-wave keys (D-302, off), map start-room test and audio provenance (D-303).
Authority ladder: tier 3 lost to tier 2 (37.5 %); tier-2 army_cap 28 (D-304, 256 games 3 v 2 52.6 %). Joint sweep w41 (64 variants x 24 rows, 24 576
games) + fit: package failed on fresh seeds; the same build differs 7.6 points per row between seed halves (map pool) -> Q-87. docs/balance/s41_balance.md.
**Decisions:** D-298..D-304. **Questions:** Q-87 (🔴, finish-line measurement).
**Helpers:** 4 (Sonnet: stuck recovery ~9 min, waves ~6.5 min; Haiku: map test ~3 min, audio ~4 min); no fix rounds. The map-test helper made one
read-only device call its brief forbade (no change). About 37 000 cluster games.
**Problems / notes:** I first passed a guessed full SHA to the cluster build (not our ref; fixed); all sweep variants ran on the same 8 seeds (design
flaw, anchored fit used instead); Game.Tests need `git lfs pull` in the cloud clone.
**Next session should:** see HANDOFF.

## Session 42 · 2026-11-23/24 (Expedition ladder fixed; Mountains and Glass Coast map fixes; 512-game finish-line table; stuck recovery off)
**Goal:** owner: resume, "finally fix the balance issues"; answers: Authority ladder in order is enough (D-306), map fixes this session, queen stays
cordoned, attach push access and merge.
**Done:** found sessions 40 and 41 merged (laptop folder on s39). Expedition ladder: tiers 1-3 played alike; tier-2 caps alone are a cliff; tier-1 cap 10 +
tier-2 cap 14 (D-307): 256 fresh games 2 v 1 76.3 %, 3 v 2 67.6 %. Map screens: 28 one-key variants + 12 combinations over the four biomes (64 games),
two Ash confirms (256); Mountains plateaus 4 and Glass ocean 3 kept (D-308); no Ash or Rust key helped. 512-game table (seeds 1-256): all six pairings
40.6-58.6 % pooled; Ash Auth v Dir 23.6 % and Rust Auth v LB 75.1 % just outside 25-75 % -> Q-88. stuck_recovery measured, stays off (D-309). Campaign
sweep identical to s41 (45/45). Cloud full suite: 0 failed after one rig fix. docs/balance/s42_balance.md.
**Decisions:** D-306..D-309. **Questions:** Q-88 (🔴, the two rows). PR from integ-s42, merged by the lead (owner allowed).
**Helpers:** 1 (fact-check of the wrap-up docs); measurement lead-only on the cluster. About 38 000 cluster games.
**Problems / notes:** start_row_shift tops out at 24 (two variants failed at 34 and were rerun); the 3-CPU test pod could not schedule beside full x86
nodes (a `whisper` app also runs there), so the suite ran in the cloud; lowering a running job's parallelism kills its running pods (lost pieces rerun);
over-committed parallelism slowed the cluster to ~3.5 pieces a minute; 64-game map screens swung up to 24 points on the same build (seed sets).
**Next session should:** see HANDOFF.

## Session 43 · 2026-11-24/25 (finish line met; adversarial audit; 20 QoL; art pass on the cluster; smoke without bubbles; backlog sweep)
**Goal:** owner: Q-88 done; adversarial audit first, then the dedicated art pass with the cluster.
**Done:** D-310 (Q-88 (a): balance frozen). Audit: 15 Sonnet reviewers, 135 findings (docs/reviews/2026-11-24_s43_audit). Fixed on integ-s43 (71):
LAN hardening, placement bounds, save/replay v14, AI fault isolation, tunnel surfacing, stuck-underground reroute, garrison/dived spared from
radiation and superweapons, capture resets charge, Sonar Nets range, campaign spawns/tech lists, commander stale window, all stale text (manual
rebuilt), superweapon button/range, Repairing line, update check off by default (D-312), 20 QoL items (D-313), render allocations/culling (D-314),
licence docs. Art (D-315): four pilots approved, fan-out code, 102 cluster renders (67 buildings: 63 with 8-frame idle, 2 turret sheets and 2 ruins detail only; 24 vehicles with a move
state, 11 Authority/Directorate infantry), terrain detail on all four biomes. Smoke (D-316): volumetric plume and torn puffs, no baked sphere
smoke, noise-broken decals, half the Mountains snow. Held: D-311 items 5-11 on `bal-s43` (512-game gate failed on Authority v Directorate,
36.5 % pooled v 40.6 %; DirectorateAntiAir alone had no effect; probes running). Backlog sweep: 108 parked items over 43 sessions,
docs/BACKLOG.md; ROADMAP M16.
**Decisions:** D-310..D-316. Assumed, confirm: Second Drift no_build_threshold 24 (held branch), edge reinforcements spawn on free cells (auth_02
tier 5 harder), QoL key defaults, QOL-16 drag move always on, QOL-03 Alt+drag. **Questions:** none open in OPEN_QUESTIONS; the owner decision
batch is BACKLOG §0/§1 (M16-01).
**Helpers:** ~45 (15 audit Sonnet, fix and QoL Sonnet/Haiku, 9 art fan-out Haiku, smoke, terrain, licence, sweep). One Haiku helper (Expedition/
Left Behind infantry art) was stopped by a usage-policy safeguard; its work is not committed (BACKLOG V-03). About 13 000 cluster games
(bal43 12 288 + probes) and 102 Blender renders on the x86 nodes.
**Problems / notes:** the cloud box has 2 CPUs / 7 GB: parallel helpers starved on dotnet builds (runs killed at 30 min) -> helpers stopped
running tests and every full suite ran on the cluster (test43.sh, trx results). The laptop bridge link drops large SSH/SFTP packets: kjob.py
cl_put now falls back to chunked base64 exec, and rts/s43/rget.py downloads in 256 KB pieces (both in the laptop k3s-cluster folder only, not
yet in k3s-cluster-code). Full-suite pods need a whole free node (6 GB): lower series parallelism first. A server restart stopped 9 helpers mid-
work; all resumed from their worktrees. The first audit accounting counted ids that matched session-18 commits; corrected by script at wrap-up.
**Next session should:** see HANDOFF (start with B-00, then the decision batch, then the mechanics wave).


## Session 44 · 2026-11-24/25 (held s43 fixes landed; the M16 mechanics wave; re-measure fails on the Expedition)
**Outcome:** session 43 confirmed on main (PR #125). B-00: probes showed the held D-311 items each cost ~2 points of Authority v Directorate;
landed under the owner's D-317 (D-318). Owner took every recommendation in the decision batch ("full send", D-319/D-320). Built in two helper
waves (17 packages, Sonnet for sim/AI/UI, Haiku for text/campaign/game errors): M-01 sea mines, M-02 Diver swimming, M-03 Drydock production
and repair, M-04 second/third weapon slots, M-05 harpoon tether, M-06 grapple breach, M-07..M-09 Left Behind upgrade effects, M-10 Provision
Store stock, M-11 aura targets, M-12 bay repair, M-13 (already worked; test), M-14 survey overlay, M-15 beacon delivery, M-16 beach-only deploy,
M-17 naval gunfire with a spotter, M-18 sub dive time + torpedo, M-20..M-26 rule fixes, A-02/A-03 AI fixes, U-05 control habits, U-11, C-08,
C-09, O-04, O-05, weapon-slot UI, difficulty errors surfaced in the game, Expedition AI naval use. Save/replay format 15.
**Balance:** the 512-game re-measure failed D-305 (Expedition -8..-37 per row). Probes ruled out M-10, M-16, A-03 and focus fire; a bisect over
the merges found three steps (Left Behind upgrades, the A-02/rule-fix merge, the AI naval plan). The naval plan is off (D-323); final table:
pooled Authority v Expedition 69.7, Left Behind v Expedition 66.3, Authority v Directorate 33.6, 4 rows out (docs/balance/s44_balance.md).
Campaign sweep 45/45 meet D-222.
**Decisions:** D-317..D-323. Assumed, confirm: D-322 (values for the new mechanics). **Questions:** Q-89 (Scrap Plate), Q-90 (Authority).
**Helpers:** 17 packages + 3 fix rounds; ~25 000 cluster games (f44 12 288, g44 6 144, probes and bisect ~6 000) and a 540-run campaign sweep.
**Problems / notes:** orphan compiler servers held the shared build lock for ~1 h (fixed with `flock -o` and build servers off); a helper's
attempts to kill them, and to cancel a stray scheduled "noop" message it had created, were refused by the permission check and not worked
around. The T-04 LFS patterns were reverted (D-321). A build pod deadlocked behind series pods twice (fixed by pausing the series).
**Next session should:** see HANDOFF (owner balance calls Q-89/Q-90, then re-tune and re-measure, then the correctness wave).

## Session 45 · 2026-11-25 (correctness wave; art wave; the Expedition drop traced to the Repair Hover list)
**Outcome:** owner took every recommendation and asked for all four parts (D-324). Correctness wave (6 helpers: fmt, ui, sys, net Sonnet/Haiku,
cmp, hyg): save integrity + end marker (SaveVersion 16), graphs saved with games, chat in replays (replay 16), U-01..U-04, U-07, U-08, U-10, U-14,
V-06, N-02..N-05 (+ lobby name default "Player"), C-05 superweapon-fired event + lb_04 bonus, C-06 park-only Rig, C-07, C-10, M-30, M-31 (half),
T-01..T-03, T-05..T-07. Art wave: V-03 Expedition + Left Behind infantry (11 sheets on the cluster), C-01 18 ending slides (cluster), V-04 seven
effects with toggles, V-05 vehicle FX anchors. Windows CI now runs on integ-* pushes; it passed after three post-merge test fixes (3623ceb1); a later CreditsTests failure (ending slides not in data/ui/credits.toml) was fixed in ee3016ae.
**Balance:** paired 128-game screens (every variant v main on the same seeds) and a finer bisect: Scrap Plate, Patchwork, Salvage Rights, Diver
swimming and M-22 are not causes; the Repair Hover's `aura_targets` (M-11) had dropped the Canister Skiff and Supply Tender: added back (+3..+13
per Expedition row, D-325). The recommended Scrap Plate softening makes the Left Behind stronger, so Scrap Plate stays. Focus fire off: mixed.
The 512-game table (r45) and campaign sweep (sw45) were running on the cluster at hand-off.
**Decisions:** D-324..D-327. **Questions:** Q-91 (laptop preset), Q-92 (lb_02 voiced line), Q-93 (balance after the fix).
**Helpers:** 11 packages (Sonnet 8, Haiku 3; one fix round for cmp); ~9 000 cluster games (a45, m45, c45, d-, e45, f45), 11 infantry + 18 slide renders.
**Problems / notes:** branch deletes refused by the session's GitHub access; a mistaken per-faction `focus_fire` variant failed its loader check
(tier overrides cannot set it) and was replaced by the global ff0; x86 slots filled by renders kept a test pod and two builds Pending (builds paused
the waiting series; the cluster test was dropped in favour of GitHub CI).
**Next session should:** read r45 and sw45 first (HANDOFF), then Q-93.

## Session 46 · 2026-11-25/26 (r45 read; balance gate met with Q-93 unit numbers; laptop keys; lb_02 line)
**Outcome:** owner took every recommendation (Q-91..Q-93). r45 (512 games after the Repair Hover fix): pooled Authority v Expedition 64.6 and Authority
v Directorate 33.6 still out; sw45 45/45. Q-93: eleven one-key screens and seven combinations, every variant paired with r45 on the same seeds; the
landed set (D-330) is Authority infantry ash resist 400, Rifle 9, Marine 130, Glide Tank 900, Directorate rockets v Light 78. Decide on 512 games:
all six pairings inside 40-60 (Authority v Directorate 41.8, Authority v Expedition 56.4), all 24 rows inside 25-75: **D-305 gate met**. Campaign
sweep 45/45 after a dir_02 tier-5 retune (10/5 -> 8/4 riflemen). U-06 Alt-modifier bindings and a Laptop keys preset (D-328); lb_02 radio line
rewritten and re-voiced with Kokoro (D-329).
**Decisions:** D-328..D-330. **Questions:** none open.
**Helpers:** one Sonnet package (s46-keys, no fix round). about 31 000 cluster games (v1, v2, v3 part, v4, v5 part, v6 part, v7, k4a/k4b part, k7a/b/c; 16 per piece),
two campaign sweeps plus two dir_02 sweeps.
**Problems / notes:** the laptop dropped off the bridge for ~20 min (cluster jobs carried on); huntsman went NotReady mid-run (stuck pods
force-deleted); build pods stayed Pending behind series pods until series parallelism was lowered; the auto-mode check refused `kjob.py prune`
(deleting named jobs of this session was allowed). The Field Manual PDF still shows the old costs.
**Next session should:** HANDOFF "Start here".

## Session 47 · 2026-11-26/27 (all of M16-06 started: KeepAlive, spatial index, tech tree, drills, 15 QoL, LLM holds, campaign outline + pilot; per-map balance candidate)
**Outcome:** owner confirmed D-322/D-326/D-327/D-330 (D-331) and asked for every M16-06 item with heavy work on the cluster (D-332..D-336).
Landed on integ-s47: C-06 Player.KeepAlive (exp_02/03/04 drop their hidden reserve buildings); M-28 spatial index for AcquireTarget (~30 %
faster in a crowded fight, no hash moved; splash and scans left for M-28b); U-12 tech-tree viewer (`/`, pause menu) and three drills with
medals (Main menu -> Drills); U-13 15 QoL items (docs/reviews/2026-11-26_s47_qol_pick.md); A-08 counter holds, YOUR ORDERS status, fight
detail, a random-counter control (most A-08 already existed from s24); A-09 design doc; C-02 outline docs/design/22_campaign_expansion.md with
the owner's Q1-Q4 answers (D-337) and the pilot auth_07 "The Defector" (par 300 s); A-06 layout-2 data keys and plan; Field Manual rebuilt.
Campaign sweep sw47a: 48 cases all meet D-222. Per-map balance: screens s1b-s5 found candidate f1 (D-339: Authority infantry ash resist 600;
Rust Belt ocean edge, no river) on branch `bal-s47`; its 512-game decide (f1) and sweep (sw47b) were still running at hand-off.
**Decisions:** D-331..D-339. **Questions:** Q-94..Q-99 (campaign outline Q5-Q9, Wrenfield lore).
**Helpers:** 11 packages (Sonnet x9 incl. the pilot and docs, Opus x1 campaign outline, Haiku x1 booklet); fix rounds: drills (drill_hold too
easy), campaign outline (owner answers). About 9 000 cluster games plus ~1 500 on the cloud box; two campaign sweeps.
**Problems / notes:** huntsman NotReady all session (SSH times out: powered off or off the network); queen cordoned for the owner's Tdarr job;
prince mostly busy with whisper, so the cluster ran on the Pis (~1 piece/min). The first screen measured nothing (biomes.toml is read beside
the binaries). A 2-CPU build sat Pending behind series pods (deadlock again); an 800m build worked. Windows CI Net.Tests UDP/discovery tests
failed twice on docs-only pushes and passed on rerun (T-12).
**Next session should:** HANDOFF "Start here".

## Session 48 · 2026-11-27/28 (f1 landed; Q-94..Q-99 answered; campaign wave 1 = act 1 of all four; upgrade gate; M-28b; maps)
**Outcome:** read the f1 decide (all six pairings 40-60, all 24 rows 25-75) and sweep sw47b (D-222 met): landed by PR #131 (D-340). Owner answered
Q-94..Q-99 (D-341: upgrades gated as mission rewards, three new maps, choice slots at 6 and 10, keep open_after, secrets hinted; D-342: Hester
Wrenfield, "her brother"; D-338 confirmed). Built on integ-s48: the Q-94 upgrade gate; maps rustbelt_mill and tern_point; the eight act-1 missions
(auth_05 Hatch Country, auth_06 The Mill Town, dir_05 Night Shift, dir_06 The Assembly Bore, lb_05 Under One Banner, lb_06 Salvage Rights, exp_05
The South Coast, exp_06 Dredge Rights) wired into all four campaigns, swept (sw48b) and given pars; M-28b live spatial index (splash, stealth,
blackout, sonar; no hash moved); T-11 booklet key list; Field Manual rebuilt; Archive entry Marrow Tindall. Balance screens s48a/s48b found no
lever for the two rows below 35 (D-344, Q-101). Layout 2 R0 baseline (l2r0b, l2m) running on the cluster at hand-off.
**Decisions:** D-340..D-344. **Questions:** Q-100 (lb_06 goal), Q-101 (balance aim).
**Helpers:** 14 packages plus a wrap-up fact-check (Sonnet x12: gate, two maps, eight missions in seven packages, M-28b, T-12; Haiku x2: T-11, booklet). One server restart
(the Expedition helper resumed by itself). Cluster: ~4 000 balance games (s48a, s48b), 72 sweep pieces, layout-2 series ongoing.
**Problems / notes:** parallel mission packages collide in the pinned lists and CampaignWalks.cs: the generic "keep both" conflict resolution
interleaved bot-walk methods twice; rebuilt them from each branch (see HANDOFF lessons). The T-12 test fix failed on Windows CI and was reverted.
The gate helper ran no Game.Tests; three Game tests needed the upgrade ids. A build pod deadlocked behind its own sweep again (paused the sweep).
**Next session should:** HANDOFF "Start here".

## Session 49 · 2026-11-28/29 (owner answers; layout-2 R0 read; campaign acts 2-4: all 48 missions built; Q5 b gate; lb_06 salvage counter)
**Outcome:** owner answered Q-100 (b), Q-101 (a), confirmed D-343/D-344 and asked for the rest of the campaign (D-345). Layout 2 R0 read
(l2r0b/l2m): starts fair, Directorate dominates every pairing; S1 (soft shells) and I1 (income) screens submitted as job l2v (not read: the
laptop went offline). Built on integ-s49 (PR #133): map annex_foothills and the 23 remaining missions (auth_08..12, dir_07..12, lb_07..12,
exp_07..12), campaign lists/stills/next regenerated in play order, the 16 Q5 b reward upgrades gated, Q-100 (b) found impossible and done as
(c) with an opt-in Player.TrackSalvage/Player.Salvaged counter (D-346; no hash moved). Archive entry Ottoline Vane. Suites green on Linux.
**Decisions:** D-345..D-347. **Questions:** none new (D-346, D-347 are assumed — confirm).
**Helpers:** 25 Sonnet packages (map, lb_06 fix, 23 missions) plus one integration test fix. Two stops on the account's 5-hour usage limit
(all helpers resumed from their worktrees), one cloud restart.
**Problems / notes:** 16 parallel helpers on the 2-CPU box queued 12-19 deep on the dotnet lock; the lead's generic union merge produced
duplicated list lines (fixed; see HANDOFF lessons). Tier tables are unswept: auth_08, auth_10, exp_07, exp_12, lb_12 are tier-5 walkovers in
helper probes; dir_10 lost a tier-3 probe. Pars are placeholders. The laptop/cluster were unreachable for most of the session.
**Next session should:** HANDOFF "Start here".

## Session 50 · 2026-11-28/29 (sw49 read, every new mission tuned and given a par; layout-2 levers found; huntsman diagnosed)
**Outcome:** owner confirmed D-346/D-347 and chose "keep I1, test Directorate levers" (D-348). sw49 (24 missions x 3 tiers x 12 seeds):
tiers 1/3 in target everywhere, tier 5 off in 16. Four Sonnet helpers retuned tier 5 and set all pars; sw50 re-sweep: 8 of 13 retuned missions
in band, five bot-deterministic missions at the hardest winnable setting (D-349), exp_07/09/12 tier-5 changes reverted (unmeasurable).
Layout 2: S1 dropped; new data keys lane_extra/gate_extra/deck_extra and main_dist_sea (no map hash moved); main_dist 10 balances the
Directorate land pairings, main_dist_sea 7 keeps the Expedition rows at I1; Directorate v Expedition stays ~80 (no map lever moves it).
Candidate F1 (D-350) decide job l2f1 running at hand-off. huntsman: two sudden power losses under load, likely the power brick (owner told).
**Decisions:** D-348..D-350. **Questions:** none new (D-349, D-350 assumed — confirm).
**Helpers:** 5 Sonnet (width keys; four faction retunes). Lead: main_dist_sea, merges, cluster rounds l2w/l2x/l2y/l2z/l2f1, sw49/sw50.
**Problems / notes:** the laptop folder was 48 commits behind; a fast build sat Pending behind series pods (fixed by a Pi build at 800m);
Windows CI Net.Tests UDP fails 5-7 per run on integ-s50 and on main (Net passes 196/196 on Linux), so a merge needs the owner's OK.
**Next session should:** HANDOFF "Start here".

## Session 51 · 2026-11-29 (F1 shipped; Directorate v Expedition cause found; T-12 fixed)
**Outcome:** owner confirmed D-349 and chose "ship F1 now, fix Dir v Exp separately" (D-351). l2f1 decide: five pairings 46.5-56.1, Dir v Exp
77.1; F1 written to biomes.toml. Shipping it exposed the design-16 resource-per-start check failing every attempt (2-4 s per map): reported only
for tuned mains now (D-352; Medium 2-player maps unchanged, 64 hashes). Dir v Exp diagnosis (ledger, income, traces, duels): economy level; the
Expedition's Sparker/Glide Tank spend loses to mass Conscripts. Expedition AI keys fix it but are global and overshoot (Q-102). T-12: Net tests
on a virtual clock with iteration caps, discovery rate limit reads time once per poll, Llm stub timeout 120 s, clock-jump test; Windows CI green.
auth_10 squad error not reproduced (squads cap at 32 = the API cap).
**Decisions:** D-351, D-352. **Questions:** Q-102 (scope of a Dir v Exp AI override).
**Helpers:** Sonnet (T-12, two Windows CI rounds), Haiku (auth_10 probe). Lead: F1 tally/ship, LayoutChecks, test re-pins, cluster diag51b,
l2ai, l2g, l1ai.
**Problems / notes:** push access needed the owner's explicit ask in chat; a 25-minute local Map test run held the dotnet lock and blocked a
helper (use the Windows CI or the cluster for long suites).
**Next session should:** HANDOFF "Start here".

## Session 51 part 2 · 2026-11-29 (Q-102 a: layout + matchup AI tables; Dir v Exp on layout 2 fixed)
**Outcome:** owner chose Q-102 (a). New `[matchup.layout<n>.<faction>.<enemy>]` tables in difficulty.toml (D-353); the AI driver learns the map
layout from its host and hands the adjusted faction keys to the AI. The first build missed the Recruit AI's own profile (fixed). Screen
l2m2: `aa_needs_air` for the Expedition v Directorate on layout 2 moves Dir v Exp 77.1 -> 56.8 (decide on fresh seeds 52.4); control and
untouched rows identical to l2f1. Shipped (D-354). l1ai showed the same key without layout scope would move layout 1 (46.5 -> 22.6).
**Decisions:** D-353, D-354. **Questions:** Q-102 answered.
**Helpers:** none (lead only: loader, driver, tests, cluster jobs bld52/bld52b, l2m2, l2md).
**Next session should:** HANDOFF "Start here".

## Session 53 · 2026-11-29/30 (s51/s52 landed; layout-2 Auth v Exp; C-03 choice points, all eight; Field Manual Part V)
**Outcome:** owner confirmed D-347, D-352, D-354 and asked for push access, the layout-2 Auth v Exp pass, Field Manual campaign pages and C-03.
PR #135 (integ-s51) and #136 (integ-s52) merged (#136 after a rerun of the Windows decal timing flake, now best-of-five). Auth v Exp: screen
l2ae (Expedition `aa_cap_before_air` 8/7/6/5, retreat floor 20/30) and decide l2aed (control C0 = l2v game for game): cap 7 ships in a
`[matchup.layout2.expedition.authority]` table (D-357): 56.1 -> 48.4 and 57.7 -> 49.8; all six layout-2 pairings 46-57. C-03: contract
(D-355), mechanism (campaign `alternative` / `choice_prompt`, mission `choice_label`, choice screen, lock on win, progress `[choice]`), pilot
auth_08b, owner approved, then seven more (D-358); cluster sweep sw53 (12 seeds, tiers 1/3/5) and a tier-5 retune of dir_11b, lb_11b, exp_08b,
dir_08b. Part V lists all 12 missions per campaign (32 new teasers; owner approved the voice; dir_12 title "Order Seven" allowed) and the full
PDF is rebuilt. Found and fixed: starts_with lists left behind by the s49 reorder (D-356); 18 duplicate comment lines in the campaign files.
**Decisions:** D-355..D-358. **Questions:** Q-103 (C-03 consequences), Q-104 (wording left unsaid), Q-105 (four build choices).
**Helpers:** 10 Sonnet (C-03 mechanism, pilot, seven alternatives, Field Manual; four of them resumed for the tier-5 retunes) + 1 Sonnet fact-check. Lead: PR landing, cluster
l2ae/l2aed/bld53/sw53, data fix, CampaignWalks partial split, merges, test fixes (MissionLinks, CampaignOrder slots, matchup pin), docs.
**Problems / notes:** a Windows-only failure (ActorPlacementAudit, a dir_08b conscript on rock) is not in the Linux scoped filters: run the S18
audits after mission merges. The server restarted once mid-session; helpers resumed from transcripts.
**Next session should:** HANDOFF "Start here".

## Session 54 · 2026-11-30 (PR #137 merged; Q-103..Q-105 answered; C-03 consequences; pars; T-13; full sweep)
**Outcome:** owner merged #137 (by asking the lead to) and took every recommendation (D-359). Built: `Mission.Chose(id)` with the choices in
the mission state (no save/replay format change), the exp_12/exp_04 fleet loss after exp_11b (smaller than half: Q-106), ending variants for
dir_08b, lb_08b, exp_11b and an Archive entry for exp_08b (owner-approved the same day, D-361), pars for four alternatives from sw54, T-13
(wall-clock asserts best-of-N). Full campaign sweep sw54 on the cluster: 56 missions x tiers 1/3/5 x 12 seeds, no row moved by 2 or more
against its last sweep (D-356 did not move the walks).
**Decisions:** D-359, D-360, D-361. **Questions:** Q-106.
**Helpers:** 2 Sonnet (choices + fleet, endings + Archive), 1 Haiku (T-13). Lead: merge, cluster bld54/sw54, pars, docs.
**Problems / notes:** adding pars broke four S53 tests that pinned "no par": grep tests for a field before changing it in data.
**Next session should:** HANDOFF "Start here".

## Session 55 · 2026-11-30 (PR #138 merged; T-14; biome tables; smaller items; C-04 design round answered and C-04-01..05 built)
**Outcome:** owner merged #138, took Q-106 (a) and all four next-build items (D-362), then "take all" on the co-op design round (D-364).
Built: replay format 17 with tier, choices and start tech (exact campaign replays; campaign starts kept their par again) (T-14);
biome-scoped matchup tables, then build levers in matchup tables and the fix that lets matchup keys reach faction tier tables (D-363, D-366);
skirmish "Map style" row + Field Manual note; MissionBot aircraft queue fix; design 24 (co-op); C-04-01 co-commander slot (protocol 2),
C-04-02 missions over LAN from a host-only setup + `lan soak --mission` (all 60 folders in sync), C-04-03 co-op progress files and flow,
C-04-04 host leaves -> continue alone + Retry, C-04-05 choice view with guest preference (D-365). Cluster: layout-2 per-biome baseline
l2b55 (384 pieces), screen l2bs (inert: the D-366 bug), exp_11/exp_11b re-sweep after the aircraft fix (unchanged), proven-key screen l2bt.
**Decisions:** D-362..D-366. **Questions:** Q-107..Q-115 asked and answered.
**Helpers:** 1 Opus design (co-op), 1 Opus (C-04-02), 8 Sonnet (T-14, biome, smalls, C-04-01/03/04/05, biome2). Lead: merges, cluster, docs.
**Problems / notes:** the first biome screen was wasted on keys that never reached the target factions: prove each key per faction with a CLI
game first (now done per key in s55 biome2's table).
**Next session should:** HANDOFF "Start here".
**Session 55 addendum:** after the D-366 fix, screens l2bt/l2bu/l2bv and decide l2bw found retreat floors that fix both low cells; shipped
as D-367 (Ash Dir v LB 53.0, Mountains Auth v Dir 54.3); every layout-2 biome cell is 40-60.

## Session 56 · 2026-12-01 (co-op acceptance; M-28 finish; U-13 wave 2; A-09 built and measured)
**Outcome:** owner asked for the co-op test on two local windows, push access and merge-when-green, then added U-13, A-09 and M-28. Built: the
`RTS_2027_USER_DIR` test aid and a Windows build on the laptop; computer use could not drive the game, so the owner accepted C-04-06 on the automated
tests (D-368) plus a new per-faction co-op soak; M-28 aura recompute on the live index (hash-identical, 3-7x faster); U-13 wave 2, 15 QoL items
(D-369); A-09 option A (D-370): BuildPlan command and "build_plan" part, openers.toml + loader, AI use, LLM plan reply/prompt/re-pick/chat line,
`--random-openers`; Field Manual co-op page and replay note. Cluster: opener screens (found and fixed the cut build order; only two openers ship,
D-371), the six-arm swap test on the Anthropic API (D-372), exp_11b re-probe (D-373).
**Decisions:** D-368..D-373. **Questions:** none open (PENDING Q-s56-1 in code, lead's tuning values).
**Helpers:** 1 Haiku (co-op soak), 4 Sonnet (M-28, A-09 sim/AI, A-09 LLM, U-13). One server restart: all four resumed from transcripts.
Lead: contracts, user-dir aid, Field Manual, re-pins, cluster runs, docs.
**Problems / notes:** the game window ignored computer-use input; two game instances do not fit the cloud box; the safety check refused reading
secrets.env until the owner said so in chat.
**Next session should:** HANDOFF "Start here".

## Session 57 · 2026-12-02 (A-09 opener tuning and the share-yield fix; commander factions; directive ablation; Sonnet re-run; U-13 wave 3)
**Outcome:** owner said go with push access and merge-when-green, API spend for the Sonnet arms (key Secret kept), a 15-item QoL wave, and the cluster
for everything heavy. Built: `ai commander --faction-a/--faction-b` (the old harness played Authority mirrors in the sim, D-377); U-13 wave 3 (D-378);
the plan share-yield fix (D-374), found because every Expedition opener lost and a copy of its default order lost 8/8. Cluster: six screen rounds
(about 4 200 games) on two builds, ablations of every directive field and order kind (448 games), plain controls; the opener menu now has 18
openers in four factions, 4 parked (D-375). Anthropic API: Sonnet plan 51.6 % v no plan 43.8 % (paired +7.8, D-376).
**Decisions:** D-374..D-378. **Questions:** none open (PENDING Q-s56-1 in code).
**Helpers:** 3 Sonnet (commander factions, QoL wave 3, Expedition plan debug). Lead: screens, variants, tempo split, ablations, menu data and test pins,
API arms, docs.
**Problems / notes:** my first slow-tempo variants set fast_permille above its 1000 cap and every game failed to start (the tally counted them as
draws; tally57.py now marks errors); the round-3 screen ran on the pre-fix build and was stopped when the fix landed.
**Next session should:** HANDOFF "Start here".

## Session 58 · 2026-12-03 (Sonnet habits and the counter-mix fix; plan value settled; three parked openers ship; U-13 wave 4)
**Outcome:** the resume briefing was first given from the laptop's stale copy (session 57's plan); main already held s57, so the lead switched to the
s58 plan and told the owner. Owner said go with the Sonnet API pair, push access and merge-when-green, every item, PENDING Q-s56-1 kept, cluster for
everything heavy. Built: `ai commander --habits` (Sonnet-habit control); D-379 counter mixes follow the seen enemy armour (four variants measured, the
proportional one ships); three parked openers reworked and shipped (D-381); U-13 wave 4 (D-382, Sonnet helper). Cluster: Sonnet pair seeds 17-32
(plan +18.0 over 64 paired games, D-380), habit arms (7 + 6 + 9 + 3 arms of 64 games), opener screens (two rounds, about 1 185 games), a Sonnet no-plan
arm on the fix (no measurable change).
**Decisions:** D-379..D-382. **Questions:** none open (PENDING Q-s56-1 in code).
**Helpers:** 1 Sonnet (U-13 wave 4). Lead: habit control, counter-mix fix and variants, opener variants, cluster runs, docs.
**Problems / notes:** lowering a running job's parallelism killed pods whose retries then collided with the still-running process on the same replay
file (5 errored games in one arm, not used); Game.Tests asset tests fail in the cloud clone because LFS files are pointer stubs (CI has them).
**Next session should:** HANDOFF "Start here".

## Session 59 · 2026-12-04 (overnight: Expedition superweapon opener, commander follow-ups, U-13 wave 5, B-01 tables, B-03 draws)
**Outcome:** resumed from the laptop folder (29 commits behind; the lead read HANDOFF from origin/main = s58 merged). Owner said do every candidate
item overnight on the cluster, merge when green, pull the laptop folder, delete the merged branches, keep the API secret. Built: opener key
`army_before_late_tech` (first version held research and the tier-2 gate and lost 0/115; narrowed) and Expedition early_superweapon ships (60.2 %
over 64; 22 openers, none parked); U-13 wave 5 (Haiku helper, 4 items; the front-end list is done); `reseed_mined_ticks` (off). Cluster: Sonnet
no-plan 64 + plan 32 games (seeds 33-64), habit arms, two 6 144-game baselines (layouts 1 and 2), a 3 072-game 60 000-tick run, opener screens
(~1 000 games), reseed screen, layout-1 matchup screens and decides; two layout-1 biome tables ship (a third withdrawn after a fresh-seed check, s59chk).
**Decisions:** D-383..D-388 (D-384 assumed — confirm). **Questions:** Q-s59-1 (ore and long games), Q-s59-2 (QoL wave 5 defaults).
**Helpers:** 1 Haiku (U-13 wave 5). Lead: AI rule, sim key, cluster runs, matchup tables, docs.
**Problems / notes:** branch deletes on GitHub were refused by the session proxy (403, REST and git push --delete): owner deletes them. The laptop
bridge VM has no git-lfs (pull done with the LFS filters off; no LFS file changed). Windows CI failed once on the Setup.Rules allow-list guard
(fixed). An x86-only build sat Pending 44 min behind series pods; a `--arch any --cpu 800m` build ran at once on a Pi.
**Next session should:** HANDOFF "Start here".

## Session 60 · 2026-12-04 (owner answers; ore reseed on; easier-tier tip setting; LAN tested across real machines)
**Outcome:** resumed from the laptop folder (level with origin/main, s59 merged). Owner: confirm D-384, Q-s59-1 (b), Q-s59-2 mirror kept and tip off,
push and merge access, run the LAN test on the cluster. Built: the easier-tier tip setting (off); `Tools lan host` / `lan join` (Sonnet helper, plus a
lead fix for a dropped joiner); `reseed_mined_ticks = 24000`. Cluster: 60 000-tick reseed screen (C0 matched X0 game for game; R12, R24; R18 dropped for
time), 30 000-tick tables on both layouts paired with the s59 baselines, a seeds 33-64 confirm of eight flagged cells, a full campaign sweep (168 cases,
one moved), six LAN pod runs (x86 + Pi, discovery, 4 players, 20 000 ticks tier 5, mid-match drop). dir_11 mission seed 2029 -> 2030.
**Decisions:** D-389..D-392. **Questions:** none open.
**Helpers:** 1 Sonnet (M9-16). Lead: settings, reseed data and tests, cluster runs, LAN pods, docs.
**Problems / notes:** worktree isolation for the helper was refused (manual `git worktree add`); the cluster build queued behind a full series, so the
LAN binaries were built in the cloud and shipped in parts; a force-deleted LAN pod left its process holding the UDP port; the first headless host never
finished after a drop (fixed). The 30 000-tick table run was cut to seeds 1-32 mid-run (configmap edit) for time.
**Next session should:** HANDOFF "Start here".

## Session 61 · 2026-12-06 (B-01 check; B-04 measured; stale rows closed; art sheets for O-08)
**Outcome:** resumed level with main (s60 merged). Owner: "do it all, give what you can to the cluster". M15-11 turned out done since s45; the M10
leftovers hold nothing buildable (M10-27 waits on the owner's log). Cluster: B-01 Left Behind v Expedition on fresh seeds (in band, no table, D-393);
the Expedition tier ladder v every faction (tiers 1-3, four maps) and two tier-1 lever screens (army cap, respond_to_attacks, attack threshold): no
data lever helps, the gap is AI code (D-394). Eleven stale BACKLOG/ROADMAP rows closed. Contact sheets of the shipped art made for O-08 and sent with
three more owner questions (O-09, O-10, B-02).
**Decisions:** D-393..D-395. **Questions:** four sent in chat and answered the same session (D-395: art approved, tut_01 telegram, pars kept, B-02 folded).
**Helpers:** none. Lead: cluster runs, a one-game trace, contact sheets, docs.
**Problems / notes:** `git reset --hard` in the cloud clone was refused (read the docs with `git show origin/main:...` instead); s61c/s61d were stopped
early once the levers had clearly failed.
**Next session should:** HANDOFF "Start here".

## Session 62 · 2026-12-06 (B-04 fix: the Expedition's tier-1/2 build order)
**Outcome:** owner: "do the B-04 code fix now". A one-game trace found the cause: the tier-1 Expedition buys its navy early (18 structures v 10
by tick 6 000) because the shared tier-1 order holds Authority ids. Code: `build_repertoire` allowed in `[faction.<id>.tierN]` tables (with a
prefix check and tests). Five cluster screens (build order x army caps at tiers 1 and 2, with both ladder rows); the navy-free order helps v the
Authority, not v the Directorate, and strains the ladder. Owner chose the global compromise: tiers 1-2 navy-free, caps 12/16 (D-396). Decide:
v the Authority T1 13 -> 27 %, T2 29 -> 60 %; Left Behind rows and 3 v 2 (41 %) worse; campaign sweep unchanged (168 cases).
**Decisions:** D-396. **Questions:** one in chat (answered: global compromise).
**Helpers:** none. Lead: trace, loader change, screens, decide, sweep, docs.
**Problems / notes:** one screen was submitted with too few indices (fixed by an offset job); three screens stopped once the decide replaced them.
**Next session should:** HANDOFF "Start here".

## Session 63 · 2026-12-12/13 (play-tests in real game windows on the cluster; Expedition ladder and low-tier Left Behind screens)
**Outcome:** owner: "do the play tests yourself with the cluster", "1- both", "merge and push yourself". The game client ran in virtual screens on
huntsman and prince over the LAN (k3s-cluster claude/rts/s63/ui/): discovery, join, chat, Ready/Start, pause, wait + Drop all worked; two bugs
found and fixed (D-397, helper S63-LAN): the LAN lobby let the Expedition start on a map without a landing coast (it could never deploy), and a
dropped client waited for itself forever. Both re-checked in the windows. The radio voice plays on Linux (M10-27 is the owner's PC). Expedition
ladder: tier-2 cap 15 and navy-free tier 3 both rejected; low-tier Left Behind: retreats and grown tier-1 bags rejected (D-398); two owner
questions (Q-s63-1, Q-s63-2). k3s-cluster repo synced with the laptop folder (it is now a git working copy).
**Decisions:** D-397, D-398. **Questions:** Q-s63-1, Q-s63-2 (open).
**Helpers:** one Sonnet (S63-LAN, ~7 min, no fix round; the lead added nothing to it). Agent worktree isolation was refused: a hand-made
`git worktree add` worked.
**Problems / notes:** the cluster was slower than planned (queen still cordoned for Tdarr, ~34 slots): screens were cut to seeds 1-32 and two
biomes by editing the job configmaps. The session's worker restarted once (the helper's branch and the cloud files survived).
**Next session should:** HANDOFF "Start here".

## Session 64 · 2026-12-13 (Q-s63-1 a: the Expedition's navy-free tiers 1-2 only against the Authority)
**Outcome:** owner: "just go ahead with the next session"; s63's questions taken as recommended (assumed — confirm). Code: per-tier subtables
in matchup tables (helper S64-MTIER, Sonnet, one round). Data: D-396's order and caps moved into `[matchup.layout1|2.expedition.authority.tier1|2]`;
the faction rows back to s42. Cluster: 16 of 16 identity rows game-for-game equal to the s62 controls; campaign sweep 0 of 168 moved.
Owner asked what is left before a 1.0: listed in HANDOFF "Start here" (release plan).
**Decisions:** D-399. **Questions:** none open (Q-s63-1/2 answered as assumed).
**Helpers:** one Sonnet (S64-MTIER, ~22 min, 14 tests, no fix round). Worktree by hand again.
**Problems / notes:** Windows CI failed three AI tests that pinned the old shipped data (D-396 rows, matchup count); fixed by the lead.
**Next session should:** HANDOFF "Start here" (1.0 release candidate).

## Session 65 · 2026-12-15 (version 1.0: release candidate, "40 Years After", tutorial fix)
**Outcome:** owner confirmed D-399, Kokoro CC0, Q-s56-1 and no history rewrite (D-400). Version 1.0.0; release workflow hardened (M17-01).
Player docs: README "Install and play", docs/RELEASE_NOTES_1.0.md (M17-03). Field Manual rebuilt, keyboard reference over two pages (M17-04).
Stale tracker rows closed (T-08, D-401). Owner renamed the game "40 Years After" (visible name only, D-402); the block-letter menu title needed new
glyphs. Window test on the cluster found the tutorial camp attacking an idle new player on tick 0: mission AIs now wait for the script's
OnInit (D-403). Saves and replays only load in the build that made them; campaign progress carries over (D-404). `--mission-check` takes a tier.
Release checks on the cluster (M17-02): CI headless checks on the linux build; 160 AI games equal on arm64 and x86; every mission with the real
AI at tiers 1/3/5, no script errors; bot campaign sweep game for game unchanged; 4-player UDP LAN soak in sync.
GitHub account checked in the browser: nothing to clean (Actions storage 0 GB, LFS 0.3 of 10 GB, no Codespaces or packages; private-repo
Actions minutes used up until the monthly reset).
**Decisions:** D-400..D-404. **Questions:** none open.
**Helpers:** four Haiku (T-08, docs, Field Manual, rename; the keyboard-page fix and the tutorial fix by the lead), one Sonnet fact-check. Worktrees by hand.
**Problems / notes:** the campaign sweep's MissionBot runs without the AI driver, so it could not see D-403's bug; the new mission-check job
(mc65) covers missions with the real AI. GitHub Actions logs and caches are refused by the session proxy; read run logs in the built-in browser.
**Next session should:** HANDOFF "Start here".

## Session 66 · 2026-12-16/17 (hands-off night: developer notes, every parked item, balance pass; release candidate)
**Outcome:** developer notes (Debug only: Ctrl+F1 note window, `.devnotes/`, `/process-new-notes`, D-406). Parked items closed: M-19 yard sell loop
(D-407), A-11 gap-free AI base sites for the Authority and the Directorate (D-408, D-416), M-28 sim speed-up with identical results (D-409), V-01
unit voice barks with 72 rendered files (D-410), Q-C03-1 tanker capture in dir_11b (D-411), U-13 wave 6 with six items (D-412), V-07 and the A-10
commander rerun (D-413), M10-27 log read (D-414). Balance pass (docs/balance/s66_session.md): the shipped tier-3 table was already in band (24
of 24 rows at 128 games); unit-number packages rejected; Left Behind tier 1 and Directorate tiers 4-5 repaired with skirmish-only tier tables
(D-415); 23 of 24 rows in band on the final build; unit numbers unchanged, layout 2 stays off (D-417).
Checks: full suites on Linux (Sim 2141, AI 536, Scripting 1548, Tools 173, Net 203, Llm 237; Game all but the 28 LFS-stub asset tests in the
cloud clone), Windows CI green on integ-s66; campaign bot sweep 166 cases, none moved; every mission with the real AI and an idle player, 180
pieces, no script error (one idle-player outcome moved: auth_04 tier 3 Won -> Lost, 147 of 180 end hashes unchanged); final data identical game
for game to the measured variants (29 of 29 paired pieces).
**Decisions:** D-405..D-417. **Questions:** Q-s66-1..11, all assumptions to confirm.
**Helpers:** Sonnet: dev notes, unit audit, A-11, dir_11b, barks; Opus: M-28; Haiku: QoL wave 6, docs. Worktrees by hand.
**Problems / notes:** the A-11 helper's branch broke three Expedition AI tests it reported as passing: found by the lead's full run after the merges,
and it cost two cluster rounds (the first tables ran on a build with a crippled Expedition). huntsman restarted twice under load and was cordoned
by someone else: the night ran on the Pis and prince. Two worker restarts of the session; no work lost. Not done: Left Behind ladder at
tiers 4-5, tier-5 pairings, draws, layout 2 re-measure, the Glass Coast half of the Directorate tier 4-5 confirm (16 games a cell).
Landed by PR #153 (merge aae8049). The `v1.0.0-rc1` tag could not be pushed from the session (proxy 403 on tag refs and on the tags API): left for the owner. The laptop folder was brought to aae8049 by checking out the 234 changed files and moving the branch ref (a plain merge refused on stat-dirty LFS files).
**Next session should:** HANDOFF "Start here".

## Session 67 · 2026-12-17/18 (the 161-item playtest report: verified, then fixed in three waves)
**Outcome:** owner: "confirm everything before doing anything ... ask me whatever questions you need answered before fixing all the problems";
three rounds of answers (D-418..D-427). Every item was checked with the rig first (docs/reviews/2026-12-17_playtest_verification.md: 5 wrong,
8 not reproduced). Campaign walks now play with the mission AI on and tiers 1-3 must win (D-420); script-owned actors are held from the AI
(D-419); tier 5 capped at about 1.5x tier 4 (D-421, 137 tables); missions won or lost without play now need play (D-422); radio voices for all
40 remaining missions, 420 lines (D-425). Wave 1 (PR #155, blockers and majors), wave 2 (PR #156, minors, polish, text), wave 3 (PR #157,
the remaining minors, the Authority ending choice, the Field Manual rebuild). A drill that "won in the tests and lost in the game" was traced
to click rhythm, not a test/game split (parity test added): repeating the same attack-move reset the fight (D-428); the Raid drill squad
became rocketeers (D-429). Hard missions eased at tiers 1-3 through the mission AI's money and level (D-430).
**Decisions:** D-418..D-431. **Questions:** Q-s67-1..4, answered at wrap-up: "Approve all assumptions" (D-431); the Field Manual Part V stamp removed and the PDF rebuilt.
**Helpers:** Haiku: verification (10), flow, missions, fix waves (dir, lb, tut, 1st pass), Wave-3 text; Sonnet: harness, held actors, sim rules,
voices, fix retries (lb, exp, dir_11), parity, attack-move, Wave-2 UI and docs, Wave-3 missions and engine. Worktrees by hand.
**Problems / notes:** the voice wave left 40 "text only" tests failing unseen until a full run (fixed with a shared check); helpers ran full
suites on 2 shared cores (load 30) — full runs moved to the cluster (7 test projects per job, ~40 min; walks ~4 min for all 300 pairs). The
first attack-move fix (ignore every repeat) broke three bot plays and dir_11; refined twice. Walks proved timing-sensitive: lb_12 was retuned
with margin and checked with the walk's re-order period nudged. Three worker restarts; no work lost.
**Next session should:** HANDOFF "Start here".

## Session 68 · 2026-12-22 (units and buildings review, then "Fix all that")
**Outcome:** a read-only review of all units and buildings, then the fixes: numbers for the Authority aircraft, Flak guns, Bulwark and Ironbound (D-432); the Assessor,
Refinery Rig and Pathfinder in their campaigns, the Agitprop aura (D-433); AI `roster_mix` at tiers 4-5 (D-434): 34 -> 17 types never built, tier-5 pairings 15-67 % ->
35-65 %; nightly version, no-release reply and installer clean-up (D-435); Archive, tooltip, README; Field Manual rebuilt; old handoff lessons archived.
Checks: full suites on Linux (Sim 2176, AI 552, Scripting 1739, Game 3038, Tools 177, Net 203, Llm 237); tier 3 identical in 22 of 24 games; docs/balance/s68_session.md.
**Decisions:** D-432..D-435. **Questions:** Q-s68-1..3.
**Helpers:** none. **Problems / notes:** the cluster was not reachable, so the balance samples are small (M20-06).
**Next session should:** HANDOFF "Start here".

## Session 69 · 2026-12-22/23 (tiers 4-5 measured on the cluster; the Left Behind's top tiers fixed)
**Outcome:** M20-06 done: tiers 4 and 5 on 256 games a row, two maps. The Left Behind's ladder is in order (4 v 3 23 -> 60 %, 5 v 4 52 -> 68 %, 5 v 3 49 -> 76 %; D-436) and Left Behind v
Expedition went from 77 / 70 % to 45 / 44 % (tiers 5 / 4; D-437). All twelve pairings of tiers 4-5 are in 35-65 % over both maps. B-09 and B-10 closed. Campaign missions and tiers 1-3 play as before
(checked game by game on 20 games).
Checks: full suites on the cluster (Sim 2176, AI 556, Scripting 1739, Tools 177, Net 203, Llm 237 passed; Game 3011 passed, 27 art and sound tests need LFS files); Windows CI on the branch;
docs/balance/s69_session.md.
**Decisions:** D-436..D-438. **Questions:** Q-s68-2 (now with numbers), Q-s69-1.
**Helpers:** none. **Problems / notes:** about 13 700 games on 7 Pis and prince in 4.5 h; huntsman has been off the network since 2026-12-20; the laptop link dropped for about 1.5 h (the jobs ran on).
**Next session should:** HANDOFF "Start here".

## Session 70 · 2026-12-23 (four new units; tiers 1-2 in the band for the first time)
**Outcome:** the pilot four are in: Autocannon Car, Flail Crawler, Pike Crew, Lance Team, with sprites, Archive entries, sounds, campaign rewards and Field Manual pages (M21-01..06). Each AI buys its unit only where it
counters. The first measurement of all five tiers found tier 1 far out (Directorate 1 won 98 % v Expedition 1); army caps per pairing fixed it. Final table: all 30 pairings of tiers 1-5 between 38 and 62 % over
Rust Belt and Glass Coast, all 16 ladder steps in order. Twelve rows on other maps and layout 2 got their own caps.
Checks: suites on the cluster (Sim 2176, Scripting 1739 after one re-pin, AI 572, Tools 188, Net 203, Llm 237 passed; Game 3011 passed, 27 art and sound tests need LFS files); campaign walks 240 rows, tiers 1-3 all won; Windows CI on the branch;
docs/balance/s70_session.md.
**Decisions:** D-440..D-442. **Questions:** Q-s70-1..3.
**Helpers:** none. **Problems / notes:** about 28 000 games in 9 h on 7 Pis and prince; huntsman still offline; LFS files pushed from the cloud box worked for the first time.
**Next session should:** HANDOFF "Start here".

## Session 71 · 2026-12-23 to 2026-12-24 (the other eight types; ore fields in the ground)
**Outcome:** the owner liked the four pilot units and held 1.0 for the other eight types: Shore Battery, Flak Half-track, Listening Gallery, Storm Dirigible, Dowser Mast, Long Sling Rig, Geophone Post, Breacher (M22-01..06), with sprites,
Archive entries, sounds, tooltips, a detection outline, campaign rewards and Field Manual pages (156 pages). Each AI uses its types only where they do no harm (D-446). All 24 rows of tiers 2-5 are in 35-65 % on layout 1.
Mid-session request: the ore fields are now drawn as part of the ground on all four biomes (M22-07, D-447). Found: tiers 4-5 on layout 2 are far out (Authority v Expedition 87 % and 76 %), with or without the new types (M22-08).
Checks: Windows CI green; campaign walks 240 rows, tiers 1-3 all won; old games identical with the AI not using the types; both features looked at in the running game; docs/balance/s71_session.md.
**Decisions:** D-443..D-448; the owner accepted all of them (D-448).
**Problems / notes:** huntsman still offline; the laptop link dropped near the end; the layout-2 rows were read from the cluster afterwards.
**Next session should:** HANDOFF "Start here".

## Session 72 · 2026-12-24 (the Zoned map style)
**Outcome:** M22-08 done at the owner's request, before the release candidate. Eight AI pairings on the opt-in map style "Zoned" were outside 35-65 % at tiers 3-5 (10-87 %; three of them found by measuring the rows nobody had); eight settings in the
layout-2 matchup tables bring them to 45-56 % on 240-288 fresh games each. In the seven cross-tier pairings measured the higher tier wins, except Left Behind 4 v Authority 3, which is level. Classic maps and campaigns unchanged. PR #165.
Checks: AI data and table tests; Windows CI; docs/balance/s72_zoned.md.
**Decisions:** D-449, D-450 (the owner accepted it). **Questions:** none open.
**Problems / notes:** a 32-game screen read 58 % and 256 fresh games 70 %; confirm every pick on new seeds.
**Next session should:** HANDOFF "Start here".

## Session 73 · 2026-12-24 → 2026-12-25 (the AI uses everything; leftovers closed)
**Outcome:** M23 done, all of the owner's list. The AI of skirmish and LAN tiers 2-5 builds and uses the 17 units and 13 structures it never touched (engineers, transports, scouts, clean-up trucks, Tow, Divers, Bore; Seismograph, Searchlight, coast
guns and so on). Mountains and Ash Plains at tiers 4-5 are contests again (the Expedition lost 83-100 % there). AI sides no longer freeze with or without money. Expedition 1, 6 and 12 land the Command Ship after 3:00; Left Behind 11's walk home; attack
waves of missions get their own zones; four menu fixes looked at in the running game; 14 new radio lines. PR #167.
Checks: full suites on the cluster and Windows CI; campaign walks of tiers 1-3 all won; balance table docs/balance/s73_session.md.
**Decisions:** D-451 to D-455. **Questions:** Q-s73-1 (Directorate v Expedition draws), Q-s73-2 (assumed values).
**Problems / notes:** two projects using the cluster swapped files through one temp name in kjob.py (fixed); a hand-copied archive was corrupt (one run thrown away).
**Next session should:** HANDOFF "Start here".

## Session 74 · 2026-12-25 (surrender, walls, the whole tech tree, faster ore)
**Outcome:** M24 done, the owner's four wishes. A beaten AI surrenders in skirmish and LAN games. The AI of tiers 2-5 on generated maps builds walls, gates and Bunker Walls, researches most of its upgrades (the Expedition had never researched one) and turns its Hatch into a Bore Head. Mined-out ore
comes back after 5 instead of 20 minutes. 22 pairings retuned afterwards; Expedition 4 eased at tier 3. PR #168.
Checks: all suites in Windows CI; campaign walks of tiers 1-3 all won; about 640 games for the surrender rule and 9 000 for the balance, docs/balance/s74_session.md.
**Decisions:** D-456 to D-460. **Questions:** Q-s74-1 (assumed numbers), Q-s74-2 (hand-made maps).
**Problems / notes:** a scheduling deadlock on the cluster cost 25 minutes (HANDOFF lessons); a save/load gap in the new wall planner was found by the save test and fixed before landing.
**Next session should:** HANDOFF "Start here".
