# BACKLOG — everything promised, parked or reworded and not done (built in session 43, 2026-11-25)

**Why this exists.** The owner asked (s43) for every leftover, not only the session-43 audit's 53 open items (all LOW): "these are not small issues,
some of them are fundamental parts of gameplay and unit mechanics." A read-only sweep of all 43 sessions (SESSION_LOG + archive, HANDOFF,
DECISIONS, OPEN_QUESTIONS, ROADMAP, design/*, the s18 and s43 audits, balance/*, USER_CHECKS, code TODO/PENDING/Skip, data TODO comments)
found 108 items. Each row was checked against the code; ids here (M-, C-, A-, U-, V-, N-, T-, B-, O-) are the work ids for ROADMAP M16.
The s43 audit ids (e.g. SIMECON-07) are kept in each row so the audit README §5 links here.

**Severity is not size.** The audit rated many of these LOW because a player rarely meets them in one match; several are whole mechanics
(M-01..M-09, M-13, M-15, U-05, C-02..C-04). Treat this list as the main work of the next sessions.

## Status after session 69 (2026-12-23)
B-09 and B-10 done (D-436, D-437): the Left Behind ladder is in order (4 v 3 60 %, 5 v 4 68 %, 5 v 3 76 %) and all twelve pairings of tiers 4 and 5 are in 35-65 % over two maps
(256 games a row). Not run: Mountains, Ash Plains and layout 2 at these tiers.

## Status after session 68 (2026-12-22)
B-10: tier-5 pairings 35-65 % in a 16-24 game sample after roster_mix (D-434); needs a 256-game check (M20-06). B-09 (Left Behind tiers 4-5) still open.

## Status after session 66 (2026-12-17)
Done on integ-s66 (D-405..D-417): M-19 (D-407); M-28 for the sim scans (D-409; the revealed-cells cache and FOLLOWUP-09 not done); A-10 (rerun
closed, D-413); A-11 (AI base sites, D-408; the Directorate siege knob and the LB v Exp loss tables not built); U-13 (wave 6, D-412); V-01 (code and
72 lines and 72 rendered files, D-410); V-07 (D-413). The dir_11b Tanker Run capture (D-411, Q-C03-1) is built. The balance pass is done (D-415..D-417; open findings B-09, B-10). Still open:
the owner checks (M9-15, M7-14, M10-27), and every row not struck above.

## Status after session 44 (2026-11-25)
Done on main (D-317..D-322): B-00; M-01..M-18 (M-14 overlay, M-16 rule, M-13 already worked), M-20..M-26 (M-26 three off-by-ones), A-02, A-03,
U-05, U-11, C-08, C-09, O-04, O-05, O-06, B-06, B-07, T-08/A-04 (closed under D-310), M-19 (kept, D-319), A-06 (parked). O-09: 16 of 17 briefings
were already telegram style; tut_01 stays plain (assumed). T-04 not applied (D-321). AI naval use (Drydock, heavy ships, Minelayer) added, off by default (D-323).
Still open: everything else below, including the correctness wave rows not listed here, the art wave, and the owner-only tests (O-01..O-03, O-08, O-10).

## Status after session 45 (2026-11-25)
Done on integ-s45, landed by the session 45 PR (D-324..D-327): M-27, M-30, M-31 (Salvo Array and Carrier hangar comments; exit cells kept), C-01, C-05, C-06 (park-only Rig; KeepAlive
needs a sim hook, later), C-07, C-10, U-01..U-04, U-07..U-10, U-14, V-03, V-04, V-05, V-06, N-01..N-05, T-01..T-03, T-05..T-07 (T-06: ArchiveProgress
TODO and ComingLater removed; SuperweaponManager PENDING and ExitNotImplemented kept, still used). New: B-08 `damage_taken_permille` attribute;
the Repair Hover list fix (D-325). Waiting: U-06 (Q-91), T-04 (D-321), balance gate (Q-93).

## Status after session 46 (2026-11-26)
Done on integ-s46 (D-328..D-330): U-06 (Alt-modifier bindings, Laptop keys preset), C-07 voiced line (lb2.radio.start re-voiced), the balance gate
after the mechanics wave (D-330: D-305 met on 512 games, campaign sweep 45/45; dir_02 tier 5 retuned). Still open: everything else below; the Field
Manual PDF needs a rebuild for the new Marine and Glide Tank costs; T-04 (D-321); C-06 KeepAlive hook; owner tests O-01..O-03, O-08, O-10.

## Status after session 47 (2026-11-26)
Done on integ-s47 (D-331..D-338): C-06 (Player.KeepAlive; exp_02/03/04 reserve buildings removed), M-28 for AcquireTarget only (start-of-tick spatial
index, about 30 % faster in a 900-unit test, no hash moved; splash and sonar/stealth/blackout/aura scans still walk all slots, row kept open as M-28b),
U-12 (tech-tree viewer on `/` and the pause menu; three drill missions with medals), U-13 (15 of about 70 QoL items; the rest remain), A-08 (counter_minutes
holds, YOUR ORDERS status, fight detail, `--random-counters`), A-09 (design only: docs/design/23_llm_build_plan.md), C-02 (outline docs/design/22 and the pilot
auth_07; 31 missions remain, C-12), A-06 (layout-2 data keys and plan docs/balance/s47_layout2_plan.md; tuning in progress). Field Manual rebuilt
(Marine 130, Glide Tank 900). New rows: T-11, T-12, C-12, M-28b. Still open: everything else below.

## Status after session 48 (2026-11-28)
Done on integ-s48 (D-340..D-344): B-01 f1 (per-map balance, landed by PR #131; further screens no change, Q-101); C-12 wave 1 (act 1 of all four
campaigns: auth_05, auth_06, dir_05, dir_06, lb_05, lb_06, exp_05, exp_06; maps rustbelt_mill and tern_point; pars from sweep sw48b; 23 missions
remain); the Q-94 upgrade gate; M-28b (splash, stealth, blackout, sonar on a live index; aura recompute stays, measured 0.017 ms/tick);
T-11 (resolve_rules key list current, `--strict`); Field Manual rebuilt (Rust Belt sea edge, "Ash resist" on unit pages). T-12: the test-side
fix failed on Windows CI (it also broke the handshake test) and was reverted; still open. New: Q-100 (lb_06 goal), Q-101 (balance aim).

## Status after session 49 (2026-11-29)
Done on integ-s49 (D-345..D-347, PR #133): C-12 waves A/B: map annex_foothills and the 23 remaining missions (acts 2-4 of all four campaigns;
every campaign has 12 missions); Q5 b reward upgrades gated on their reward missions; campaign lists, stills and `next` in play order; Q-100 via an
opt-in salvage counter (Player.TrackSalvage / Player.Salvaged; lb_06 goal 800 salvage). Open: C-12 sweep and tier tuning (pars are placeholders),
C-03 choice-point alternatives, C-04 co-op; A-06 layout 2 (R0 read: Directorate dominates; S1/I1 screens l2v unread); T-12; everything else below.

## Status after session 50 (2026-11-29)
Done on integ-s50 (D-348..D-350): C-12 sweep and tuning (sw49/sw50: pars for every new mission, tier-5 retune; bot-deterministic missions at the
hardest winnable setting, D-349; exp_07/09/12 tier 5 needs an owner play-check); A-06 layout 2: S1 dropped, I1 kept, width keys and
`main_dist_sea`, candidate F1 (D-350) decide running. Open: F1 landing, layout-2 Directorate v Expedition (~80), C-03, C-04, T-12; new note:
auth_10 tier-5 raid squads above ~30 units raise a Lua error (left at the original sizes).

## Status after sessions 63-64 (2026-12-13)
s63: LAN fixes from a two-window test on the cluster (D-397); O-01 down to the Windows Firewall prompt, Wi-Fi and co-op; O-03: the voice path works on
Linux, the log from the owner's PC is still needed. s64: the s62 follow-up on the Expedition ladder is done (D-399, navy-free tiers 1-2 only against
the Authority); the low-tier Left Behind is left as it is (D-399). Before 1.0 (owner, s64): see HANDOFF "Start here".

## Status after session 62 (2026-12-06)
B-04 done as the owner's global compromise (D-396): `build_repertoire` in faction tier tables; Expedition tiers 1-2 build no early navy, caps 12/16.
New follow-ups: the Expedition tier ladder (3 v 2 41 %), the Left Behind at tiers 1-2 (loses 83-93 % to the Expedition).

## Status after session 61 (2026-12-06)
B-01 Left Behind v Expedition: in band on fresh seeds, no table (D-393). B-04 measured: the Expedition AI wins some games v every faction at tier 1
(13 % v the Authority pooled), no data lever closes the gap, a code fix is open (D-394). Stale rows closed (M15-04, V-03, O-04..O-07, O-11/T-10, B-03, B-05..B-07).
Owner answers (s61, D-395): O-08 approved, O-09 tut_01 telegram (done), O-10 computed pars kept, B-02 folded into B-01.

## Status after sessions 59-60 (2026-12-04)
Done on integ-s59 (PR #145): A-09 complete, 22 openers, none parked (D-383); commander follow-ups (D-386); U-13 wave 5, the front-end list is done (D-387);
B-01 baselines on both layouts and two layout-1 tables (D-384, confirmed s60 D-389); B-03 draws measured (D-385). Done on integ-s60: B-03 reseed on every
24 000 ticks (D-391); the easier-tier tip is a setting, off (D-390); O-01 network half: headless LAN test across real machines (M9-16, D-392).
Open: B-01 Left Behind v Expedition, layout 2 Glass Coast and layout 1 Mountains (~62-63, check on 256 games first); O-01 game-window half (owner);
B-02, B-04/O-02, B-05, B-07/O-06, O-03, O-08, O-09, O-10, O-11 as listed below.

## Status after session 58 (2026-12-03)
Done on integ-s58: Sonnet habit arms (`ai commander --habits`); the strong anti-infantry habit cost 30 points, so counter mixes now follow the seen
enemy armour (D-379); the plan's value settled at +18.0 over 64 paired games (D-380); three parked openers ship, 21 in the menu (D-381); U-13 wave 4,
15 items (D-382). Open: Expedition early_superweapon (needs an AI change or a cheaper line); the hold habit's residual -5.5 (noise); PENDING
Q-s56-1 values; about 10 QoL candidates.

## Status after session 57 (2026-12-02)
Done on integ-s57: A-09 tuning (D-374 plan share-yield fix: every Expedition opener had lost 80-100 %; D-375: 18 openers in four factions ship,
4 parked; tempos screened; D-376 directive ablation and the Sonnet re-run: plan +7.8 paired, not yet beyond noise); `ai commander --faction-a/-b`
(D-377); U-13 wave 3, 15 items (D-378). Open: parked openers (Authority turtle_economy too strong, Directorate rush and radiation_siege, Expedition
superweapon); Sonnet's hold-at-home and strong-mix habits; PENDING Q-s56-1 values; about 25 QoL candidates.

## Status after session 55 (2026-11-30)
Done on integ-s55: PR #138 landed; T-14 (replay format 17: tier, choices, start tech; exact campaign replays; par fix in campaign starts);
biome-scoped matchup tables; skirmish Map style row + Field Manual note; MissionBot aircraft queue; C-04 design round (design 24, Q-107..Q-115
answered, D-364); layout-2 per-biome baseline l2b55 on the cluster. C-04-01..05 built (D-365); matchup tables reach faction tier tables and accept build levers (D-366); two biome tables shipped (D-367, every
layout-2 cell 40-60). Open: C-04-06 owner two-PC test; Field Manual pages for co-op; exp_11b tier-5 cliff re-probe now that the walk gets jets.

## Status after session 54 (2026-11-30)
Done on integ-s54: C-03 consequences (Mission.Chose, exp_12/exp_04 fleet, ending variants and an Archive entry as drafts), pars for four
alternatives, T-13 wall-clock asserts, full campaign sweep (no row moved). Open: owner approval of the ending drafts; Q-106; T-14 (a mission
replay reruns at tier 3 with no choices: the replay header carries neither the tier nor the choices, a pre-existing gap); C-04 co-op;
per-biome layout-2 cells.

## Status after session 53 (2026-11-29)
Done on integ-s53: integ-s51/s52 landed (PRs #135, #136); layout-2 Authority v Expedition table (D-357: 56 -> 48-50; all six layout-2 pairings
46-57); C-03 choice points: mechanism, eight alternatives, sweep sw53 (D-355, D-358); starts_with carryover (D-356); Field Manual Part V for
12-mission campaigns; decal timing test made stall-proof. Open: C-03 consequences (Q-103), C-04 co-op, per-biome layout-2 cells (Ash Auth v Exp
42.6, Ash Dir v LB 33.6), pars for the eight alternatives after play-checks.

## Status after session 51 (2026-11-29)
Done on integ-s51 (D-351, D-352): A-06 layout 2 F1 shipped (decide l2f1: five pairings 46-57); the resource-per-start check is reported for tuned
mains (D-352, map generation back to ~0.4 s); T-12 fixed (Net UDP/discovery/clock-jump tests on a virtual clock with iteration caps, discovery rate
limit reads time once per poll, Llm key-policy stub timeout 120 s; Windows CI green). auth_10 squad note: not reproduced (largest tier-5 squad is
32, the Reinforce/CreateGroup cap is 32; no squad exceeds it). Q-102 (a): layout + matchup AI tables (D-353) and
the Expedition v Directorate layout-2 table (D-354: Dir v Exp 77 -> 57, decide 52). Open: C-03, C-04.

## 0. Before any of it: the balance gate and the freeze
- **B-00 (first, small):** D-311 items 5-11 (production pause on a lost prerequisite, non-lethal Second Drift storm + no_build_threshold,
  Bore not a base, refused order keeps the queue, AI rebuild while broke, mop-up without respond_to_attacks, Directorate anti-air) live on
  `bal-s43` (test-green) but failed the 512-game gate on one pairing: Authority v Directorate 36.5 % pooled (s42 final 40.6 %). DirectorateAntiAir
  alone: no effect. Probes `aioff43` (bal-s43 with all AiFixes off) and `integ43` (integ-s43, neither branch) were running on the cluster at
  hand-off (k3s-cluster `claude/rts/s43/`, out `/work/out/<job>`; tally `/work/in/s41/tally41.py /work/out/<job> 0 31`). Read them first: they
  say whether the economy fixes, the AI fixes or earlier merges moved the pairing. Then land what passes; bisect the rest.
  **Result:** integ-s43 40.5 % (unchanged from s42), economy only 38.5 %, economy + AI 36.5 % — see HANDOFF step 1 for the bisect plan.
- **Freeze:** D-310 froze balance numbers. Most mechanics below change how matches play (mines, diver, depth charge, tether, breach, armour
  upgrades). Ask the owner for one decision that allows mechanic work under the freeze, with a full 512-game re-measure at the end of the
  mechanics wave (the D-305 finish line as the gate), instead of asking per item.

## Suggested order (sessions 44+)
1. **Session 44 opening (lead, one question batch):** B-00 result; the freeze decision above; build-or-drop for each "built later" mechanic
   (M-01..M-09, M-12, M-13, M-15); M-19 yard loop; M-20/M-22/M-25 intent; U-05 C&C habits; U-11 refinery name; C-08/C-09 campaign tiers;
   A-03 repair flip; O-04 licences; O-06 s43 assumptions; A-06 layout 2 finish-or-drop; C-02..C-04 campaign scope (later sessions).
2. **Mechanics wave (big; Sonnet/Opus helpers, sim + data + art + text per mechanic):** the s18 build-later list M-01..M-09, then M-10..M-18,
   M-20, M-22, M-25, M-26. Each mechanic: sim rule + data + AI use + tooltip/Archive text (remove the "cannot ... yet" lines in src/Game/Ui/Sidebar/TodayText.cs) +
   art if needed + tests + campaign check. Re-measure balance at the end (gate D-305).
3. **Correctness wave (Haiku/Sonnet, no outcome change):** M-21, M-23, M-24, M-27, M-30, M-31, C-05..C-07, C-10, A-02, U-01..U-04, U-06..U-10,
   U-14, V-06, N-01..N-05, T-01..T-08.
4. **Art wave (cluster):** V-03 (Expedition + Left Behind infantry; pilot method on main), C-01 ending slides (18), V-04/V-05.
5. **Later, own sessions:** M-28 sim spatial index (D-314); C-02 campaign expansion, C-03 choice points, C-04 co-op; A-06 layout 2;
   A-08/A-09 LLM commander; U-12/U-13 more QoL; B-01..B-03 deeper balance (needs the freeze lifted).

## 1. Mechanics / units (32 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~M-01~~ | Minelayer lays/sweeps sea mines | s18 item 26 (D-205), s19_text_changes.md "build later" 1; D-124 kept it ("cut last") | `TodayText.cs` exp_minelayer "cannot lay mines yet"; vehicles.toml:837 TODO M7-05; no mine type anywhere in src/Sim | L | yes: build or drop the unit (done; s65 T-08) |
| ~~M-02~~ | Combat Diver swims in deep water; sonar-picket counter | same, build-later 2 | infantry.toml:273 TODO M7-05; `TodayText` exp_diver "cannot swim yet"; foot units cannot enter Water | M | yes (done; s65 T-08) |
| ~~M-03~~ | Drydock produces / repairs heavy ships | same, build-later 3 | `TodayText` exp_drydock; buildings.toml:1194 comment promises repair; it is only a prerequisite (vehicles.toml:853,871,892) | M | yes (done; s65 T-08) |
| ~~M-04~~ | Second weapon slot: Destroyer depth charge + AA, Patrol Launch gun | build-later 4; design 07 §5 | vehicles.toml:746,801 TODO M7-05; no `secondary_weapon` key in src/Sim/Rules; `TodayText` exp_destroyer "no depth charge yet" | M | no (sim, hashes change) (done; s65 T-08) |
| ~~M-05~~ | Harpoon Wagon / Harpoon Post tether and slow the target | build-later 5 | warheads.toml:136 and vehicles.toml:444 "slow is a later sim hook"; `TodayText` lb_harpoon_wagon | M | yes (balance frozen D-310) (done; s65 T-08) |
| ~~M-06~~ | Grapple Hooks: brief wall breach; cap plunder after x1.5 | build-later 6; SIMECON-09 | upgrades.toml:141 "later sim hook"; `TodayText` lb_up_grapple "cannot breach walls yet"; Archive still promises it | M | yes (done; s65 T-08) |
| ~~M-07~~ | Salvage Rights raises wreck value, not only drain speed | build-later 7 | `TodayText` lb_up_salvage_rights "wreck's value is unchanged" | S | yes (done; s65 T-08) |
| ~~M-08~~ | Scrap Plate as a real armour change covering Rotor and Kite | build-later 9 | `TodayText` lb_up_scrap_plate "No armour change. Rotors and Kites are not covered" | S | yes (done; s65 T-08) |
| ~~M-09~~ | Patchwork true long-range repair (today 3 to 5 cells) | build-later 10 | `TodayText` lb_up_patchwork | S | yes (done; s65 T-08) |
| ~~M-10~~ | Expedition Provision Store stocked/unstocked supply (+10 / +5, `stock_intervals`) | ROSTER-LE-04; buildings.toml:982 TODO M7-06 | game.toml:70 "no behaviour yet"; store always gives +10 | S | yes (number) (done; s65 T-08) |
| ~~M-11~~ | `aura_targets` ignored for repair auras (Tinker, Mender heal every friendly vehicle incl. aircraft/allies) | ROSTER-LE-06 | s43 README: not changed; Effects.cs header "ignores AuraTargets" | S | yes (outcome) (done; s65 T-08) |
| ~~M-12~~ | Landing-craft/Skyhook bay repair (units inside heal slowly) | vehicles.toml:712 TODO M7-09 | no rules field, no `bay_repair` in src | S | yes (done; s65 T-08) |
| ~~M-13~~ | Hover harvester works Shallow cells | vehicles.toml:610 TODO M7-04 | HarvestMission has no Shallow handling | M | yes (done; s65 T-08) |
| ~~M-14~~ | Survey Hover "reveals ash richness" (view feature) | vehicles.toml:644 TODO M7-14 | no richness view code in src/Game | S | no (done; s65 T-08) |
| ~~M-15~~ | Landing Beacon delivered by landing craft/Skyhook to any soft cell; Pioneer/Diver build a beacon | design 07 §2.1; buildings.toml:1065, infantry.toml:261, vehicles.toml:933 | beacon is a normal structure-queue building; no airlift/beacon delivery code | M | no (done; s65 T-08) |
| ~~M-16~~ | Deploy Command Ship/Landing Depot only on a landing-coast cell | vehicles.toml:897 TODO M7-04 | comment says not enforced by data (verify against s18 item 16 fix) | S | no (done; s65 T-08) |
| ~~M-17~~ | Naval gunfire designating a ground cell | vehicles.toml:915 TODO M7-14 | comment only; no rule field | S | no (done; s65 T-08) |
| ~~M-18~~ | Surfaced vs submerged armour, dive timing, torpedoes | vehicles.toml:820 TODO M7-05 | comment still present; s18 item 14 fixed part (ship_light); torpedoes absent | S | no (done; s65 T-08) |
| ~~M-19~~ | Left Behind yard free-Gleaner loop (600 yard, free 600 harvester, 50 % refund) never decided | s18 §2.3; FOLLOWUP-02, SIMECON-05 | buildings.toml:675 `free_unit = "lb_gleaner"`; MinorRulesAuditTests pins it; no D-id says "keep" | S | yes (done s66, D-407) |
| ~~M-20~~ | `irradiated` tag has no consumer (Volunteer, Reactor Crawler) | ROSTER-AD-05 | no warhead sets `bonus_vs_irradiated_percent` | S | yes (done; s65 T-08) |
| ~~M-21~~ | `dir_up_mass_conscription` multiplies a build_time that is 0 | ROSTER-AD-03 | not changed (s43 README) | S | no (done; s65 T-08) |
| ~~M-22~~ | Flak Gun hurts own aircraft within 1 cell (`auth_he` hits_allies) | ROSTER-AD-07 | not changed | S | yes (outcome) (done; s65 T-08) |
| ~~M-23~~ | Cost-reducing upgrade finishing mid-build never refunds the difference | SIMECON-06 | not changed | S | no (done; s65 T-08) |
| ~~M-24~~ | LB rig finishes unpacking with the building store full and stays packed | SIMECON-07 | UnpackSiteOk does not check BuildingStoreFull | S | no (done; s65 T-08) |
| ~~M-25~~ | Ashfall resist: any resist 1..999 gives the same 1 damage (Lead Lining does nothing) | SIMECON-08 | not changed | S | yes (done; s65 T-08) |
| ~~M-26~~ | Unit at 0 HP acts one more tick; depth charge cannot aim at a just-fired sub; stealth timer off by one | SIMCOMBAT-04/05/06 | not changed | S | no (done; s65 T-08) |
| ~~M-27~~ | Saves have no integrity hash or end marker | SIMCORE-04 | not changed | S | no (done; s65 T-08) |
| ~~M-28~~ | Sim spatial index (acquire, splash, sonar/stealth/blackout scans, aura recompute, path-cache invalidation by ore depletion, linear path queue) | D-314, M15-09, FOLLOWUP-06..10 | `[ ]` M15-09; AcquireTarget indexed in s47 (cee4661); the other listed scans still walk all 4608 slots | L | no (own session, determinism risk) (done s66, D-409; two parts not done: a per-tick revealed-cells cache and FOLLOWUP-09, see D-409) |
| ~~M-28b~~ | Live-position index for the scans M-28 left out: splash, sonar, stealth, blackout, aura recompute (path-cache invalidation and the linear path queue stay as listed in M-28) | D-338 (2) | AcquireTarget uses the start-of-tick snapshot index (cee4661); these scans read live positions and still walk all 4608 slots | L | no (own session, determinism risk) (done; s65 T-08) |
| M-29 | D-311 items 5-11 landing (SIMECON-01..04, SIMCORE-03 sim half) | M15-04 `[~]`, HANDOFF checkpoint | on `bal-s43` / `wp/a43-simB`, not on integ-s43 (no_build_threshold 64, no QueueStamp) | M | yes: land only if bal43 stays inside D-305; assumed Second Drift threshold 24 |
| ~~M-30~~ | `techs.toml` and `terrain.toml` still headed "placeholder fixture" and `test_armor_up`, `test_unlock_turret` unused | ROSTER-AD-09 | not changed | S | no (done; s65 T-08) |
| ~~M-31~~ | Stale TODO text in data that may already be built: Salvo Array "12 missiles over 6 s" (buildings.toml:1225), Carrier hangar (vehicles.toml:876), exit cells (buildings.toml:1031,1114) | data TODO M7-xx | verify, then delete the comments | S | no (done; s65 T-08) |

## 2. Campaign / missions (12 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~C-01~~ | 18 ending slides have no pictures (dark fallback panel) | s18 game-screens.md:80; CAMPAIGN-07 | `data/images/endings/` does not exist (only `stills/`); EndingScreen.cs:97 | M (art) | yes (style) (done; s65 T-08) |
| C-02 | Campaign length: D-030 says 10-12 missions per faction; 4 per faction + tutorial built | design 12 §1 "M8b later expansion" | data/missions has 17 folders; no M8b line in ROADMAP | L | yes |
| C-03 | Two-way choice points that rejoin the spine (D-030) | design 12 §3.6 "not used in the slice (Q-D)" | no choice mechanism in data/campaigns/*.toml | L | yes |
| C-04 | Co-op campaign over LAN | Q-M9-n, design 20 §4.14 "possible later milestone" | no co-op code | L | yes |
| ~~C-05~~ | Bonus/objective for firing the Second Drift (lb_04) and Sunrise detection | s12_owner_review.md #4, #6, "API ideas (later)" | no superweapon-fired trigger in MissionApiContract; dir_04 detects the shot by the target dying | S | no (done; s65 T-08) |
| ~~C-06~~ | Mission API ideas: keep an enemy team alive without a hidden reserve building; `Reinforce.Rig` park-only | s12_owner_review.md "API ideas (later)" | not in docs/missions/api.md | S | no (done; s65 T-08) |
| ~~C-07~~ | lb_02 objective says train slingers; script only checks Garage Rig + Lookout | CAMPAIGN-04 | not changed | S | no (done; s65 T-08) |
| ~~C-08~~ | lb_03 tier 5 is easier than tier 4 (ColumnDelay {4800,4600,4400,3800,4300}, riflemen {5,6,7,8,7}) | CAMPAIGN-05 | lb_03 mission.lua:59,92 | S | yes (campaign sweep D-222) (done; s65 T-08) |
| ~~C-09~~ | Mission AI scales with difficulty only in auth_04, exp_04, lb_04; dir_04 finale has no `AI.SetTier` | CAMPAIGN-06 | grep AI.SetTier in data/missions: 3 hits | S | yes (done; s65 T-08) |
| ~~C-10~~ | dir_04 zone and actor-tag names clash (`head`, `device`, `west_post`) | CAMPAIGN-08 | not changed | S | no (done; s65 T-08) |
| C-11 | Telegram-style briefings and STOP field notes: both kept pending the owner's pick | D-284, ROADMAP M11-31 | docs/reviews/2026-11-19_text_audit.md holds both styles | S | yes |
| ~~C-12~~ | The 31 remaining expansion missions (32 in the outline minus the auth_07 pilot): build in waves per docs/design/22 §5 (act 1 of all four factions first, then acts 2, 3, 4) | C-02, D-333, D-337 | docs/design/22 outline and the auth_07 pilot only | L | yes (owner reviews each wave) (done; s65 T-08) |

## 3. AI (11 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| A-01 | AI-01 income-stall rebuild, AI-02 mop-up decoupled from `respond_to_attacks`, ROSTER-AD-06 Directorate anti-air | D-311 items 9-11 | commits 61bd8c48, 65f1aa94, 76550986 only on `wp/a43-ai`/`bal-s43`; same landing gate as M-29 | M | yes (re-measure) |
| ~~A-02~~ | AI-03 `focus_fire` inert for Authority/Directorate/Left Behind; AI-04 tier behaviour keyed on tier number in code, not data; AI-05 inert shipped keys (`retreat_ratio_pct`, `unit_reserve`, ...); AI-06 malformed `difficulty.toml` swallowed silently | s43 README lists "fixed" | no A43 commit for any; difficulty.toml:40-44 still documents the inert keys | M | yes (changes AI play) (done; s65 T-08) |
| ~~A-03~~ | RepairManager toggles repair every 4 decisions under fire (AI-09) | s18; FOLLOWUP-03 | `AiStallAuditTests.cs:214` `Skip = "S18 AI-09: awaiting owner decision"`; no D-id | S | yes (done; s65 T-08) |
| ~~A-04~~ | "Recruit AI wiped two openings at 4-5 min" hand check | s22_balance_options row 13; M13-13 `[~]`; FOLLOWUP-04 | no later doc closes it | S | yes (or close by D-310) (done; s65 T-08) |
| A-05 | `stuck_recovery` (D-301) and `wave_reinforce_ticks` / `wave_search` (D-302) built, off | D-309, D-302 | `game.toml [movement] stuck_recovery = 0`; keys unset | S | decided off; keep as option-only |
| A-06 | Map layout 2 (all four biomes) built, off by default; table far from fair (Auth v LB 84-89 %, Dir v Exp 86 %) | D-196, ROADMAP M12-07..12 | `MapGenerator.CurrentLayout = 1`; the three owner blockers unmet | L | yes: finish or drop |
| A-07 | Map stamps (ruins, groves, craters) generator pass off by default, lobby switch only | M12-13 | `Stamps` is a lobby opt-in | S | no |
| ~~A-08~~ | LLM commander directives that matter: timed orders, counter-building, split armies, richer feedback | D-161, design 15 (Raid, AttackAt, ExpandTo, Reserve exist; no strength gain, D-285) | doc says "nothing decided"; ladders equal the random control | L | yes (done; s65 T-08) |
| ~~A-09~~ | LLM-chosen build plan ("new design round, later") | D-286 alternatives | no design doc | L | yes (done; s65 T-08) |
| ~~A-10~~ | M5-14 model rerun on the guarded build (qwen3:30b job cm36); real-API (gpt) run waits for the owner's key (D-257) | ROADMAP M5-14 "Open" | no result file after s37 | M | yes (key) (done s66, D-413) |
| ~~A-11~~ | Directorate-only `siege percent` knob; 1-wide corridors between AI buildings still jam head-on (M13-40); LB v Exp loss tables (M13-22) | s15_siege "Open / next"; M13-40; s23_probes "Open" | not added; balance frozen | M | yes (done s66, D-408 and D-416 for the corridor half; the Directorate siege knob and the LB v Exp loss tables are not built) |

## 4. UI / UX (14 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~U-01~~ | Hotkey letters hard-coded in captions "Dive (D)", "Surface (D)", "PACK RIG (K)" (GAMEUI-09) | s43 audit: open | UiText.cs:153-154 still literal | S | no (done; s65 T-08) |
| ~~U-02~~ | Silent selection actions: `C` with no army clears selection, Ctrl+n gives no message (GAMEUI-11) | s43 audit: open | no A43-GAMEUI-11 commit | S | no (done; s65 T-08) |
| ~~U-03~~ | Save/autosave failure toast unwrapped, raw exception text (GAMEUI-08) | s43 not changed | | S | no (done; s65 T-08) |
| ~~U-04~~ | Esc on Game Over exits to menu with no confirm (GAMEUI-10) | s43 not changed | | S | no (done; s65 T-08) |
| ~~U-05~~ | C&C/StarCraft habit gaps: no structure control groups, Shift+number semantics, Shift+right-click on enemy replaces queue (GAMEUI-12) | s43 not changed | | M | yes (done; s65 T-08) |
| ~~U-06~~ | Cameo hotkeys default to the numpad only; no laptop preset (GAMEUI-13) | s43 not changed | GameKeys.cs:103 | S | no (done; s65 T-08) |
| ~~U-07~~ | Resized window not remembered; sizes up to 2560x1440 offered on any desktop (GAMESYS-03) | s43 not changed | no ClientSizeChanged handler in src | S | no (done; s65 T-08) |
| ~~U-08~~ | One bad value in `campaign_<faction>.toml` resets all campaign progress with no notice (GAMESYS-04) | s43 not changed | | S | no (done; s65 T-08) |
| ~~U-09~~ | End-of-match graphs lost after a load (GAMESYS-07) | s43 not changed | StatsSampler not in the save | M (save format) | no (done; s65 T-08) |
| ~~U-10~~ | Atomic writes never flushed to disk (GAMESYS-08) | s43 not changed | no `Flush(true)` in src | S | no (done; s65 T-08) |
| ~~U-11~~ | Authority refinery called "Ashfall Refinery" in Archive/manual/README, "Refinery" in tutorial and tips (TEXT-08) | s43 not changed | | S | yes (name) (done; s65 T-08) |
| ~~U-12~~ | In-game tech-tree viewer; drill missions with medals | s18 README §3 top-12 #12 | no TechTree or Drill code in src/Game | M | yes (done; s65 T-08) |
| ~~U-13~~ | About 70 of about 100 s18 QoL candidates unbuilt (only top-12 and the s43 20 are done) | wave1/qol-cnc.md, qol-modern.md | D-313 built 20; rest unscreened | L | yes (pick) (wave 6 done s66, D-412; the remaining candidates need sim commands or owner product choices) |
| ~~U-14~~ | GAMESYS-05 menu polls `SaveCatalog.Newest()` every 2 s and opens every save header; per-frame allocation half was fixed | s43 audit: open | only FOLLOWUP-11/12 commits | S | no (done; s65 T-08) |

## 5. Audio / voice / art (8 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~V-01~~ | Unit voice barks (select/move acknowledgements) | D-214 "Piper barks later with M8-18"; D-234 Q-83 "unit barks after the SFX picks" | sounds.toml `unit_select`/`move_ack` are click samples; no unit voice folder (data/audio/voice has 12 leader/instructor dirs) | M | no (approved order) (done s66, D-410; 72 files rendered) |
| V-02 | Radio voice silent on the owner's PC | M10-27 `[~]`, D-285 | diagnostics only; root cause waits for the owner's log | S | yes (owner log) |
| ~~V-03~~ | ~~Expedition + Left Behind infantry art pass (11 units)~~ done s45: 11 sheets rendered on the cluster and landed (6ee64d1); the stopped helper was an earlier attempt | M15-11 `[ ]` | helper stopped by a safeguard; work uncommitted in cloud `/home/claude/wt/infB` only | M | no (done; s65 T-08) |
| ~~V-04~~ | Art gaps from design 18 that were never built: tread-mark decals, debris chunks, effect budget/priority cap, cloud shadows, road junction/end-cap pieces, water shimmer, additive glow | design 18 §3 (most marked "no pick") | no hits for tread/junction/shimmer/cloud shadow in src; Debris only as props | M | yes (taste) (done; s65 T-08) |
| ~~V-05~~ | Per-vehicle FX anchors (muzzle, dust) wait for "the next art pass that opens the vehicle scripts" | M10-06b, D-274 | not done | M | no (done; s65 T-08) |
| ~~V-06~~ | `PlayVoice` decodes an OGG on the game thread every call, no voice limiter; `Song` never disposed (GAMESYS-06) | s43 not changed | | S | no (done; s65 T-08) |
| ~~V-07~~ | Generated SFX licence "CC0 (ASSUMED, M3-INT: owner to confirm)" | CREDITS.md:34 | still assumed | S | yes (done s66, D-413) |
| V-08 | Ending-slide art | see C-01 | | | |

## 6. LAN / net (5 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~N-01~~ | Chat kept in replays (Q-M9-g, Q-74 "at the next replay format bump") | D-110/D-222; ROADMAP M9-15 | `LanSession.cs:491` PENDING Q-M9-g-replay; replay format went to 14 in s43 with no chat block; no chat in src/Sim/Replay | M | no (decided) (done; s65 T-08) |
| ~~N-02~~ | Pending peers never expire; any 0x52 datagram creates one (NETLLM-07) | s43 not changed | UdpTransport MaxPending 16 | S | no (done; s65 T-08) |
| ~~N-03~~ | Hello after match start never answered (NETLLM-08) | s43 not changed | | S | no (done; s65 T-08) |
| ~~N-04~~ | Discovery responder answers any source, 6x amplification, leaks Windows user name (NETLLM-09) | s43 not changed | | S | no (done; s65 T-08) |
| ~~N-05~~ | Repeated "Continue" after a desync writes unlimited report folders (NETLLM-10) | s43 not changed | | S | no (done; s65 T-08) |

## 7. Tools / CI / repo (12 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| ~~T-01~~ | `UnknownSourcesAreReported` still `[Fact(Skip=...)]` though PROVENANCE has 0 unknown (REPO-05, open) | s43 | AudioProvenanceTests.cs:120 | S | no (done; s65 T-08) |
| ~~T-02~~ | Skip census: 4 `[ProbeFact]` env-gated tests; tests that cannot fail (REPO-06) | s43 not changed | | S | no (done; s65 T-08) |
| ~~T-03~~ | CI runs only on push/PR to main; branch pushes and bot PRs get no run (REPO-07); HANDOFF s38 "no Windows CI since Nov 12" never explained | s43 not changed | ci.yml triggers | S | no (done; s65 T-08) |
| T-04 | Large binaries not in LFS: Field Manual PDF 38.6 MB, voice ogg, skins, portraits (REPO-08) | s43 not changed | .gitattributes | S | yes (history rewrite) |
| ~~T-05~~ | Hard-coded `/home/claude/...` paths in art tools (REPO-09) | s43 not changed | build_infantry.py:37, wz_tracks.py:19, auth_tank_wz.py:30, terrain_sheet.py:7 | S | no (done; s65 T-08) |
| ~~T-06~~ | Stale comments: `ArchiveProgress.cs:48` TODO M3-17 (wired in CampaignService), `SuperweaponManager.cs:18` PENDING M3-21 (done), `MainMenuModel.ComingLater` unused, `Cli.cs` ExitNotImplemented dead, ROADMAP:273 M12-12b "Open" (FOLLOWUP-05) | s43 | grep | S | no (done; s65 T-08) |
| ~~T-07~~ | Booklet builder keeps "This part is not built yet" fallback pages | tools/booklet/full/book.py:26, part3_factions.py:22 | harmless guards | S | no (done; s65 T-08) |
| ~~T-08~~ | Fourteen ROADMAP `[~]` rows (M4-16, M7-14, M13-13/16/19/22/23/26/28/29/37, M15-04 ...) never closed after D-310 freeze | ROADMAP | text says "laptop series pending" | S | yes (close by decision) (done; s65 T-08) |
| T-09 | (done s43) README §5 accounting corrected | s43 README | fixed at wrap-up | S | no |
| ~~T-10~~ | ~~Branches `integ-s40/41/42` still to delete~~ done: same as O-11 | HANDOFF | | S | yes (done; s65 T-08) |
| ~~T-11~~ | Booklet `resolve_rules.py` has a stale key list: the s47 Field Manual rebuild reports 34 unknown keys | s47 booklet rebuild (abf9b4e) | tools/booklet resolve_rules.py own key list | S | no (done; s65 T-08) |
| ~~T-12~~ | ~~Flaky `Net.Tests` UDP and discovery tests on the Windows runner~~ done s51: wall-clock deadlines in tests stalled on the loaded runner; virtual clock + iteration caps | s47 CI | Windows CI only; no repro on Linux | S | no (done; s65 T-08) |

## 8. Balance follow-ups (10 rows)
| id | what | where parked | evidence still not done | size | owner? |
|---|---|---|---|---|---|
| B-01 | 24-row 35-65 % goal "stays as later work" | D-310 | Ash Auth v Dir 23.6 %, Rust Auth v LB 75.1 % (docs/balance/s42_balance.md); s66: shipped table re-measured, 24 of 24 in band; 23 of 24 after A-11 (D-416); new rows B-09/B-10 below | L | yes (new decision to unfreeze) |
| ~~B-02~~ | ~~Per-map causes: Auth v Dir Ash 13 %, Dir v LB Rust 20 %, Dir v Exp Glass 18 % (s39 numbers)~~ folded into B-01 s61 (D-395) | M13-37, Q-87 (c) "24 per-map rows later" | ROADMAP M13-37 "Still open" | L | yes (done; s65 T-08) |
| ~~B-03~~ | ~~Late-game draws 15.4 % (Glass Coast ore exhaustion), income freezes~~ done s60: reseed on every 24 000 ticks (D-391) | M13-23, M13-40 | s38 "no change" | M | yes (done; s65 T-08) |
| ~~B-04~~ | ~~M7-14 acceptance: Expedition AI never wins at tier 1 v Authority; §6 bullet 1 — s61: AI wins 6-27 % per map at tier 1 v the Authority; no data lever helps; code work (D-394)~~ done s62 (D-396): navy-free order at tiers 1-2, v the Authority T1 27 %, T2 60 %; costs: Left Behind rows, Expedition 3 v 2 41 % | ROADMAP M7-14 `[ ]` | s38 note | M | yes (done; s65 T-08) |
| ~~B-05~~ | ~~Authority tier 5 v 1 at 72-76 % (90 % target dropped D-298)~~ closed by D-298 (90 % target dropped) | M4-16 `[~]` | closed by decision, row still open | S | no (done; s65 T-08) |
| ~~B-06~~ | ~~Glass Coast field density decision (Q-70)~~ done s44 | D-208 | superseded by D-294? not stated | S | yes (done; s65 T-08) |
| ~~B-07~~ | ~~"assumed, confirm" balance numbers: D-290..D-294, D-304, D-306..D-309, D-311 (Second Drift 24)~~ done s44 | USER_CHECKS s39-s43 | D-310 froze without per-item confirm | S | yes (done; s65 T-08) |
| B-08 | s18 §2.3 residue: tier-1 defences outranged; Salvo Array and Recruit-AI hand check — s61: Salvo Array charge already cut 7200 -> 4800 (D-223); the rest is a hand check | s18 README | verify only | S | yes |
| ~~B-09~~ | ~~Left Behind ladder at tiers 4-5: tier 3 beats tier 4 (67 %) and tier 5 loses to tier 4 (77 %); needs a code lever (LeftBehindTactics tier caps)~~ done s69 (D-436) | s66_session.md §5 | found s66, not fixed | M | no |
| ~~B-10~~ | ~~Tier-5 pairings across factions never tuned (Directorate v Expedition about 20 %, Authority v Left Behind 78 %); draws up to 34 % for Authority v Directorate~~ done s69 (D-437) | s66_session.md §5 | found s66, not fixed | L | yes (is tier 5 balance a goal?) |

## 9. Owner-only tests / decisions (11 rows)
| id | what | source | status | size | owner? |
|---|---|---|---|---|---|
| O-01 | Two-PC LAN test and a Wi-Fi test | M9-15 `[ ]` | never run | S | yes |
| O-02 | Expedition play-test (M7-14 acceptance) | M7-14 | never run | S | yes |
| O-03 | Radio voice log for M10-27 | HANDOFF | waiting | S | yes |
| ~~O-04~~ | ~~Reconcile D-033 (no CC BY-SA 3.0) with D-188 (0 A.D. props ship)~~ done s44 (see status after session 44) | LICENSING.md:55 OPEN | undecided | S | yes (done; s65 T-08) |
| ~~O-05~~ | ~~Confirm SFX CC0 assumption~~ done s44 | CREDITS.md:34 | assumed | S | yes (done; s65 T-08) |
| ~~O-06~~ | ~~Confirm s43 assumptions: Second Drift 24, edge reinforcements keep block depth, QoL key defaults (Z, F, PageDown, comma, Insert, F11 ...), QOL-16 drag move, QOL-03 Alt+drag~~ done s44 (status after session 44) | HANDOFF checkpoint | assumed | S | yes (done; s65 T-08) |
| ~~O-07~~ | ~~Land or switch off D-311 items 5-11 after bal43~~ done s44: D-318 landed D-311 items 5-11 (B-00) | HANDOFF | waiting on cluster result | S | yes (done; s65 T-08) |
| ~~O-08~~ | ~~Approve art pass contact sheets (67 buildings, 24 vehicles, 11 infantry, terrain)~~ done s61: approved by the owner (D-395) | D-315 | merged, not reviewed | S | yes (done; s65 T-08) |
| ~~O-09~~ | ~~Pick briefing style (telegram vs plain)~~ done s61: tut_01 is a telegram too (D-395) | D-284 | open | S | yes (done; s65 T-08) |
| ~~O-10~~ | ~~Hand-set par times per mission (D-289 alternative)~~ closed s61: computed pars kept (D-395) | D-240 | deferred to play | S | yes (done; s65 T-08) |
| ~~O-11~~ | ~~Delete branches integ-s40/41/42~~ done: integ-s40/41/42 no longer on GitHub (checked s61) | HANDOFF | open | S | yes (done; s65 T-08) |
