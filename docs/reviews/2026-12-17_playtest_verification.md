# Playtest report check (session 67)

Checked against main `d0dc60c` (the commit the report tested), with a new rig that plays missions as the game does (SimHost + the computer player,
orders through `SimHost.Issue`), code and data reads, and the repo's CLI. The report's own scripts (`work/`, `areas/`) were not available.

**Verdicts:** C = confirmed by a run · CC = confirmed in the code/data (not run) · P = partly true · NR = not reproduced · W = wrong · U = unchecked.

## Part 1 A — finales, tutorial, whole game
| # | Sev | Verdict | Note |
|---|---|---|---|
| 1 | Blocker | C | dir_04: fire at t3000 → `fire Failed`, Lost; at t3060 → Won (tiers 2, 3). Timer is mission.lua:40, not :38. |
| 2 | Blocker | C | auth_04 tier 2 idle: AI sells the Device (cash +1498), mission Won at 6:34. Hidden vent objective stays Active. |
| 3 | Major | C | tut_01 lesson 2 at tiers 1 and 3: all four riflemen dead, camp riflemen at the plant. |
| 4 | Major | C | Early refinery: lesson 6 never completes (store full at the lesson's low mark). |
| 5 | Major | CC | RecordWin/Start throw for a not-taken option; GameScreen.cs:818 calls the hook bare. |
| 6 | Major | C | auth_06: power plant accepted on the dock cell; scrapers sit in Return, stored stays 0. |
| 7 | Major | C | auth_10: Tree on the dock cell (21,37); stored 0 for the whole run. |
| 8 | Major | CC | A sea Command Ship counts as a base (Production.cs:632-639); MopupPlan has no naval targets. |
| 9 | Major | CC | Attack checks the primary weapon only (Combat.cs:517-518, OrderController.cs:66-73). |
| 10 | Major | CC | Radiation hurts every unit on a hot cell, owner not checked; the Sower has no resistance. |

## Part 1 B — the computer player undoes set pieces
| # | Sev | Verdict | Note |
|---|---|---|---|
| 11 | Major | C | dir_02 idle: masts and depot sold at full health by 3:10. |
| 12 | Major | P | Convoy jeeps go to the AI's home and guard (57,57); siege length and win plans not run. |
| 13 | Major | NR | Plain case: relief columns stop at their pads. The "pad already taken" branch was not set up. |
| 14 | Major | C | dir_01 picket and dir_05 guards walk to the base within a minute (dir_01 ~60 s, not 15 s). dir_08 unchecked. |
| 15 | Major | C | exp_06 tier 2: both north-road columns stand in the battery to 12:40. |
| 16 | Major | P | lb_04 tier 3: holding the camp loses at 14:30, but the counter-landing does break (5:07); the loss is the depot objective when the second wave lands. |
| 17 | Major | P | lb_01 convoy scrapers die at 0:22 with no orders (ambush never happens); the win did not follow the unpack in our run (relief still alive). |
| 18 | Minor | C | lb_06: six cars 6-7 cells south of the rails. |
| 19 | Minor | C | lb_08b: truck drives home by itself, bonus done at 0:25. |
| 20 | Minor | CC | lb_08: bonus counts any lb_hauler (mission.lua:179). |
| 21 | Minor | C | lb_09: crawler destroyed at 0:39 (tier 5) / 0:53 (tier 2). |

## Part 1 C — self-winning missions, free objectives
| # | Sev | Verdict | Note |
|---|---|---|---|
| 22 | Major | P | exp_05: "wreck clear" fires with the guard alive outside the zone (confirmed); guard 1-3 cells away, win at 0:08 at tier 1; tiers 3/5 lost with our order. |
| 23 | Major | C | exp_10: won at 1:16 without the return run. |
| 24 | Major | C | exp_11 won idle at tiers 2-3 (6:09), lost at 4; exp_11b won idle at tiers 2 and 4 (8:21), lost at 5. |
| 25 | Major | C | exp_09: "reach" Completed in the first step. |
| 26 | Minor | P | dir_07 tier 3: moles straight home win at 3:08; tier 5 not settled. |
| 27 | Minor | C | exp_07 tier 5: tenders straight up win at 1:04, lowest 211/250 hp. |
| 28 | Minor | U | Our lift script failed; no tier comparison. |
| 29 | Minor | C | lb_01 "deploy" completes on the unpack alone. |
| 30 | Minor | C | exp_10: Ironbound blow the hatch; hall zone south of the wall. |
| 31 | Minor | CC | lb_05: any own Mother Rig in the well zone counts. |
| 32 | Polish | CC | lb_11: the six walk home by themselves (bonus can still be missed if one dies). |

## Part 1 D — missions that cannot end, misleading clocks
| # | Sev | Verdict | Note |
|---|---|---|---|
| 33 | Major | C | lb_09 tier 3: lost at 1:02 with 2:27 on the clock. |
| 34 | Major | C | auth_01 tier 5: escort dead by 2:22, nothing happens to 10:42. |
| 35 | Minor | NR | exp_03 idle: depot-fallen message shown, outcome Lost. |
| 36 | Minor | CC | exp_10 needs 3 on the beach; loss only when all are dead. |
| 37 | Minor | C | dir_06: vent one row outside the zone stands, objective stays Active. |
| 38 | Minor | CC | auth_05: OnAllDestroyed(0) blocked by a captured hatch. |
| 39 | Minor | CC | auth_02: fortify never resets. |
| 40 | Minor | CC | dir_04: any command-post kill after the charge wins with the Sunrise message. |
| 41 | Polish | P | auth_01 and dir_01 sit idle for ever; lb_01 does not (its convoy timer starts at once). |
| 42 | Polish | CC | exp_08b: the hover alone keeps the mission going to the cells timer. |
| 43 | Polish | NR | lb_03 idle is lost by the Mother Rig dying (3:40-4:40), never "camp is overrun". The 8-wave limit exists but was not reached. |
| 44 | Polish | CC | exp_04: Fail("hold") overwrites a completed hold. |
| 45 | Polish | CC | Objectives left Active at the end. |

## Part 1 E — combat, units, skirmish
| # | Sev | Verdict | Note |
|---|---|---|---|
| 46 | Major | U | Attack-Move standstill (dir_05): not run. |
| 47 | Minor | P | 2-minute no-rebuild defeat and the How to Play text confirmed; file is src/Game/Menu/HowToPlayContent.cs. |
| 48 | Minor | CC | Off-coast deploy returns silently. |
| 49 | Minor | CC | Landing order dropped when no approach cell. |
| 50 | Minor | P | Sim radius 5 v storm 6 confirmed; the drawn circle not checked. |
| 51 | Minor | U | Tow breaking: not run; code shows only a speed buff. |
| 52 | Minor | CC | Launch alert only for the owner (src/Game/Ui/Alerts/AlertDeriver.cs). |
| 53 | Minor | CC | Own superweapon radiation hits own units. |
| 54 | Minor | P | lb_11 starts 30/20 (right); lb_12 starts 40/20, not 40/30. |
| 55 | Minor | NR | LB AI spends its money in 6 games. |
| 56 | Minor | P | lb_12 fleet banks at tiers 1-2 (confirmed); skirmish Expedition spends. |
| 57 | Minor | P | AI can sell a Ration Hall (code); 200/20 supply not seen. |
| 58 | Minor | C | Directorate t2 v t1, Glass Coast, seed 8: both idle from ~t15000, draw at 30000. |
| 59 | Minor | NR | Expedition t2 v t1 Glass Coast: t1 won 4 of 6 here (worse than reported). |
| 60 | Minor | P | Keyless local server shown as "no key"; the commander is not refused, only labelled. |
| 61 | Minor | NR | 36 seeds, rust_belt, Zoned+Stamps: all mirror-fair. |
| 62 | Polish | W | A "Storage full" alert exists (s66). |
| 63 | Polish | NR | No lingering beaten AI in 4 games. |
| 64 | Polish | CC | Stalled queue keeps money, no alert. |
| 65 | Polish | P | Class-wide tech effects (per player); Signals Net changes buildings' sight. |
| 66 | Polish | C | Marksman 8 v Rifleman 9 damage (longer range). |
| 67 | Polish | CC | LLM commander replies are wall-clock timed. |
| 68 | Polish | CC | Skirmish default tier 2, campaign 3. |
| 69 | Polish | CC | Two AI.Wave calls between decisions merge. |
| 70 | Polish | CC | Super hard keeps +50 % with no key. |
| 71 | Polish | C | rustbelt_m2: nearest ore 15.5 cells from each start. |

## Part 1 F — saves, campaign flow, LAN
| # | Sev | Verdict | Note |
|---|---|---|---|
| 72 | Minor | CC | Queued dialogue not saved. |
| 73 | Minor | CC | No header checksum or range checks. |
| 74 | Minor | W | src/Tools/LanPeer.cs checks the build before counting; a wrong build never takes the seat. |
| 75 | Minor | CC | "act 2/3" text from ids; opens after play positions 4 and 8. |
| 76 | Minor | CC | Authority ending slides ignore the choice. |
| 77 | Minor | CC | Replays from the list get the whole tech set. |
| 78 | Minor | CC | Archive entry only via exp_08b. |
| 79 | Minor | CC | Tier-gated ending slides. |
| 80-81 | Polish | CC | user: path; Tools usage out of date. |
| 82 | Polish | P | Repeats only on the tolerant-warnings path. |
| 83-87 | Polish | CC | All as reported. |

## Part 1 G — tutorial and drills
| # | Sev | Verdict | Note |
|---|---|---|---|
| 88 | Major | CC | Drill from a save: no medal, Restart at tier 1. |
| 89 | Major | C | drill_raid walk with the AI on: won at 3:09 with 2 kept → No medal (Bronze needs 3:10 and 3). Without the AI: Bronze. The test citation is wrong (it is in Scripting.Tests). |
| 90 | Minor | C | Selling the tutorial yard: game over two ticks later. |
| 91 | Minor | P | "Force is gone" ignores turrets (code); in our run the turret died first. |
| 92 | Minor | P | Drill writes an autosave (code); the Continue behaviour not traced. |
| 93-95 | Polish | C/CC | All as reported. |

## Part 1 H — screens
| # | Sev | Verdict | Note |
|---|---|---|---|
| 96, 97, 100, 101, 104-106, 108, 110 | | CC | As reported (code). |
| 98, 99 | Minor | U | Screen only. |
| 102 | Minor | P | Ellipsis confirmed; "Mirror diag" cut not shown by the code. |
| 103 | Minor | C | Briefing says "on the right"; the list is top left. |
| 107 | Polish | P | Uneven captions confirmed; Settings page does follow the UI scale in the code. |
| 109 | Polish | P | File name is sanitised; the stored map name is not. |
| 111 | Polish | CC | Auto-scroll while the text types. |
| 112 | Polish | P | Test maps in Open list, Tier button on human slots, lower-case lock text confirmed; the rest screen only. |

## Part 2 — text against game
| # | Verdict | Note |
|---|---|---|
| 113 | CC | lb_12 "six minutes" (4:00) and "40 seconds". |
| 114 | C | exp_03 air raid only at tiers 4-5. |
| 115 | C | "War Factory" in drill_build. |
| 116-121 | CC | As reported. |
| 122 | P | Vent objective completes unrevealed (code); sight line not seen idle. |
| 123 | C | "Second reserve" first, tiers 4-5 only. |
| 124 | C | dir_08b "sighted" is a timer. |
| 125 | C | Briefing 10+2; tier 3 gives 16 conscripts, 3 ashthrowers, 4 pillboxes (tier 5: 50, 8, 6). |
| 126 | CC | "A last flight" at 4:30, tiers 4-5 only. |
| 127, 128 | CC | As reported. |
| 129 | P | Ash pays into Stored; only the salvage goal ignores it. |
| 130 | C | Both spellings. |
| 131 | P | README:464 wrong; README:31 says 12 + 2 alternatives. |
| 132, 133, 137, 138, 139, 142, 143, 145, 146, 147, 149 | C | As reported (139: 16 campaign missions + tutorial voiced). |
| 134, 136, 144 | CC | As reported. |
| 135 | P | Two factions named; file is under Menu/. |
| 140 | W | The Still Rig is in the README (line 385). |
| 141 | W | README says one superweapon per faction, which is right. |
| 148 | P | Only authority_campaign.md states an order. |

## Part 3 — balance (leads)
| # | Verdict | Note |
|---|---|---|
| 150 | P | dir_11 start (18/20 supply, 9000 cash, store full by 1:00) confirmed; "1 win in 21" is a play claim. |
| 151 | P | Cited lines are a tier-3 cap; tier 2 differs by attack threshold 10 v 8. Outcome not run. |
| 152 | P | Tables confirmed (auth_02 14 → 227 etc.); lb_11b is 11/17/75, not 14/75. |
| 153-157, 161 | U/P | Play claims; the cited script facts hold. |
| 158 | NR | No decoy Plotting Room in 4 minutes idle. |
| 159 | C | dir_11 scraper harvests into the beachhead and dies at 2:19. |
| 160 | C | dir_11 tier 3: a sapper 1 cell from a pillbox at the start. |

## Part 4 — test gaps
| Claim | Verdict | Note |
|---|---|---|
| Walk tests run without the computer player | C | tests/Scripting.Tests never attaches the AI driver; 48 of 60 missions have an AI slot. |
| Mostly tier 3 only | W | Walks run at tiers 1, 3 and 5 (tiers 2 and 4 never). |
| Raid drill test | W (citation) | The walk is in tests/Scripting.Tests/S47; same no-AI gap. |
| Tutorial camp test | P | It does run the AI, but with an idle player only. |
| With-AI walk totals (53/50/44/41/26) | U | Not re-run yet. |
