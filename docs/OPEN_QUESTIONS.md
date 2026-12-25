# Open questions
🔴 blocks work · 🟡 needed soon · ⚪ later. Code waiting on one carries `// PENDING Q-xx`.
Context and trade-offs for every question are in `docs/research/00_SYNTHESIS.md` §2 and §4 and the
file cited after each question. Recommendations are the lead's, from the research.

## Open
- 🟡 Q-s73-1 · 2026-12-25 · Directorate v Expedition games that do not end (docs/balance/s73_session.md §4). After the fixes of D-454 about 24 % of tier 4-5 games on Glass Coast (the worst map) are undecided at 25 minutes and 4 % at 50. Options: (a) **leave
  it: a real game has no time limit, only our test has**; (b) `finish_beaten = 1`: an AI that is far ahead goes for the last buildings (Glass Coast: 15 instead of 19 of 80 undecided at 25 min); (c) the Expedition retreats later (no gain at
  25 min, 0 instead of 3 of 80 at 50, but Directorate 5 drops from 38 to 28 %); (d) a beaten AI surrenders (not built, not measured). Recommendation: (a), or (b) if AI games you watch drag on.
- 🟡 Q-s73-2 · 2026-12-25 · Values the lead chose in session 73: the AI's spending share for support crews (5-8 %) and what it leaves out (walls, gates, bunkers, Bore Head, tier 1) (D-452); no Expedition fleet on Mountains and Ash Plains (D-453); the 90 s and
  5 min before a broke side goes all in (D-454); the 3:00 landing window and the walk-home wording (D-455). Recommendation: keep.

Assumptions to confirm (session 66, D-406..D-417). Recommendation for each: keep. **Confirmed by the owner in session 67 (D-418): all eleven as recommended.**
- Q-s66-1 · 2026-12-16 · Developer-note key Ctrl+F1 (F1, every F-key and backquote are bound). Recommendation: keep → D-406.
- Q-s66-2 · 2026-12-16 · M-19 refund rule: a building with a free unit pays at most its price less that unit's price on sale (`Simulation.SellRefund`). Recommendation: keep → D-407.
- Q-s66-3 · 2026-12-16 · A-11 Expedition exception: the Expedition tries two free cells, then its pre-s66 one-cell rule, never a touching site (scope widened in Q-s66-8). Recommendation: keep → D-408, D-416.
- Q-s66-4 · 2026-12-16 · Unit voice barks: the 72 lines and voices, to be checked by ear. Recommendation: keep → D-410.
- Q-s66-5 · 2026-12-16 · dir_11b Tanker Run capture: 3 Sappers, 300 ticks, a 9-cell destroyer check, at most two tankers, and the text. Recommendation: keep → D-411.
- Q-s66-6 · 2026-12-16 · U-13 wave 6 pick and its defaults (docs/reviews/2026-12-16_s66_qol_pick.md). Recommendation: keep → D-412.
- Q-s66-7 · 2026-12-16 · Cluster node huntsman stays cordoned. Someone cordoned it at 23:34 after two unexplained restarts; the lead left it so. Recommendation: keep.
- Q-s66-8 · 2026-12-17 · A-11 scope: the gap-free rule for the Authority and the Directorate only (the Left Behind and the Expedition keep their old spacing). Recommendation: keep → D-416.
- Q-s66-9 · 2026-12-17 · Skirmish ladder tables: Left Behind tier 1 grown bags, tier 2 expansion at 6000, Directorate tiers 4-5 without respond_to_attacks (cost: tier-2 Left Behind v Directorate about 70 %). Recommendation: keep → D-415.
- Q-s66-10 · 2026-12-17 · No unit number changes; layout 2 stays off; the open ladder items wait for a later pass (Left Behind tiers 4-5 need a code lever; tier 5 across factions was never tuned). Options: (a) **ship 1.0 with them listed in the release notes**; (b) hold 1.0 for another balance pass. Recommendation: (a) → D-417.
- Q-s66-11 · 2026-12-17 · Unit barks licence: credited like the radio voices (Kokoro output, CC0). Recommendation: confirm.

## Answered
- ✅ Q-s72-1 · 2026-12-24 · Zoned maps: the Authority of tiers 4-5 holds money back against the Expedition: keep (D-450).
- ✅ Q-s71-1 · 2026-12-24 · Engine rules of the eight new types: keep both (D-448).
- ✅ Q-s71-2 · 2026-12-24 · Names, numbers, Archive text and unlock missions of the eight: keep (D-448); playing them can still change numbers.
- ✅ Q-s70-1, Q-s70-2 · 2026-12-23 · Owner: "Loved the 4 new units": kept as they are, unlock missions too (D-443).
- ✅ Q-s70-3 · 2026-12-23 · The other eight types: owner chose (b), before 1.0, with the keep rule "do no harm" (D-443).
- ✅ Q-s68-2 · 2026-12-23 · AI `roster_mix` at tiers 4-5: 40 or 20 (docs/balance/s69_session.md §3). Owner: keep 40 (D-439).
- ✅ Q-s69-1 · 2026-12-23 · The Left Behind changes at tiers 4-5 (fewer Dust Sails, a later Second Drift, the early swarm cap). Owner: keep (D-439).
- ✅ Q-s68-1, Q-s68-3 · 2026-12-22 · Owner: keep the new unit numbers (D-432) and the unlock missions (D-433) (D-438).
- ✅ Q-s67-1..4 · 2026-12-18 · Owner: "Approve all assumptions" (D-431): both session-67 change lists kept in full; the two Authority
  option-B ending captions approved as written; the Field Manual approved, Part V DRAFT stamp removed and the PDF rebuilt; the new radio
  voices kept.
- ✅ Q-s63-1 · The Expedition tier ladder after D-396: the tier-3 Expedition beats its tier 2 only 30-40 % of the time (Rust Belt, Glass Coast,
  Mountains), and on Glass Coast tier 1 also beats tier 2. Tested in s63 and rejected: a tier-2 cap of 15, a navy-free tier 3 (D-398).
  Options: (a) **matchup-scoped build orders: the navy-free order only against the Authority (needs per-tier matchup keys, a small loader
  change), tiers 1-2 against the others go back to the navy order** (recommended: it is where the navy-free order helped, s62); (b) a weaker
  tier-2 order in the mirror only (an expedition.expedition matchup), cheap but it hides the problem for human players; (c) accept the
  inverted ladder (a human mostly meets one tier at a time). Recommendation: (a). docs/balance/s63_session.md §1.
  **Answer (s64, assumed — confirm):** the owner said "just go ahead"; the recommendation (a) was built: per-tier keys in matchup tables, the
  navy-free order and caps 12/16 only against the Authority (D-399).
- ✅ Q-s63-2 · The low-tier Left Behind: tier 1 loses every AI game (0-6 %), tier 2 loses 79-86 % to the Expedition. Its vehicles (Buggy,
  Harpoon Wagon, Organ wagon) lose cost for cost to the Glide Tank and the Buggy to Marines; its infantry wins. Options: (a) **leave tiers
  1-2 as they are (an easy tier 1 is what a human picks it for) and look at Left Behind v Expedition as unit numbers in a later balance
  pass** (recommended); (b) ship the grown tier-1 bags (L1t1: +13-36 against the Authority and the Directorate) and accept tier 1 ≈ tier 2;
  (c) a code lever: a per-matchup infantry share for the AI (more infantry against the Expedition). docs/balance/s63_session.md §2.
  **Answer (s64, assumed — confirm):** (a) taken: tiers 1-2 of the Left Behind are left as they are (D-399).

- ✅ Q-s59-1 · B-03: should ore outlast long games? About 6 % of tier-3 games (layout 2, 60 000 ticks) end in a real stalemate because the whole
  map is mined out (ashfall regrows only on cells that still hold some). Options: (a) **leave it: stalemates are rare and only in very long games;
  the key `reseed_mined_ticks` stays off**; (b) turn the key on with a long period (12 000+ ticks) and re-measure the whole table first (6 000 moved
  Ash Plains Authority v Directorate by -31 points); (c) an AI-only endgame change instead (the broke side's last army attacks). Recommendation: (a).
  docs/balance/s59_session.md §3, D-385. **Answer (s60): (b)** (D-389, D-391).
- ✅ Q-s59-2 · U-13 wave 5 defaults. (1) The Left-hand keys preset mirrors every letter key of the default keys (Q<->P, S<->L ...): (a) keep it, or (b) a WASD-style
  preset instead? (2) "Try an easier tier" after a skirmish defeat is on and also goes into "Copy result": keep on / off by default?
  Recommendations: (1) keep the mirror, (2) keep it on. docs/reviews/2026-12-04_s59_qol_pick.md, D-387. **Answer (s60): (1) keep the mirror, (2) off by default** (D-390).
- ✅ Q-107 · C-04 control model. Options: (a) **shared control: both humans command the one human slot of every mission (one base, one
  money pool); no mission changes**; (b) two slots on one team with two bases, which needs every one of the 56 missions edited and
  retuned; (c) shared control now, two slots only for new co-op-only missions later. Recommendation: (c) (it starts as (a)).
  docs/design/24_coop_campaign.md docs/design/24_coop_campaign.md §3.2. **Answered (D-364):** as recommended.
- ✅ Q-108 · C-04 player count. Options: (a) **two humans (cap kept as one constant)**; (b) up to four on the shared base.
  Recommendation: (a). docs/design/24_coop_campaign.md §3.1. **Answered (D-364):** as recommended.
- ✅ Q-109 · C-04 which missions. Options: (a) **all 56 campaign missions (tutorial and drills excluded)**; (b) a marked co-op subset;
  (c) new co-op missions only. Recommendation: (a), and (c) later only if wanted. docs/design/24_coop_campaign.md §3.3. **Answered (D-364):** as recommended.
- ✅ Q-110 · C-04 progress. Options: (a) host's solo campaign file; (b) each player's solo file; (c) **a separate co-op campaign file per
  faction on every machine: the host's decides what is open, every peer records the win; solo campaigns untouched, and a co-op win does
  not open the next faction**; (d) (c) plus the win also counts in each solo file. Recommendation: (c). docs/design/24_coop_campaign.md §3.5. **Answered (D-364):** as recommended.
- ✅ Q-111 · C-04 C-03 choices. Options: (a) host decides; (b) **host decides, the guest's preferred option is shown to the host**;
  (c) both must agree; (d) first pick wins. Recommendation: (b). docs/design/24_coop_campaign.md §3.6. **Answered (D-364):** as recommended.
- ✅ Q-112 · C-04 difficulty. Options: (a) **same tier picker as solo, no automatic change, a lobby hint to try one tier up**; (b) automatic
  +1 tier capped at 5; (c) more enemies per human in scripts (two-slot missions only). Recommendation: (a). docs/design/24_coop_campaign.md §3.7. **Answered (D-364):** as recommended.
- ✅ Q-113 · C-04 drops, saves, replays. Options: (a) **keep D-213 (no LAN saves, no reconnect): a dropped guest just leaves; if the
  host leaves, the guest may continue alone from a solo mission save; replays from the bundle stream, with tier and choices added to
  the replay header**; (b) as (a) plus host-only co-op save and resume (new D entry, overrides Q-M9-i for co-op). Recommendation: (a).
  docs/design/24_coop_campaign.md §3.8, docs/design/24_coop_campaign.md §3.9. **Answered (D-364):** as recommended.
- ✅ Q-114 · C-04 rewards and UI. Options: (a) **each machine records medals and Archive unlocks as for a solo win; co-op is a mode switch
  in the existing LAN lobby (Commander and Lieutenant on the one slot; briefing and debrief on both machines)**; (b) Archive only, no
  medals; (c) a separate main-menu Co-op screen. Recommendation: (a). docs/design/24_coop_campaign.md §3.10, docs/design/24_coop_campaign.md §3.11. **Answered (D-364):** as recommended.
- ✅ Q-115 · C-04 scope and timing. Options: (a) **build the smallest useful version (C-04-01..03) in one session, then C-04-04..06**;
  (b) all of C-04-01..06 in one go; (c) park C-04 behind C-12 (the remaining expansion missions). Recommendation: (a). docs/design/24_coop_campaign.md §4. **Answered (D-364):** as recommended.
- ✅ Q-106 · After exp_11b the Expedition's later missions lose less than half the fleet: exp_12 one destroyer and one marine landing craft
  (2 of 8 naval units), exp_04 one of its two final shipments. Halving exp_12's cruisers left one cruiser that the cliff guns sink, and the
  mission became unwinnable without a retune. Options: (a) **keep the smaller loss (the message still says half the fleet sailed)**; (b) a
  bigger loss plus a retune of exp_12's cliff guns (a mission package). Recommendation: (a). **Answered (D-362):** (a), as recommended.
- ✅ Q-103 · C-03 consequences. The eight alternatives play and rejoin, but nothing later reacts to the choice yet. Design 22 names these
  consequences: dir_08 (Larkin's ending line), lb_08 (Tindall's ending line), exp_11 (exp_12 and exp_04 with fewer ships; the ending's fleet
  slide), exp_08 (the Archive gets the Voice's real broadcasts); and from s53: auth_11b hits auth_12's nest line first. The progress file
  already records each choice (`[choice]`). Options: (a) **one package next session: ending slides read `[choice]` (condition key in
  <faction>_ending.toml), exp_12/exp_04 read it for the fleet size, an Archive entry for exp_08b; auth_12 stays as is**; (b) endings only;
  (c) leave choices without consequences. Recommendation: (a). **Answered (D-359):** (a), as recommended.
- ✅ Q-104 · C-03 story wording left unsaid on purpose (s53 helpers): exp_11b never says what the telex says or what Strand does; lb_11b never
  says what became of the people who flew; exp_08b never says what the mast carries. Options: (a) **keep unsaid until the Q-103 endings say it**;
  (b) state it in the briefings now. Recommendation: (a). **Answered (D-359):** (a), as recommended.
- ✅ Q-105 · C-03 build choices to confirm: dir_11b sinks the tankers (no Directorate unit can board a ship, so no capture); lb_08b gives the
  player a scripted rear guard (12 units five times; no income in that mission); exp_08b's mast belongs to neutral "mast operators" until a
  Pioneer captures it (a Directorate mast was shot down by the party's own auto-fire) and adds the Pioneer to that mission's kit; exp_11b's
  briefing comes from Aldersey (exp_11's is Strand's). Options: (a) **accept all four**; (b) name the ones to change. Recommendation: (a). **Answered (D-359):** (a), as recommended.
- ✅ Q-102 · Layout-2 Directorate v Expedition stays at 77 % after F1. Cause (s51, docs/balance/s51_layout2.md): the Expedition AI spends about a
  third of its unit money on Sparkers (anti-air only) and Glide Tanks, which the Directorate's mass Conscripts beat 8-0 in `ai duels`; economy is
  level. Expedition AI keys fix the pairing but are global: `aa_needs_air = 1` gives Dir v Exp 56.8 but Auth v Exp 20.7 and LB v Exp 20.1;
  `aa_cap_before_air = 4` gives 64.1 but Auth v Exp ~40 and LB v Exp ~38 (partial). Layout 1 Dir v Exp is already ~47 (control, partial), so
  the problem is layout-2 only. Options: (a) **a layout-2 AND matchup-scoped AI override (new data table, e.g. `[layout2.faction.expedition.vs.directorate]`,
  small loader + AI change), tuned with `aa_cap_before_air` / `aa_needs_air`: touches only that one cell of the table**; (b) a layout-2-only
  AI table (moves the Expedition's other layout-2 pairings too: needs a compensating lever); (c) a layout-2 map lever for the Directorate's
  side only (none found in s50; would need new map code); (d) accept ~77 on layout 2 for now. Recommendation: (a). **Answered (D-353):** (a), as recommended.
- ✅ Q-100 · lb_06 "Salvage Rights": haulers are ordinary harvesters, so they fill the Yard from the ash fields beside the camp and the
  "Bank 1200 ash" goal is met without the train (the bot wins in about 45 s). Options: (a) keep it as an easy act-1 breather; (b) **move the camp
  and Yard to ash-free ground (map/mission edit) so only wrecks pay**; (c) a new salvage counter in the sim/Lua (code package). Recommendation: (b). **Answered (D-345):** (b), as recommended.
- ✅ Q-101 · Per-map balance below the 35-65 aim (D-344): Glass Coast Directorate v Expedition 30.0, Ash Plains Authority v Directorate 32.0.
  Options: (a) **accept (D-305 is met)**; (b) take ash resist 825 (Ash about 45, but Glass and Rust Belt Authority v Directorate about 68); (c) a
  code package for per-biome unit or AI keys, then screen again. Recommendation: (a) now, (c) when per-map balance is next on the plan. **Answered (D-345):** (a), as recommended.
- ✅ Q-94 · Campaign outline Q5: upgrades are not mission-gated today (CanResearch ignores UnlockFilter). (a) leave it, (b) **gate them all as mission rewards (small code package)**, (c) gate tier 3 only. docs/design/22_campaign_expansion.md §1. **Answered (D-341):** as recommended.
- ✅ Q-95 · Outline Q6: maps for the 32 new missions. (a) reuse the 3 hand maps, (b) **add 3 new frozen-and-edited maps (rustbelt_mill, tern_point, annex_foothills)**, (c) one map per mission. **Answered (D-341):** as recommended.
- ✅ Q-96 · Outline Q7: C-03 choice points. (a) none, (b) **reserve slots at missions 6 and 10 per faction, written as dilemmas**, (c) build one now. **Answered (D-341):** as recommended.
- ✅ Q-97 · Outline Q8: when the Left Behind and Expedition campaigns open. (a) **keep the current ids (no data change)**, (b) move to the new act ends, (c) open all. **Answered (D-341):** as recommended.
- ✅ Q-98 · Outline Q9: leader Archive secrets as story beats. (a) open, (b) **hinted on screen, the Archive entry confirms**, (c) Archive only. **Answered (D-341):** as recommended.
- ✅ Q-99 · Lore: Wrenfield is "Hester / her brother" in docs/lore/leaders.md but "his brother" in left_behind.md. Which is right? **Answered (D-342):** Hester, "her brother"; left_behind.md fixed.
- Q-93 · 2026-11-26 · Owner (s46): tune with unit numbers on paired screens, decide on 512 games → D-330 (gate met; numbers assumed — confirm).
- Q-91, Q-92 · 2026-11-25 · Owner (s46): take the recommendations → D-328 (Alt-modifier bindings, Laptop keys preset), D-329 (lb_02 line re-voiced).
- Q-89, Q-90 · 2026-11-25 · Owner (s45): take the recommendations → D-324; screened → D-325 (Scrap Plate stays, the Repair Hover list fix lands, M-22 no effect).
- Q-88 · 2026-11-24 · Owner (s43): (a) finish line met; freeze balance numbers → D-310.
- Q-87 · 2026-11-23 · Owner: (c) judge the six pairings over the map pool now, the 24 per-map rows later once map-specific causes are fixed → D-305.
- Q-73 · 2026-11-21 · Owner (s39): par = the bot's tier-3 median win x 2.5 (the s37 table), none on timer missions → D-289.
- Q-86 · 2026-11-17 · Owner: love the draft; keep 144 pages; keep the spoiler handling and the cover; accept the design 13/14 pages as written → D-271.
- Q-85 · 2026-11-16 · Owner (b): dress rustbelt_m2 fully and retune the tier-5 bots → D-262.
- Q-84 · 2026-11-13 · Owner: name Grapeshot; art pilot now → D-236.
- Q-79..Q-83 · 2026-11-13 · Owner: Q-79 (a) diagnose late-game income/rebuild first; Q-80 (c) a new tier-2 ground anti-infantry unit, shape:
  hover canister skiff; Q-81 (b) booklet waits until balance settles; Q-82 (b) raise tier 5 now, band 4-9 of 12; Q-83 (a) instructor on Kokoro by
  audition, unit barks after SFX → D-234.
- Q-78 · 2026-11-12 · Owner: all four assumed items confirmed (Kokoro CC0, mop-up constants for now, Harpoon anti-air, horn/sonar) → D-228.
- Q-77 · 2026-11-12 · Owner: take all recommendations (docs/balance/s22_balance_options.md); the A/B ruled out D-219 → D-223.
  Q-76 · 2026-11-12 · Owner (a), "go ahead and fix this" → D-225.
- Q-75 · 2026-11-12 · Owner: targets over 12 seeds with ash on are **tier 1 >= 10/12, tier 3 >= 8/12, tier 5 >= 3/12** (harder than the
  recommendation) → D-222. Q-74 · 2026-11-12 · Owner (a): chat block at the next replay format bump → D-222.
- Session 21 · 2026-11-12 · Owner: default stance engages hostile units in sight and returns to its post → D-219; development saves and
  replays need not outlive the next session → D-220; tier-5 fixed-seed walks only need a clean run → D-221.
- Q-71 · 2026-11-12 · Owner (a): accept the winnable auth_01 tier 5; the S18 MIS-03 expectation is dropped → D-217.
- Q-72 · 2026-11-12 · Owner: keep the ash step-off rules (3-cell step-off, ash-stealth infantry stay, foot penalty 4) → D-217.
- Owner confirmations · 2026-11-12 · Confirmed the remaining "assumed — confirm" items after D-153's blanket confirmation: the revised Left
  Behind lore text (D-155), D-156 (floating docks, aircraft ammo), D-157 (1) (lb_yard storage 3000), D-165 (act-break stills, tier-4 AI levers),
  and the Archive upgrade field notes marked "DRAFT (lead, session 12)" (they lose the DRAFT mark). DECISIONS entry at the next wrap-up.
- Q-M9-a..o · 2026-11-12 · M9 LAN design round (docs/design/20_m9_lan_plan.md §9). Owner: UDP with own reliability (a, not the rec);
  host-sequenced turn bundles (b); host picks 2/3/4-tick delay in the lobby (c, not the rec); AI takes over a dropped slot (d); desync pauses,
  host picks Resync/Continue/End (e); host runs all AI incl. LLM on its key (f); chat outside the sim, kept in replays (g); anyone pauses,
  3 s resume, 1x (h); no LAN saves ever (i, not the rec); clients may save and continue vs AI when the host leaves (j, not the rec); host
  sends custom maps (k); up to 2 spectators (l); no reconnect ever (m, not the rec); no co-op campaign in M9 (n); §8 assumptions confirmed (o).
  DECISIONS entries are numbered at the next wrap-up, after session 19's.
- Q-70 · 2026-11-10 · Owner (a): layout 2 money per field cell cut on Rust Belt (-9.8 % measured) and Glass Coast (-12.8 %, density floor); decide on Glass Coast fields after the after-series → D-208.
- Q-68 · 2026-11-09 · Owner: (a) half-turn skeleton for Ash Plains, same crossing pair both sides → D-198.
- Q-69 · 2026-11-09 · Owner: (a) move main/natural fields further from the refinery spot, fewer patches near the main → D-199.
- Q-67 · 2026-11-08 · Owner: band 50-65 % (D-191); hold 18 landed, tier-5 ladder follow-up → D-194.
- Q-64 · 2026-11-07 · Owner: AI siege behaviour → D-174.
- Q-65 · 2026-11-07 · Owner: re-measure (D-176), then AI-only fixes → D-182.
- Q-66 · 2026-11-07 · Owner: tune them → D-175.
- Q-63 · 2026-11-07 · Owner: rule 1, remaining units don't count → D-173.
- Q-60, Q-61, Q-62 · 2026-11-07 · Owner: Q-60 all three recommendations (ash contaminate 40 -> 20, no SAM rule change + check the
  low-power warning, Conscript health 40 -> 50) → D-166; Q-61 make it a per-faction setting in difficulty.toml → D-167; Q-62 tune the
  mission tiers → D-168. Q-59 · owner picked C (mix: game look + thin outlines) "but add more detail", from a 3-style contact sheet → D-169.
- Q-56, Q-57, Q-58 · 2026-11-06 · Owner played the campaign ("everything looked great"): Strand decides confirmed, all ten writer choices kept,
  atomic battery unlock kept, endings/briefings/radio lines signed off → D-164. Bot-found balance issues: table first (D-152).
- Q-55, Q-49 (Q-A..Q-I) · 2026-11-06 · Docks wholly on water → D-153; M8 story answers → D-154, Left Behind lore → D-155.
- Q-52, Q-53, Q-54 · 2026-11-05 · Owner took the recommendations → D-148 (LB income: re-measure after M7, table first; veterancy
  thresholds unchanged; supply spread re-measured with 64 games per pair in session 11).
- Q-43..Q-48, Q-50, Q-51 · 2026-11-05 · Owner: "all assumptions look great" → D-134 (keep 2 500; confirm session-9 numbers;
  keep LB vehicle scale; info panel with VET-6; keep promotion cue; keep Rotors; approve lore drafts; supply on after the AI fix).
- Q-41, Q-42 · 2026-11-05 · Lore banners cleared → D-119; foam stays 3×3 → D-120. Q-43 → measure only (D-121).
- 07_expedition.md §10 (M7 items 1–10) · 2026-11-05 · owner answers → D-124..D-127.
- Q-40 · 2026-11-04 · Owner: "look up the models" → Haiku 5.5 default, Sonnet 5.5 strong, effort low → D-108.
- Q-34, Q-36 · 2026-11-04 · Session 4 and M4 assumed values confirmed → D-099.
- Q-35 · 2026-11-04 · (a) one radiation-green ramp in PAL_DIR → D-099.
- Q-37 · 2026-11-04 · Faction.Neutral, option A → D-100.
- Q-38 · 2026-11-04 · Lore approved (plus leaders.md) → D-101.
- Q-39 · 2026-11-04 · M6 answers, all recommendations → D-102.
- Q-M5-a..e · 2026-11-04 · M5 plan answers → D-103.
- Q-29 · 2026-11-03 · Tunnel spec → D-074..D-076. Q-31 · 2026-11-03 · Audio sourcing → D-080.
- Q-27, Q-28, Q-30, Q-32, Q-33 · 2026-11-03 → D-058..D-061.
- Q-26 · 2026-11-02 · Tank sprite in the debug view → D-041.
- Q-24 · 2026-11-02 · Art pilot: arm B at 64 px → D-039.
- Q-25 · 2026-11-02 · D-033 confirmed; setting draft accepted → D-036.
- Round 3 (Q-03b, Q-06, Q-07, Q-08, Q-23) · 2026-11-02 → D-027..D-034.
- Round 2 (Q-04, Q-05, Q-19..Q-22, Q-03 structure) · 2026-11-02 → D-020..D-026.
- Round 1 (Q-01, Q-02, Q-09..Q-18) · 2026-11-02 → D-009..D-019. Sub-choice MonoGame vs FNA left to the lead (see design/01_architecture.md).
- Q-00 · (session 1 interview) Licensing, platform, look, mode priorities, doc location → D-001..D-008.
