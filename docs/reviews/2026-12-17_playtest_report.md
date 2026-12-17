# 40 Years After playtest report: the whole game

Tested: `pwnzor11/RTS_2027` at commit `d0dc60c73c9fb282a4cfb83ff655d27fc0d2ef98` (the menu shows `v1.0.0+d0dc60c`).
Date: 2026-12-17.
Nothing in the repository was changed. No fixes were made. Nothing was pushed and no pull request was opened.

## Short version

- **This is a Windows desktop game, not a browser game, so "in a browser" was not possible.** Instead the real game was built from source on the cloud machine and played two ways: in its real window on a hidden screen (real menus, mouse clicks, keys, screenshots), and with no window at about 200 times normal speed, where orders go through the same path as a player's clicks. Sound, the Windows build and installer, and LAN between two PCs are untested.
- **The game builds clean and its own 7,780 tests pass.** No crash was seen in ordinary play. Saves, replays and LAN stayed in sync in every check.
- **All 56 campaign missions, the tutorial and the three drills were run at every one of the five difficulty tiers**, most of them also played by hand with a plan of my own. About 135 skirmish games and 49 AI against AI games were played. Every armed unit was fired at every kind of target.
- **161 problems are listed**: 2 blockers, 28 major, 69 minor and 62 polish. Parts 1 to 3 number them #1 to #161.
- **One root cause explains most of the mission bugs.** The repo's "winning walk" tests run each mission without the computer player switched on, and mostly at tier 3 only. In the real game the computer player sells story buildings, calls script-placed guards and columns home, and takes over units the script placed. About a dozen missions are bent or broken by that (#2, #11 to #21, and the tutorial, #3).
- **The ones I would look at first:**
  1. Directorate finale: firing the Sunrise Device the moment the button works loses the mission, with no message (#1).
  2. Authority finale: the enemy sells the Sunrise Device, so at the default tier the finale is won in 6:34 by doing nothing (#2).
  3. Tutorial: doing lesson 2 exactly as told kills the whole squad and the tutorial can never go on (#3). Lesson 6 can stick for good too (#4).
  4. Any building can be placed on a refinery's dock cell. The harvesters then wait for ever and income stops, with no message (#6). The mission auth_10 ships with a tree on its refinery's dock, so that mission has no income at all (#7).
  5. Winning an old save of the campaign branch you did not take crashes the game (#5).
  6. Several missions win themselves or skip their own set piece: exp_05 in 23 seconds, exp_10 without the return run, exp_11 and exp_11b by doing nothing, lb_01 on unpacking (#22, #23, #24, #17).
  7. An Expedition player who never lands can never be beaten, so a skirmish never ends (#8).
  8. lb_09 shows a 3:30 clock but is lost after about one minute (#33).
  9. A direct Attack order is ignored when only a unit's second weapon can hit the target, such as a Destroyer onto a submarine (#9).
  10. The Ash Sower dies of its own radiation before its target does (#10).

## How I played

**What ran.** The .NET 10 SDK and the game's own packages were installed in a scratch copy (you said yes to that). The Release build has 0 warnings and 0 errors. The repo's own test suite gives 7,780 passed, 0 failed, 6 skipped.

**Two ways of playing.**

| Way | What it is | Used for |
|---|---|---|
| **Real window** | The real game on a hidden 1920x1080 screen with software graphics. Real mouse moves, clicks and keys, and screenshots of every step. About 5 GB of memory per window, so one window at a time (two for the LAN check). No sound device. | Menus, settings, controls, the tutorial, a skirmish to defeat and one to victory, a campaign mission, save and load, replays, map editor, UI scale and text size, all four factions' sidebars except the Expedition's, two-window LAN |
| **No window** | The same game code with the same mission scripts and the same computer players, with no drawing. Orders go through the same path as a player's clicks and the simulation checks each one. 20 ticks are one second of game time. About 4,000 ticks run per real second. | Every mission at every tier, skirmish games, unit and combat tests, saves, replays, LAN soaks, AI against AI |

**What "played" means for a mission.** Three passes: (1) the repo's own winning walk, run both as the repo's tests run it (no computer player) and as the real game runs it; (2) an idle run with no orders, to see what the mission does by itself; (3) a plan of my own, changed and tried again when it lost. A loss was only called a problem after several sensible plans, and three hard missions got a second, independent try (`areas/hard-missions.md`).

**The runs.**

| Run | What it did | Result |
|---|---|---|
| Build and the repo's tests | Release build, full test suite | Clean, 7,780 pass |
| Winning walks | 56 missions x 5 tiers, with and without the computer player | Without: 56, 56, 56, 49, 43 wins at tiers 1 to 5. With: 53, 50, 44, 41, 26 (Part 4) |
| Authority campaign | 14 missions, three areas | See Parts 1 to 3 |
| Directorate campaign | 14 missions, three areas | dir_10 and dir_12 only by walk and idle run |
| Left Behind campaign | 14 missions, three areas | See Parts 1 to 3 |
| Expedition campaign | 14 missions, three areas | exp_04 only by walk and idle run |
| Hard missions, second opinion | dir_11, lb_12, lb_11b at tier 3 | lb_12 and lb_11b are winnable, dir_11 only just |
| Tutorial and drills | Every lesson done right and done wrong, three drills, medals | See Part 1 |
| Campaign flow | Unlocks, both branches of all 8 choices, endings, replays, damaged progress files | See Part 1 |
| Skirmish | Each faction against each of the 5 tiers, 2 to 4 players, hand-made and generated maps, all setup options | Tiers 1 to 3 beaten by a plain scripted player with default settings |
| Units and tech | Every unit, building and upgrade of all four factions built and measured against the rules and the README | Costs and effects right apart from the README slips in Part 2 |
| Combat | 63 armed types against every target kind, special abilities, superweapons | Matrix clean apart from #9 and #10 |
| Saves, replays, LAN | 19 skirmish and 3 mission save and load cases, replays, LAN soaks with loss and delay, co-op | All in sync |
| AI against AI | 49 games across factions, tiers and maps | See Part 1 E |
| Window: menus and play | Three areas, 94 screenshots kept | See Part 1 H |
| Text and data | README, How to Play, Field Manual, release notes, every mission's files, all maps, voice files | See Part 2 |

**How sure each item is.** Each item says how it was checked:

- **Re-run by me**: I ran the reproduction again myself, or wrote my own check, after the area run reported it.
- **Area run**: found and reproduced by one of the 29 area runs, with its script and log kept. I read the result and the code it points at but did not run it again.
- **Code read**: seen in the code or data only.

**Difficulty tiers.** The game has five tiers, 1 (Recruit) to 5. Skirmish starts at tier 2. The campaign briefing starts at tier 3. "Default tier" below means those.

**Reproduce lines.** Each names an area folder under `work/` and a script with its arguments, such as `dir-late: play04.cs 2 1 0 0`. The last section says how to run them.

## Part 1: Bugs, most serious first

### A. Breaks a finale, the tutorial or a whole game

#### #1 [Blocker] Directorate finale (dir_04): firing the Sunrise Device the moment it is ready loses the mission
- **What happens:** the Device can be fired from tick 3000 (2:30). The mission script only counts the charge as done when its own timer of 3050 ticks runs out. Fire in those 2.5 seconds and the command post dies, the script sees "not charged yet", fails the "fire" objective and ends the mission as lost, with no message.
- **Expected:** the briefing and the objective say "Fire the Sunrise Device at the Authority Ash Ridge command". A Device shot that destroys the command post should win.
- **Reproduce:** `dir-late: play04.cs 2 1 0 0` gives `FIRE at t3000`, `objective PRIMARY Failed fire`, `won=False tick 3002`. `play04.cs 2 1 0 3060` gives `won=True tick 3062`. My own check `lead: v_dir04_fire.cs` shows the same at tiers 2 and 3.
- **Where:** `data/missions/dir_04/mission.lua:38` (`Mission.Timer("charge", 3050, ...)`) and `:132-151` (`SunriseFired` checks only `state.charged`); `data/rules/buildings.toml:432` (`superweapon_charge_ticks = 3000`). A power dip moves the two clocks further apart.
- **Checked:** Re-run by me.

#### #2 [Blocker] Authority finale (auth_04): the enemy sells the Sunrise Device, so the finale can be won by doing nothing
- **What happens:** when the Directorate computer player runs out of money it sells its dearest building that it does not need. That is always the Sunrise Device. The script treats the sale as "device destroyed" and wins the mission. At tier 2, with no orders at all, the mission is won at 6:34 and every objective, including "Cross the river with a bridgehead of six units", is marked done. In normal play, killing the east Reactor Vent makes the Device vanish at full health 23 ticks later.
- **Expected:** "THE DEVICE IS TO BE DESTROYED" by the player. Doing nothing should end with the Device firing.
- **Reproduce:** `lead: v_auth04_idle.cs` gives tier 2 won at 6:34 (t7883); tiers 1 and 4 lose at 13:20, tier 3 at 7:01, tier 5 at 3:56. `auth-late: a04.cs 2 ventonly` gives `t3523 device hp (gone) p1cash 1500`.
- **Where:** `src/AI/Recruit/EconomyRescue.cs:82-108` and `SellOne` at `:182-206` (spares the yard, refinery, factory, walls and last power plant, but not a superweapon or a building the mission tagged); `data/missions/auth_04/mission.lua:43` (`Trigger.OnDestroyed("device", DeviceDown)`).
- **Checked:** Re-run by me. The same sale hits dir_02 (#11).

#### #3 [Major] Tutorial lesson 2, done exactly as told, kills the whole squad and the tutorial can never go on
- **What happens:** lesson 2 says "Select the squad and right-click the building to attack it." The practice Power Plant belongs to the same computer player as the three riflemen in the camp. When the plant is hit, they walk over and shoot the squad, which keeps firing at the plant. All four riflemen are dead about 20 seconds after the click. In the window the killers never come into view. The player then has no units, the Barracks is not unlocked yet, and the hint keeps repeating "select soldiers, then right-click the enemy building". The plant has lost about 50 of its 400 health.
- **Expected:** the briefing says "NOTHING ON THIS RANGE CAN END YOUR CAREER". The script's own note says the camp riflemen "never leave it" until lesson 7.
- **Reproduce:** `lead: v_tut_lesson2.cs 12 5` (all four dead by 0:22 at tiers 1 to 3, plant at 346 to 350 of 400, still not over five minutes later). In the window: screenshots `work/window-3/09_rc_plant.jpg` to `15_hint.jpg`. `tutorial-drills: tut_trace.cs attack`.
- **Where:** `data/missions/tut_01/mission.lua:26-28` (`AI.Defend(1, "camp")` only sets a rally point); the computer player's base defence answers any hit on its buildings within 14 cells (`src/AI/Recruit/MilitaryManager.cs:42`). The repo's test `tests/Game.Tests/M8_08/TutorialCampHoldsTests.cs` checks an idle player only.
- **Checked:** Re-run by me, and confirmed in the real window.

#### #4 [Major] Tutorial lesson 6 never completes if a refinery was built earlier
- **What happens:** the harvest lesson waits for money to rise by 1,000 above its lowest point. A refinery stores 1,000 and spending takes cash first. A player who built the Power Plant and Refinery early (the sidebar offers both from the start) reaches lesson 6 with storage already full, so no delivery can raise the total. The Scraper hauls for ever and the lesson never ends. The hint says "give the Scraper time to fetch its first load".
- **Expected:** the lesson completes when a refinery stands and a load is delivered.
- **Reproduce:** `tutorial-drills: tut_clumsy.cs earlyref 30000` gives `t30002 (25:00) step=harvest money cash 2100 stored 1000`. Building a second refinery (`earlyref2`) frees it.
- **Where:** `data/missions/tut_01/mission.lua:134-139` (`CheckHarvest`); `src/Sim/Simulation.Economy.cs:27`.
- **Checked:** Re-run by me.

#### #5 [Major] Winning an old save of the campaign branch you did not take crashes the game
- **What happens:** start option B of a choice (say auth_08b), so a save or autosave exists. Quit, then play and win option A. Load the old save and win it: the game throws `InvalidOperationException: mission 'auth_08b' was not taken in the authority campaign` and nothing catches it. Restart or Retry from that loaded game takes the same path.
- **Expected:** the save is refused, or plays as an unrecorded replay with a notice, as co-op already does.
- **Reproduce:** `campaign-flow: cf_break.cs stale` gives `WIN HOOK THREW InvalidOperationException`. It applies to all 8 choice slots.
- **Where:** `src/Game/Campaign/CampaignService.cs:159` (RecordWin) and `:137` (Start); `src/Game/Screens/GameScreen.cs:818` calls the hook bare.
- **Checked:** Re-run by me for the win path. The Restart path is a code read.

#### #6 [Major] A building can be placed on a refinery's dock cell; harvesters then wait for ever and income stops with no message
- **What happens:** the placement check accepts a Power Plant (or any building) on the one cell where harvesters unload, and accepts a refinery whose dock is under another building. The Scraper fills up, drives back and sits in "Return" for the rest of the game. Money never rises. Nothing tells the player why.
- **Expected:** the dock cell is kept free. The repo already fixed this for the computer player (decision D-157) but not for the human.
- **Reproduce:** `units-auth-dir: dockblock.cs block` gives `CanPlace power on dock cell: Ok` and cash flat at 7,700 for ten minutes; `dockblock.cs clear` earns normally. `skirmish-auth-dir: harv.cs` (refinery placed above the yard).
- **Where:** `src/Sim/Simulation.cs:503-523` (`CanPlace` has no dock or exit check); the AI's version is `src/AI/Recruit/PlacementSearch.cs:54`, `:131`. The sidebar ghost uses the same check (`src/Game/Ui/Sidebar/SidebarPanel.cs:328`).
- **Checked:** Re-run by me.

#### #7 [Major] auth_10: a tree stands on the pre-placed refinery's dock, so the mission has no income at all
- **What happens:** the mission's refinery at (20,38) docks at (21,37), and the map has a tree there. Both scrapers sit in "Return" beside it for the whole mission and stored money stays 0, even after a direct Harvest order. The player has only the 5,000 starting cash.
- **Expected:** the briefing says a working refinery stands on the beach.
- **Reproduce:** `auth-late: a10dock.cs auth_10` gives `refinery (20,38) dock (21,37) passable=False ... overlay=Tree`; `a10eco.cs auth_10` gives `cash 5000 stored 0` from t500 to t4000.
- **Where:** `data/missions/auth_10/mission.toml:109-112`; `data/maps/tern_point.map.toml` (made by `tools/maps/make_tern_point.py`).
- **Checked:** Re-run by me.

#### #8 [Major] Skirmish: an Expedition player whose Command Ship stays at sea is never beaten, so the game never ends
- **What happens:** a Command Ship that has not landed counts as a base for ever, and the computer player never attacks it. Against a tier 5 Authority the game was still running at 40:00 with the ship at full health and the enemy at 106 riflemen and 17 tanks. Parked a few cells off the enemy base it was never shot at.
- **Expected:** a skirmish ends. Either the computer hunts the last ship or a ship that never lands stops counting after a while.
- **Reproduce:** `skirmish-lb-exp: edges.cs sea` gives `[30:00 t36000] parked at sea | over=False`; `edges.cs sinkenemy`; `player.cs Expedition Authority 5 glass_coast_e1.map.toml 40 idle`.
- **Where:** `src/Sim/Simulation.Production.cs:632-639`; `src/Sim/Simulation.NoRebuild.cs:60-75`; `src/AI/Recruit/MopupPlan.cs` (no naval targets found).
- **Checked:** Re-run by me.

#### #9 [Major] A direct Attack order is ignored when only the unit's second or third weapon can hit the target
- **What happens:** a Destroyer ordered to attack a dived submarine or an aircraft does nothing: no move, no shot. The same for a Missile Sub onto a submarine and a Patrol Launch onto infantry on the beach. The extra weapons do fire by themselves once something is in reach, and Attack-Move works, but the plain right-click is dropped.
- **Expected:** the tooltip calls the Destroyer a "gun warship that detects submarines, with depth charges and an anti-air mount". A right-click on a submarine should hunt it.
- **Reproduce:** `combat-lb-exp: orders.cs dd`, `orders.cs ddair`, `orders.cs launch`, `orders.cs msub`.
- **Where:** `src/Sim/Simulation.Combat.cs:516-518` (checks the first weapon only); `src/Game/Controls/OrderController.cs:66-73` does the same for the cursor.
- **Checked:** Area run.

#### #10 [Major] The Ash Sower dies of its own radiation before its target does
- **What happens:** ordered onto a Sealed Carrier, the Ash Sower parks beside it and both stand in the radiation it lays. The Sower (250 health) is dead at tick 260 with the Carrier still at 93. Against a building it does nothing and still dies. The Ash Thrower does the same against vehicles and buildings.
- **Expected:** the Archive says the Sower "leaves a field of lingering radiation that does the work for it. Drivers wear lead aprons". It costs 800.
- **Reproduce:** `combat-auth-dir: ash.cs dir_ash_sower auth_carrier` gives `t260 att DEAD tgt hp93`; `ash.cs dir_ashthrower auth_carrier`.
- **Where:** `data/rules/vehicles.toml:334-350` (no radiation resistance); `data/rules/weapons.toml:215-221` (range 1.5 cells); `data/rules/warheads.toml:108-112`.
- **Checked:** Area run.

### B. The computer player undoes the mission's own set pieces

One cause runs through this group. Mission scripts place guards, convoys, relief columns and story buildings for a player that the built-in computer player also runs. That computer player then sells the buildings when it is broke, sends every idle unit to its "defend" point, and sets harvesters to work. The scripts were written as if it did none of that (Part 4 says why the tests did not show it). #2 and #3 above have the same cause.

#### #11 [Major] dir_02: the three road posts and the depot fall by themselves
- **What happens:** the Authority computer player spends its 1,500, has no harvester, and sells the three searchlight masts (the "posts" objective) and the road depot (the hidden bonus). With no orders: "All three road posts are down" at 3:06 and "The road depot is destroyed" at 3:10. The sales also call the reserve waves.
- **Expected:** the player removes the posts ("use the sapper on the mast").
- **Reproduce:** `dir-early: d2_posts.cs 2` (masts vanish at full health while the enemy's cash jumps).
- **Where:** `src/AI/Recruit/EconomyRescue.cs:182-206`; `data/missions/dir_02/mission.lua`.
- **Checked:** Re-run by me.

#### #12 [Major] dir_02: the convoys join the enemy's main base, so "destroy both convoys" means storming it
- **What happens:** each convoy is handed to the Authority computer player. The scraper goes harvesting for it and the jeeps drive to its home base and stand guard. The objective needs every convoy unit dead. A player who takes the posts first, as the briefing order suggests, then faces a full base (at tier 2: factory, turret, 3 to 5 tanks, about 25 infantry by 8:00). One honest plan sat at its gate for 13 minutes. The repo's own walk loses at tiers 2 to 5.
- **Expected:** "Two convoys run between the posts". Convoy one is sent to the north post, not to the base.
- **Still winnable:** yes, by waiting on each convoy's road before it appears (won at 2:10 at tier 2), but nothing tells the player.
- **Reproduce:** `dir-early: d2_track.cs 2 36000`; `d2_win2.cs 2` (stuck); `d2_win3.cs 2` (the ambush that wins).
- **Where:** `data/missions/dir_02/mission.lua` (`Convoy()`, `AI.Defend(1, "home")`); `src/AI/RecruitAi.cs:222-238`.
- **Checked:** Re-run by me (the convoy tracking); the plans are an area run.

#### #13 [Major] dir_03: the relief columns walk to the enemy base, and the mission can then sit with no end
- **What happens:** when the pad a column was sent to is already the player's, the column goes on to the Authority home base and stands on guard there. "Destroy both relief columns" then means storming the base. The player has no harvester in this mission. One run sat at 15:48 with both pads taken, the relief objective open, no money and no way to end.
- **Expected:** "THE TENANCY WILL SEND RELIEF COLUMNS ... BREAK BOTH". The columns should come to the pads and fight.
- **Reproduce:** `dir-gaps: play03.cs 2` and `play03b.cs 2` (tracks the column units to (79,79), on Guard).
- **Where:** `data/missions/dir_03/mission.lua:31` (`AI.Defend(1, "home")`), `:86-109`.
- **Checked:** Area run. Not tried: meeting the columns on arrival, which probably wins (the walk wins tiers 1 to 4).

#### #14 [Major] Script-placed guards leave their posts at once (dir_01, dir_05, and probably dir_08)
- **What happens:** in dir_01 the north-east picket (the bonus target) walks to the enemy base within 15 seconds, so the bonus means attacking the base. In dir_05 the three groups that guard the plants are walking home by tick 100 and are gone by tick 400, so the night raid's guards do not guard. In dir_08 several road patrols were seen walking away from their patrol zones.
- **Expected:** dir_01 briefing: "A Tenancy picket sits to the north-east. It has eyes on your shaft."
- **Reproduce:** `dir-early: d1_play.cs 2` (line "picket now:"); `d5_watch.cs 3`.
- **Where:** `AI.Defend` in `data/missions/dir_01/mission.lua:26`, `dir_05/mission.lua`, `dir_08/mission.lua:32`; `src/AI/RecruitAi.cs:222-238`.
- **Checked:** Area run.

#### #15 [Major] exp_06: both "north road" columns are parked in the battery, so the landing is never attacked
- **What happens:** the script sends two Authority columns at the beach and announces them. The computer player, told to defend the battery, pulls both back and they stand on guard inside it. A player who lands and then does nothing is never attacked and the mission runs past 30:00 with two objectives open.
- **Expected:** "Authority column on the north road!" should be followed by a column.
- **Reproduce:** `exp-gaps: e6where.cs 2`; `deployidle.cs exp_06 2 16 46`.
- **Where:** `data/missions/exp_06/mission.lua:34` against `:171-184`.
- **Checked:** Area run.

#### #16 [Major] Left Behind finale (lb_04): at tier 3 and up the counter-landing walks back to its beach, so holding the camp loses
- **What happens:** the objective is "Break the Expedition's counter-landing at the camp". At tier 3 the landed marines are called back to the beach. An army that holds the camp, as told, never meets them, the objective never completes and the mission is lost at 14:30. Attacking the beach wins (5:32 at tier 3).
- **Expected:** doing what the objective says should not lose.
- **Reproduce:** `lb-late: l04.cs 3 hold` (lost 14:30) against `l04.cs 3 go` (won) and `l04.cs 2 hold`.
- **Where:** `data/missions/lb_04/mission.lua:37` (`AI.Defend(1, "beach")`), `:112-124`, `:185-205`.
- **Checked:** Re-run by me.

#### #17 [Major] lb_01: the convoy's scrapers drive off at tick 1, the ambush never happens and the mission is won in 1:10
- **What happens:** the two "convoy" scrapers belong to a neutral player, but any idle harvester starts harvesting after 3 seconds. They drive into the player's entry column and are dead at 0:22 with no order given. The mission is then won the moment the Mother Rig is unpacked (1:10), a minute before "the convoy leaves the depot".
- **Expected:** "WHEN THE CONVOY LEAVES THE DEPOT, TAKE IT AT THE CROSSING". The design note says the script drives the scrapers.
- **Reproduce:** `lb-early: l1_scrapers.cs 2`; `l1_play.cs 2` gives `won=True t1401 1:10`.
- **Where:** `src/Sim/Simulation.Economy.cs:132-150` (idle harvesters of any player resume harvesting); `data/missions/lb_01/mission.toml`.
- **Checked:** Re-run by me.

#### #18 [Minor] lb_06: six of the nine "derailed train cars" drive off the rails at the start
- **What happens:** the six scraper cars start harvesting at tick 1 and park on the ash 6 to 7 cells south. The objective marker points at empty rails. The mission still works.
- **Reproduce:** `lb-early: l6_cars.cs 2`. **Where:** `data/missions/lb_06/mission.toml` (car1 to car6); same cause as #17.
- **Checked:** Area run.

#### #19 [Minor] lb_08b: the hidden "bring the loudspeaker truck home" bonus completes by itself
- **What happens:** the Kettle's truck is a hauler, which is a harvester. Twenty seconds after any unit touches the Kettle's yard it has driven to camp by itself and the bonus is done.
- **Reproduce:** `lb-gaps: l8_break.cs idlehauler 2 lb_08b`. **Where:** `data/missions/lb_08b/mission.lua` (`KettleFound`, `CheckMission`); `data/rules/vehicles.toml:407`.
- **Checked:** Area run.

#### #20 [Minor] lb_08: the same bonus counts any hauler, so one you build yourself completes it
- **What happens:** the check counts any hauler in the far zone, not the Kettle's tagged truck. A newly built hauler driven east completes the bonus at 0:59 while the Kettle's truck sits in camp.
- **Reproduce:** `lb-gaps: l8_break.cs ownhauler 2`. **Where:** `data/missions/lb_08/mission.lua` (the `speaker` check).
- **Checked:** Area run.

#### #21 [Minor] lb_09: the hidden bonus crawler is shot by the Directorate's own escort within a minute
- **What happens:** the broken crawler belongs to a third player, and the passing escort destroys it at 0:38 (tier 5) to 0:52 (tier 2). The "retune it with a Tinker" bonus is gone unless the player races there in the first half minute.
- **Reproduce:** `lb-late: l09b.cs 5`. **Where:** `data/missions/lb_09/mission.toml:162-164`; `mission.lua:143`.
- **Checked:** Area run.

### C. Missions that win themselves, and objectives that complete with no play

#### #22 [Major] exp_05: "Clear the wreck" completes with every scavenger alive; the mission is won in 23 seconds at every tier
- **What happens:** the wreck's guard walks north out of the wreck zone within 15 seconds. The script only counts enemies inside the zone, so "The wreck is clear" fires at 0:16 with the whole guard alive 12 to 17 cells away. The hover takes the log and leaves. Won at 0:23 at tiers 1, 2, 3 and 5 without a shot.
- **Expected:** "Clear the wreck and take the signal log". The guard should hold the wreck, or the check should count the guard.
- **Reproduce:** `exp-early: e5_clear.cs`; `e5.cs 2 plain`.
- **Where:** `data/missions/exp_05/mission.lua` (`Poll`, about line 104; guard made about line 26 with no hold order).
- **Checked:** Re-run by me.

#### #23 [Major] exp_10: won without the party coming back
- **What happens:** the win counts any three of the player's units on the south beach once the stock is loaded. Leave the Divers on the beach, send the Ironbound up, and the mission is won the tick loading ends (1:23), with the Ironbound still at the far end of the map. The return run, the hardest third of the mission, is skipped.
- **Expected:** "Get the party back to the south beach before the launch leaves".
- **Reproduce:** `exp-late: e10_play2.cs 2`.
- **Where:** `data/missions/exp_10/mission.lua:127` (`Actor.CountInZone("landing", 0) >= 3`).
- **Checked:** Re-run by me.

#### #24 [Major] exp_11 and exp_11b are won by doing nothing at the default tiers
- **What happens:** the pre-placed SAM Mounts beat every raid. With no orders exp_11 is won at 6:09 at tiers 1 to 3, and exp_11b at 8:21 at tiers 1 to 4. Idling loses only from tier 4 (exp_11) and tier 5 (exp_11b).
- **Expected:** the start line asks the player to "Raise SAM Mounts and a Flight Deck, and hold it".
- **Reproduce:** `exp-late: idle.cs exp_11 2`, `idle.cs exp_11b 3`; `exp-gaps: idle.cs exp_11 4`, `idle.cs exp_11b 4`.
- **Where:** raid sizes in `data/missions/exp_11/mission.lua:94-116` and `exp_11b/mission.lua:116-138` against 6 and 8 pre-placed `exp_sam`.
- **Checked:** Re-run by me (tiers 2 and 3); tier 4 is an area run.

#### #25 [Major] exp_09: "Fly a Skyhook to the dune pocket" completes at tick 0
- **What happens:** the stranded pioneers are created as the player's own units inside the pocket, so the "player enters the pocket" trigger fires on them at once. The objective completes, the arrival lines play and the camera jumps away from the airstrip before any order.
- **Reproduce:** `exp-late: idle.cs exp_09 2` gives the pocket message at `[0:00 t0]` and `objective PRIMARY Completed reach`.
- **Where:** `data/missions/exp_09/mission.lua:36` and `:39`.
- **Checked:** Re-run by me.

#### #26 [Minor] dir_07: the core moles can tunnel straight to the hatch yard and skip the whole escort
- **What happens:** the two moles that carry the core can burrow. Ordered straight home at 2:30 they arrive untouched and the mission is won at 3:10 at tiers 3 and 5, before the road cut-off column even appears. The surface escort the briefing describes lost at tiers 3 and 5.
- **Reproduce:** `dir-gaps: play07.cs 5 rush` against `play07.cs 3`.
- **Where:** `data/missions/dir_07/mission.lua` (`CoreSurfaces`, `CheckCore`); `data/rules/vehicles.toml` (`[dir_mole] locomotion = "burrow"`).
- **Checked:** Area run.

#### #27 [Minor] exp_07: the convoy is never in danger, even at tier 5
- **What happens:** ordering the four tenders straight up the deep water wins at 1:10 at tiers 1, 2 and 5 with the tenders almost unhurt. The cliff rocket crews, the destroyer and the cape gun barely touch them.
- **Reproduce:** `exp-early: e7.cs 5 dash`. **Where:** `data/missions/exp_07/mission.toml` (deep water at x 0 to 5, nests at x 9 to 14).
- **Checked:** Area run.

#### #28 [Minor] exp_09: won in one trip in under two minutes at every tier
- **What happens:** tiers 4 and 5 end on the same tick as tier 3 (t2301). The later bands, patrols and fighters arrive after the lift is done.
- **Reproduce:** `exp-gaps: e9.cs 5`. **Where:** `data/missions/exp_09/mission.lua:43-48`, `:108-142`.
- **Checked:** Area run.

#### #29 [Minor] lb_01: "raise a camp" is never checked
- **What happens:** the objective and briefing ask for power and a Muster Rig. The script completes it when the Mother Rig is unpacked. With #17 the win comes on the unpack tick.
- **Where:** `data/missions/lb_01/mission.lua` (`CheckMission`). **Checked:** Area run.

#### #30 [Minor] exp_10: the hatch need not be blown by the Divers, and the "depot hall" is on the near side of it
- **What happens:** Ironbound walking past blow the hatch by themselves ("THE DIVERS WILL BE NEEDED AT THE HATCH"). The hall zone lies south of the wall, on the approach side.
- **Reproduce:** `exp-late: e10_play2.cs 2`. **Where:** `data/missions/exp_10/mission.toml:61`; `mission.lua` (`HatchBlown`).
- **Checked:** Area run.

#### #31 [Minor] lb_05: the hidden "take the Mother Rig whole" bonus counts the player's own Mother Rig
- **What happens:** the check counts any Mother Rig of the player in the well zone. Packing and unpacking your own rig there would award it with no capture.
- **Where:** `data/missions/lb_05/mission.lua` (`CheckMission`). **Checked:** Code read, not run.

#### #32 [Polish] lb_11: the hidden "all six home" bonus cannot be missed
- **What happens:** when the pen falls the six walk home by themselves and the bonus completes 20 seconds later in every run.
- **Reproduce:** `lb-late: l11b.cs 3`. **Checked:** Area run.

### D. Missions that cannot end, and clocks that mislead

#### #33 [Major] lb_09: the clock on screen says 3:30, but the mission is lost after about one minute
- **What happens:** the timer "Crawlers on the air at the rigs" runs 3:30. The crawlers reach the rigs at 1:02 to 1:06 and the mission is lost with about 2:25 still showing. The warnings "well down the dunes" (1:15) and "close to the rigs" (2:20) are timed for after the loss. A player has to move the whole party within the first 30 to 35 seconds.
- **Expected:** the clock and the warnings match when the crawlers arrive.
- **Reproduce:** `lb-late: idle.cs lb_09 3 36000` gives the loss at 1:02 with `timer air ... (2:27 left)`; `lb-gaps: l9_play.cs 3 hunt 30` wins, `hunt 40` loses.
- **Where:** `data/missions/lb_09/mission.lua:7` (`CLOCK = 4200`), `:49-51`, `:126-131`.
- **Checked:** Re-run by me.

#### #34 [Major] auth_01 at tiers 4 and 5: once the escort is dead the mission can be neither won nor lost
- **What happens:** playing as the briefing says (scrapers kept back, escort fights), the second raid kills the escort. The raiders then stand on the site and never hunt the scrapers. "Hold" needs every raider dead, the player has 3,500 cash and nothing to spend it on, and there is no timer and no loss. The run sat unchanged from 2:00 to 11:40.
- **Expected:** a loss, or a way back.
- **Reproduce:** `auth-early: a1_play.cs 5` (also `4`).
- **Where:** `data/missions/auth_01/mission.lua` (`CheckRaids`, line 119 on; the only loss path is `ScraperLost`).
- **Checked:** Re-run by me (tier 5).

#### #35 [Minor] exp_03: losing the last building ends the game with no defeat message and objectives still open
- **What happens:** the game ends in the same tick the Landing Depot falls, before the script's check can fail the mission. Outcome is blank and the "depot lost" line is never shown.
- **Reproduce:** `exp-late: e03_idle.cs`. **Where:** `data/missions/exp_03/mission.lua:50-54`. **Checked:** Area run.

#### #36 [Minor] exp_10: with one or two survivors the mission cannot be won and only ends on the 6:00 timer
- **What happens:** the win needs three units on the beach; the loss needs all dead. Nothing tells the player "three".
- **Where:** `data/missions/exp_10/mission.lua:127`. **Checked:** Code read.

#### #37 [Minor] dir_06: a Smelter Vent built one cell outside the marked zone counts for nothing, with no message
- **What happens:** the vent only counts with its corner inside the scrap field zone, which is almost full of start buildings (10 legal cells of 70). Built one row south it stands and draws power, the objective stays open and the mission cannot go on until a second one is built inside.
- **Reproduce:** `dir-early: d6_smelter.cs`, `d6_cells.cs`. **Where:** `data/missions/dir_06/mission.lua` (`CheckBuild`). **Checked:** Area run.

#### #38 [Minor] auth_05: after a captured hatch, losing the whole column does not end the mission
- **What happens:** the captured hatch keeps the player "alive", so the game runs on from 1:09 to the 8:00 timer with nothing to do.
- **Reproduce:** `auth-early: a5_play.cs 5 1,2,3,P 1 1`. **Where:** `data/missions/auth_05/mission.lua` (`Trigger.OnAllDestroyed(0, ColumnLost)`). **Checked:** Area run.

#### #39 [Minor] auth_02: "fortify" stays done after the turrets are sold
- **What happens:** build the two turrets, sell them, and the mission is still won with the fortify objective complete.
- **Reproduce:** `auth-mid: p2.cs 3 sellturrets`. **Where:** `data/missions/auth_02/mission.lua` (`CheckFortify`, `ReliefArrives`). **Checked:** Area run.

#### #40 [Minor] dir_04: after the charge, the command post falling to anything shows "The Sunrise has fired"
- **Where:** `data/missions/dir_04/mission.lua:132-151`. **Checked:** Code read.

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #41 | Polish | Five missions never end and nothing happens if the player does nothing: auth_01, dir_01, lb_01, and exp_01 and exp_06 while the Command Ship stays at sea. All timers and waves start only after the first step. | Each mission's `mission.lua` start; `auth-early: idle.cs auth_01 5`, `exp-early: idle.cs exp_01 2` | Area run |
| #42 | Polish | exp_08 and exp_08b: when all five tanks are lost the game runs on for minutes with only the unarmed hover, until the cells timer. | `data/missions/exp_08b/mission.lua` (`PartyLost`) | Area run |
| #43 | Polish | lb_03: a hidden limit of eight hatch waves ends the mission at 11:20 with "The camp is overrun" while the camp stands untouched. No clock or wave count is shown. | `data/missions/lb_03/mission.lua:9` | Area run |
| #44 | Polish | exp_04: a completed "hold" objective is turned to Failed when the depot falls later. | `data/missions/exp_04/mission.lua:67` | Area run |
| #45 | Polish | Objectives are left "Active" at the end: the other objectives after a loss (exp_05, exp_08, exp_08b), and shown bonuses after a win (auth_05 logbook, auth_06 spur, auth_09 stand, auth_08 pump). | Mission scripts | Area run |

### E. Combat, units and skirmish

#### #46 [Major] An Attack-Move squad stood still and died to two riflemen it could have shot (dir_05, cause not traced)
- **What happens:** at tier 3, eight conscripts on Attack-Move stopped at (25,11) and stood there while two Authority riflemen at (27,9) killed them all. The same squad given a direct Attack order on those riflemen fights and wins. The Authority rifle reaches 768 against the conscripts' 640, so the squad may be stopping at a point where it is in the enemy's reach but the enemy is not in its own.
- **Expected:** Attack-Move closes to its own weapon range.
- **Reproduce:** `dir-early: d5_dbg.cs 3` against `d5_dbg2.cs 3 attack`.
- **Where:** not traced. Start at the Attack-Move target pick in `src/Sim/Simulation.Combat.cs`.
- **Checked:** Area run. One case; I do not know how wide it is.

#### #47 [Minor] Skirmish defeat rules are not what the game tells the player
- **What happens:** a player with no buildings is beaten even with a whole army alive, and a player who cannot rebuild is beaten after two minutes. How to Play says "destroy everything the enemy has". Nothing mentions the two-minute rule or shows a countdown.
- **Reproduce:** `skirmish-win: defeat.cs`. **Where:** `src/Sim/Simulation.NoRebuild.cs:83-90` (decision D-173); `src/Game/Screens/HowToPlayContent.cs:43`.
- **Checked:** Area run.

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #48 | Minor | A Command Ship told to deploy away from the coast silently does nothing. No message says it needs a beach. | `src/Sim/Simulation.BurrowMove.cs:357-367`; `skirmish-lb-exp: edges.cs offcoast` | Area run |
| #49 | Minor | A loaded Landing Craft right-clicked on a beach cell that does not touch water drops the order. | `src/Sim/Simulation.Landing.cs:35`; `src/Game/Controls/LandingOrders.cs:32-33`; `combat-lb-exp: lc.cs` | Area run |
| #50 | Minor | The Second Drift target circle is drawn 5 cells wide but the storm hits 6. | `src/Sim/Simulation.Superweapon.cs:220-224`, `:38`; `data/rules/warheads.toml:163`; `combat-lb-exp: superw.cs drift` | Area run |
| #51 | Minor | A Tow Truck outruns the rig it is towing and the tow breaks. | `src/Sim/Simulation.Effects.cs:31-34`, `:153-156`; `combat-lb-exp: lbspec.cs tow` | Area run |
| #52 | Minor | The target of a superweapon gets no launch alert, though the README and How to Play read as if both sides are warned. | `src/Game/Alerts/AlertDeriver.cs:121-131` (decisions D-089, D-099); `combat-auth-dir: sw2.cs auth` | Area run |
| #53 | Minor | A player's own superweapon radiation kills their own units and nothing warns of it. | `data/rules/warheads.toml:101-106` | Area run |
| #54 | Minor | lb_12 starts at supply 40 of 30 and lb_11 at 30 of 20, so nothing can be built until units die, and the starting cash is dead weight. | `src/Sim/Simulation.Supply.cs:141-148`; `lb-late: tr.cs lb_12` | Area run |
| #55 | Minor | The Left Behind computer player stops spending once its storage is full and sits on its money. | `src/AI/Recruit/LeftBehindRecruitFaction.cs:20-46`; `areas/skirmish-lb-exp.md` | Area run |
| #56 | Minor | The Expedition computer player banks money and fields a small army. The lb_12 fleet does the same at tiers 1 and 2. | `areas/skirmish-lb-exp.md`, `areas/ai-players.md` | Area run |
| #57 | Minor | The Authority computer player loses or sells all its Ration Halls and sits at supply 200 of 20, unable to build. | `areas/skirmish-lb-exp.md` | Area run |
| #58 | Minor | Some AI against AI games freeze with both sides out of money and neither attacking (Directorate tier 2 against tier 1, Glass Coast, seed 8). | `areas/ai-players.md` | Area run |
| #59 | Minor | An Expedition tier 2 computer player lost to a tier 1 on Glass Coast in 1 game of 6. | `areas/ai-players.md` | Area run |
| #60 | Minor | Skirmish setup says "no key" and refuses the AI commander for a local server that needs no key. | `src/Game/Screens/SkirmishSetupScreen.cs:417-418` against `src/AI/Llm/ProviderFactory.cs:8-17` | Code read |
| #61 | Minor | Generated maps with the "Zoned" and "Stamps" options are not mirror-fair in 9 of 36 seeds tried. | `areas/skirmish-win.md`, `areas/data-integrity.md` | Area run |
| #62 | Polish | Nothing tells the player that storage is full and harvested ore is being wasted. | `areas/skirmish-auth-dir.md` | Area run |
| #63 | Polish | A beaten tier 5 computer player with nothing left lingered nine minutes before the game ended (16:40 to 25:58). | `areas/skirmish-win.md` | Area run |
| #64 | Polish | When a needed building is lost, queued items freeze and hold their money with no message. | `areas/units-auth-dir.md` | Area run |
| #65 | Polish | Flak Vests and Signals Net change every faction's unit types, not only the buyer's faction. | `data/rules/techs.toml:28`, `:84`; `areas/units-auth-dir.md` | Area run |
| #66 | Polish | The Marksman does 8 damage a shot against the Rifleman's 9. | `data/rules/weapons.toml`; `areas/combat-auth-dir.md` | Area run |
| #67 | Polish | Games with the AI commander are not repeatable from the seed. | `src/AI/Llm/Commander.cs:124-148` | Code read |
| #68 | Polish | The "standard" tier differs by screen: skirmish starts at tier 2, the campaign at tier 3, and the release notes call tier 3 standard. | Setup and briefing screens | Area run |
| #69 | Polish | Two `AI.Wave` calls close together merge into one wave. The mission API notes do not say so. | `src/AI/RecruitAi.cs:239-243`; `docs/missions/api.md` | Code read |
| #70 | Polish | "Super hard (LLM)" with no key set still gives the computer its +50% bonus, with no commander. | `areas/ai-players.md` | Area run |
| #71 | Polish | The map rustbelt_m2 has no ore within 14 cells of a start. | `areas/data-integrity.md` | Area run |

### F. Saves, campaign flow and LAN

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #72 | Minor | Dialogue lines that were queued when the game was saved are lost on load. | `src/Scripting/MissionHost.cs:79`, `:368-369`; `saves-replays-lan: dlg.cs dir_04 100` | Area run |
| #73 | Minor | The save header has no checksum. A flipped byte, a local player of 9 or a tick of -5 all load. | `src/Game/Saves/GameSaveFile.cs:89-110`; `saves-replays-lan: aiflip.cs`, `hdr.cs` | Area run |
| #74 | Minor | The `lan host` tool counts a joiner with the wrong build, then refuses the right one because the seat is taken. | `src/Net/LanPeer.cs:149`, `:318` | Area run |
| #75 | Minor | The faction screen says a campaign "opens after act 2" or "act 3", but it opens after mission 4 and mission 8. | `src/Game/Campaign/FactionPickModel.cs:46-63`; `campaign-flow: cf_pick.cs` | Area run |
| #76 | Minor | The Authority ending is the same on every path through the choices. | `data/campaigns/authority_ending.toml:17-18`, `:29` | Area run |
| #77 | Minor | Replaying an early mission from the mission list gives later tech (39 ids against 17 on first play). | `src/Game/Campaign/CampaignService.cs` (`AllowListFor`) | Area run |
| #78 | Minor | The Archive entry "What the Mast Carried" unlocks only through exp_08b, so players who take exp_08 never see it. | `data/archive/faction_expedition.toml:106` | Area run |
| #79 | Minor | Some ending slides show only for wins at tier 4 and up, and nothing says so. | `data/campaigns/left_behind_ending.toml` (slide 05); `expedition_ending.toml:28`; `src/Game/Campaign/EndingDef.cs:8` | Code read |
| #80 | Polish | A save of a user map stores a `user:` rooted path. | `src/Game/Saves/GameLoader.cs:126-133` | Code read |
| #81 | Polish | The Tools program's usage text is out of date. | `src/Tools/Cli.cs:28-32` | Area run |
| #82 | Polish | A damaged progress file shows a raw technical notice, and it repeats each time the menu opens. | `src/Game/Campaign/CampaignProgress.cs:186`; `src/Game/Screens/MainMenuScreen.cs:54-63`, `:130` | Area run |
| #83 | Polish | A bad `[choice]` entry in the progress file locks the campaign with no message. | `areas/campaign-flow.md` | Area run |
| #84 | Polish | In the LAN lobby the joiner sees "(you)" beside the host's name. | `src/Game/Screens/LobbyScreen.cs:524`; `areas/window-3.md` | Area run, real window |
| #85 | Polish | The lobby says "Player 2 left (left)." | `src/Net/LobbyHost.cs:244` | Area run, real window |
| #86 | Polish | The save list shows "vs recruit tier 2" for a Regular (tier 2) game. | `src/Game/Saves/GameSaveHeader.cs:80` | Area run, real window |
| #87 | Polish | Small LAN text slips: "Join as: player", "At least two slots must be open", and the map shown as "rustbelt m2". | `areas/window-3.md` | Area run, real window |

### G. Tutorial and drills (the rest)

#### #88 [Major] A drill loaded from a save or from Continue loses its medal, and Restart turns it into a tier 1 game
- **What happens:** the medal scoring and the drill's fixed tier are wired only when a drill starts from the Drills menu. Loaded from a save, the drill ends with no medal screen and no best time, and Restart starts it at tier 1.
- **Where:** `src/Game/Screens/GameScreen.cs:333-340`, `:299-301`; `src/Game/Campaign/CampaignFlow.cs:73-79`; `src/Game/Drills/DrillFlow.cs:18-35`; `src/Game/MissionGame.cs:137`.
- **Checked:** Code read. Not run in the window.

#### #89 [Major] Raid drill: with the real computer player on, the repo's own winning walk earns "No medal", and ten other plans lost
- **What happens:** the repo's walk wins at tier 3 in 3:08 with 2 units kept. Bronze needs 3:10 and 3 kept, so the result is "No medal". Ten plans of my own all lost. The repo's test for this drill runs without the computer player.
- **Reproduce:** `tutorial-drills: drill_raid.cs walk 3`. **Where:** `tests/Game.Tests/S47/S47DrillTests.cs:108-120`; `data/missions/drill_raid/`.
- **Checked:** Area run. Partly a lead: a better plan may exist, but the test gap is real.

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #90 | Minor | Selling the Construction Yard in the tutorial gives defeat two ticks later, or a dead end with nothing to build. | `tutorial-drills: tut_clumsy.cs sellyard`, `sellyard2` | Area run |
| #91 | Minor | The Hold drill ends with "Your force is gone" while the turrets still stand. | `data/missions/drill_hold/mission.lua:43`; `tutorial-drills: drill_hold.cs mix` | Area run |
| #92 | Minor | A drill writes a campaign autosave, which lights up Continue on the main menu. Continue after a lost skirmish reopens that game from 0:00. | `src/Game/Screens/GameScreen.cs:1001`, `:1222-1227`; `src/Game/Saves/Autosave.cs` | Area run, real window |
| #93 | Polish | The Hold drill is scored by losses, but the drill lists show a best time. | `src/Game/Drills/DrillText.cs:45-46`; `DrillEndModel.cs:47-50` | Area run |
| #94 | Polish | Tutorial wording: "Structure tab" (the tab is "Structures"), a fixed "(E)" key even after rebinding, "5-minute tutorial", and the Hold briefing's "one turret and a power plant" (there are two plants). | `data/missions/tut_01/locale.toml`; `drill_hold/briefing.md` | Area run |
| #95 | Polish | A drill briefing says the medal limits "are shown when you finish", but the menu already shows them. | Drill briefings | Area run |

### H. Screens (seen in the real window)

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #96 | Minor | A locked gate building's tooltip names the building itself as what it needs. | `src/Game/Ui/Sidebar/TierGrouping.cs:175`, `:179` | Area run, real window |
| #97 | Minor | On the end screens BUILT and LOST count units only while KILLS counts buildings too, so the columns do not add up. | `src/Game/Ui/SpectatorTable.cs:66`, `:72` | Area run, real window |
| #98 | Minor | Sidebar contents overlap the round button and the hints at 100% and 150% UI scale. | `src/Game/Ui/Sidebar/SidebarPanel.cs` | Area run, real window |
| #99 | Minor | The Left Behind sidebar's item names and supply line are almost unreadable against its skin. | Sidebar skin, Left Behind | Area run, real window |
| #100 | Minor | Picking the Expedition on a map with no coast cuts the reason off: "needs a map with a la...". | `src/Game/Skirmish/ExpeditionSetup.cs:47` | Area run, real window |
| #101 | Minor | On the Controls page, long text and the key-conflict message run outside the panel. | `src/Game/Screens/ControlsScreen.cs:316-323`, `:348` | Area run, real window |
| #102 | Minor | Map editor: validation messages are cut with "...", and "Mirror diag" is cut at 1280x720. | `src/Game/Screens/MapEditorScreen.cs:481`, `:490`, `:335` | Area run, real window |
| #103 | Minor | The tutorial briefing says the objective list is "ON THE RIGHT". It is on the left. | `data/missions/tut_01/briefing.md:15` | Area run, real window |
| #104 | Polish | A mission's defeat screen gives no reason and shows the skirmish score table. | End screen | Area run, real window |
| #105 | Polish | Graph axis labels read 0, 2, 5, 7, 10 (rounded from 2.5 steps). | `src/Game/Screens/GraphsScreen.cs:151` | Area run, real window |
| #106 | Polish | Some keys show as bare punctuation in hints. | `src/Game/Ui/Sidebar/SidebarPanel.cs:979`; `src/Game/Controls/GameKeys.cs` | Area run, real window |
| #107 | Polish | UI scale and text size do not change the Settings page itself, and sidebar tab captions are uneven. | `src/Game/Ui/Sidebar/SidebarPanel.cs:408-410` | Area run, real window |
| #108 | Polish | The replay viewer has no minimap. | Replay screen | Area run, real window |
| #109 | Polish | The map editor keeps a map name with characters that are unsafe in a file name. | Map editor | Area run, real window |
| #110 | Polish | A refusal sentence in skirmish setup stays on screen after its cause is fixed. | Skirmish setup | Area run, real window |
| #111 | Polish | Briefings auto-scroll, so the first lines are gone before a slow reader sees them. | `src/Game/Screens/BriefingScreen.cs:203` | Area run, real window |
| #112 | Polish | Small things: the drill title is shown twice, test maps appear in the editor's Open list, a tier is shown on a human slot, the Settings font is small, lock text is in lower case. | `areas/window-menus.md`, `areas/window-play.md` | Area run, real window |

## Part 2: Inconsistencies (text against game)

### Mission text

| # | Severity | Where it reads | What the game does | Checked |
|---|---|---|---|---|
| #113 | Minor | lb_12 radio says "about six minutes" and "40 seconds". | The charge is 4:00 and the bonus window 2:00. | Area run |
| #114 | Minor | exp_03 objective: "Hold the cove against both columns and the air raid". | No air raid comes at tiers 1 to 3 (`data/missions/exp_03/mission.lua:151`). | Area run |
| #115 | Minor | Build drill objective and briefing say "War Factory" (`data/missions/drill_build/locale.toml:4-5`). | The building is the "Vehicle Factory" everywhere else. | Area run |
| #116 | Polish | auth_05 radio says of the logbook "Bring it home with you"; the tier 1 radio says "Their patrols will come up". | Stepping on the spot is enough, and tier 1 has no patrols. | Area run |
| #117 | Polish | auth_01 calls the raiders "Directorate raiders". | They belong to an Authority player and show in Authority colours. | Area run |
| #118 | Polish | auth_12 radio line `a12.radio.dark` says of the dark rocket nests "Walk past them if you like". | The win needs every nest destroyed. | Code read |
| #119 | Polish | auth_10: "The Brigadier goes in person", "I am going in with you". | No Brigadier unit is on the map. | Code read |
| #120 | Polish | auth_07: Dray says "I hid the log in the culvert" as a warning. | On the south-west road the log is already recovered before he is met. | Area run |
| #121 | Polish | auth_02: "Listening mast destroyed. The raiders are blind on the north road." | The north raids come exactly as before. | Area run |
| #122 | Polish | auth_04 hidden vent objective completes without ever being shown; the "device in sight" line never plays. | | Area run |
| #123 | Polish | dir_02 announces the "second reserve" before the first. | | Area run |
| #124 | Polish | dir_08b "sighted" line. | It is a plain timer (`data/missions/dir_08b/mission.lua:32`), not a sighting. | Area run |
| #125 | Polish | dir_08b briefing: "ten conscripts and two ashthrowers". | The mission gives 14, and 3 pillboxes. | Area run |
| #126 | Polish | exp_11b "A last flight" plays at 4:30. | Before the second and third flights (`data/missions/exp_11b/mission.lua:41-44`). | Area run |
| #127 | Polish | exp_02 says "the dock stands" at the end. | Even after the Anchorage was sold (`data/missions/exp_02/mission.lua:180-187`). | Area run |
| #128 | Polish | exp_08b's neutral "Mast operators" player has no faction set. | It defaults to Authority, so the Directorate mast may show in Authority colours. | Area run, not seen on screen |
| #129 | Polish | lb_06 haulers mine ash. | It never counts toward anything. | Area run |
| #130 | Polish | "Ashthrower" in some text, "Ash Thrower" in other. | | Area run |

### README, manual and data

| # | Severity | Where it reads | What the game does | Checked |
|---|---|---|---|---|
| #131 | Minor | `README.md:464`: "four campaigns of four missions". | Four campaigns of 14 missions (`README.md:31` says so). | Area run |
| #132 | Minor | `README.md:537-541` repeats the Field Manual block; `:555-561` is a stale table. | | Area run |
| #133 | Minor | `README.md:405`, `:413`: Marine 150, Glide Tank 960. | 130 and 900 in the rules. Every other cost in the README matches. | Area run |
| #134 | Minor | `README.md:370`, `:407`, `:423`: tether, Diver swimming and mines "come later". | All three are in the game. | Area run |
| #135 | Minor | How to Play names two factions only (`src/Game/Screens/HowToPlayContent.cs:46`, `:66`, `:95-103`). | There are four. | Area run |
| #136 | Minor | How to Play and manual page 20: harvesters "unload at a Silo" (`HowToPlayContent.cs:75`). | They unload at a refinery. | Area run |
| #137 | Minor | `README.md:215`: Provision Store +10 supply. | +5 when unstocked. | Area run |
| #138 | Minor | `RELEASE_NOTES_1.0.md:45` calls tier 3 standard. | Skirmish starts at tier 2 (#68). | Area run |
| #139 | Minor | Release notes say radio voices are in. | Only missions 01 to 04 of each campaign and the tutorial are voiced; 40 of 56 missions are text only. | Area run, files counted |
| #140 | Polish | The README roster leaves out the Still Rig. | | Area run |
| #141 | Polish | `README.md:224` says "one" superweapon. | Each faction has its own. | Area run |
| #142 | Polish | The README lists three types that cannot be built (`README.md:377`, `:420`, `:426`). | | Area run |
| #143 | Polish | "Unit voices are in" sits under Known issues (`RELEASE_NOTES_1.0.md:49`). | | Area run |
| #144 | Polish | Field Manual page 24: "Campaign and Skirmish each offer New and Load". | The Campaign menu has no "New" entry. | Code read |
| #145 | Polish | Field Manual pages 137 to 144 carry "DRAFT TEXT · NOT YET APPROVED". | | Area run |
| #146 | Polish | The Quick Reference shows a double backslash. | | Area run |
| #147 | Polish | Salvo Array comment says "6 min" (`data/rules/buildings.toml:1226`). | The charge is 4:00. | Area run |
| #148 | Polish | `docs/missions/*_campaign.md` give an old mission order. | The game plays 01, 05, 06, 02, 07, 08, 09, 03, 10, 11, 12, 04. | Area run |
| #149 | Polish | `docs/USER_CHECKS.md:460` and `:349` are out of date. | | Area run |

## Part 3: Balance and play-through issues

How hard each mission was, played by scripted plans. A human can react faster in a fight and slower everywhere else, so read these as leads.

#### #150 [Major] dir_11 at the campaign's default tier: 1 win in 21 tries, and only by selling the base
- **What happens:** at tier 3 the only win came from selling the Assembly Bore and the Smelter Vent to pay for 4 moles and 20 sappers and rushing (won at 3:21). The same plan loses at tiers 2, 4 and 5. The player starts with 9,000 cash but supply 18 of 20 and storage that fills at 1,000 by 1:00, while the enemy grows from 9 to 65 units. The script's own comment says the beachhead "stays home"; it does not.
- **Reproduce:** `hard-missions: m11s.cs 3 4` (the win), `m11.cs 3 3`; `dir-late: play11.cs 3 0 1`.
- **Where:** `data/missions/dir_11/mission.lua:27-30`, `:49-60`, `:117-128`.
- **Checked:** Area run, twice (two separate tries at the mission).

#### #151 [Major] lb_05 is harder at tier 2 than at tiers 3 to 5
- **What happens:** at tier 2 the computer player keeps its army home and grows until it cannot be broken (lost at 18:00). At tier 3 it attacks piecemeal and the same plan wins at 2:48.
- **Reproduce:** `lb-early: l5_play.cs 2` against `l5_play.cs 3`. **Where:** `data/ai/difficulty.toml:156-158`.
- **Checked:** Area run.

#### #152 [Major] Tier 5 is a cliff, not a step
- **What happens:** several scripts pick a size by tier from tables where the last value jumps: auth_02 raids total 14, 38 and 227 units at tiers 1, 4 and 5 (`Pick({ 2, 3, 4, 6, 38 })`); auth_08b guards 38 against 128; dir_01 waves {1,2,2,3,10}; dir_08b {4,5,6,8,24}; lb_11b 14 marines against 75; also lb_12 and exp_08. `docs/USER_CHECKS.md:349` says tier 5 is "about three times larger".
- **Where:** each mission's `mission.lua`; `docs/DECISIONS.md:1345`.
- **Checked:** Area run (unit counts measured) and code read.

#### #153 [Major] exp_08b was not won at tiers 4 and 5
- **What happens:** tiers 1 to 3 were won first try (about 4:10). At tiers 4 and 5 the five tanks are wiped on the plateau in under two minutes in every plan tried. The script's own note says this guard is "lighter than exp_08's" at those tiers. Not settled: a second round of tries was not reached.
- **Reproduce:** `exp-early: e8b.cs 4`. **Where:** `data/missions/exp_08b/mission.lua` (`OnInit` squads, `Relief`).
- **Checked:** Area run.

| # | Severity | What happens | Where | Checked |
|---|---|---|---|---|
| #154 | Minor | exp_08 at tier 4 was won only by waiting in the valley until 2:05 and then rushing, which the briefing does not hint at. Tier 5 was not won. | `exp-early: e8.cs 4 lure`; `data/missions/exp_08/mission.lua:35-36` | Area run |
| #155 | Minor | lb_09: the split plan the briefing gives loses at tiers 4 and 5. | `areas/lb-gaps.md` | Area run |
| #156 | Minor | auth_11 at tier 5: only the order west, centre, east wins. | `areas/auth-late.md` | Area run |
| #157 | Minor | auth_01 at tiers 4 and 5 is winnable only by using the scrapers as decoys, the opposite of the briefing. | `areas/auth-early.md` | Area run |
| #158 | Minor | lb_12 is very hard if the briefing is followed to the letter, and easy (won in 4:04 at tiers 2 to 4) by skirting the batteries. The computer player also builds a decoy Plotting Room. | `hard-missions: l12i.cs 3` | Area run |
| #159 | Minor | dir_11: the player's scraper drives into the enemy beachhead at 2:15. | `areas/dir-late.md` | Area run |
| #160 | Minor | dir_11: at tier 3 and up the starting units stand inside a pillbox's reach. | `areas/dir-late.md` | Area run |
| #161 | Polish | lb_11b at tier 3 was won only by breaking the Flight Deck first (5:09). The briefing calls that optional. | `hard-missions: l11g.cs 3` | Area run |

## Part 4: Why the repo's own tests did not catch these

These are not counted as game problems, but they are the reason most of Part 1 B to D got through.

- **The "winning walk" tests run without the computer player.** `tests/Scripting.Tests` never attaches the AI driver, and 48 of the 60 missions have a player with `role = "ai"`. Run the repo's way, the walks win 56, 56, 56, 49 and 43 of 56 missions at tiers 1 to 5. Run as the real game runs them, they win 53, 50, 44, 41 and 26. The full table is `work/walks-all.log`.
- **Most walks are tested at tier 3 only.** The tier 1, 2, 4 and 5 results above are new.
- **Some walk losses are test artefacts, not game bugs.** auth_06 at tier 5, lb_10 and lb_11 lose by walk but are won by sensible play (auth_06 in 8:18).
- **`AI.Wave` and `AI.Defend` are hints, not orders.** They set flags the built-in computer player reads (`src/Scripting/MissionHost.Ai.cs:16-25`; `src/AI/RecruitAi.cs:222-243`, `:364`). Scripts that need a column to go somewhere and stay need their own orders, or a way to keep a unit out of the computer player's hands.
- **The raid drill test** (`tests/Game.Tests/S47/S47DrillTests.cs:108-120`) and **the tutorial camp test** (`TutorialCampHoldsTests`, idle player only) have the same gap.
- **Stale notes:** `docs/missions/*_campaign.md`, `docs/USER_CHECKS.md:349` and `:460`, `docs/missions/pilot_lb_01.md:18`.

## Part 5: What held up

- The Release build is clean and all 7,780 tests pass.
- The real window opens with real art, and no crash was seen in any window run.
- All 56 missions start, and most are winnable at tiers 1 to 3 by ordinary play.
- Skirmish tiers 1 to 3 are beatable by a plain scripted player (Authority mirror in 9:24, 8:59 and 11:05; generated map in 13:51, 8:20 and 7:17; Directorate mirror in 13:06, 24:23 and 14:45). The computer player gets no income bonus.
- Three and four player AI games end.
- 63 armed types fired at every target kind match the rules data, apart from #9 and #10.
- Garrison, capture, repair, sell, stealth, gates, low power and superweapon charge all work.
- Every cost in the README roster matches the game except the Marine and the Glide Tank.
- 19 skirmish and 3 mission saves load to the same state hash. Replays verify. LAN games stayed in sync through loss and delay. The co-op lobby works. Two windows on one machine joined by IP and played.
- All 8 maps validate. No missing ids or text keys were found.
- Licensing marks and the "no float, no clock" rule for simulation code looked right (code read).

## Part 6: Couldn't test, and leads not settled

**Out of reach on this machine**

- Sound, by ear. There is no sound device. Voice files were counted, not heard.
- The Windows build and the Windows installer. The game ran from source on Linux.
- LAN between two PCs, and LAN discovery (it found nothing in 18 seconds with two windows on one machine; joining by IP worked).
- How the mouse feels to a person, and fullscreen.

**Not reached**

- Missions not played by hand: dir_10 and dir_12 (walk and idle run only), dir_11b (idle run at tier 2 only), dir_03 and exp_04 (not won by hand), exp_08b at tiers 4 and 5.
- In the window: the Expedition sidebar; the Interface skin, Alerts, AI commander, About and Credits pages; Reset keys; some skirmish setup options; Settings and Archive from the pause menu; the O panel; the rally, guard, stop and scatter buttons; edge scroll; the other two drills from the menu; map editor Play, Undo and Redo; a mission replay.
- Units and tech: six upgrades (Sodium Lamps, Hot Cores, Lead Lining, Mass Conscription, Order Seven, Tunnel Bracing); burrowing, mines, aircraft rearm, veterancy and stances; the Sapper, Decon Truck, Commissar, Dirigible, Lookout, Dust Sail, Skyhook, Pathfinder, Mender, Drydock and Seawall in play; beacons; losing radar or silos; the Salvo Array in a real game.
- Skirmish: a win as the Left Behind or the Expedition by a scripted player, and wins against tiers 4 and 5.

**Leads**

- A tier 1 computer player stopped earning from about 10:00 on a generated map.
- A beaten computer player kept 2 buildings for 12 minutes in a 4 player game.
- Whether the guards in dir_08 leave their patrols the way dir_01 and dir_05 do (#14).
- How wide the Attack-Move standstill is (#46).

## Rig limits

- The no-window runs give orders by script. A script does not see the screen, so anything about what a player can see or find is only known from the window runs.
- A scripted plan is not a person. "Lost in N tries" means N plans I or an area run thought sensible. "Won by doing nothing" and "lost with no message" are exact.
- The window ran with software graphics at a few frames a second. Timing in the window is game time, not feel.
- Times are game time at 20 ticks a second.
- The scratch build was made from the commit above with nothing changed. The rig only adds a class that starts a game and gives orders.

## Files

Everything is under `/mnt/project-files/rts-2027-playtest/`.

- `REPORT.md`: this report.
- `areas/`: 29 area results, one file per area, each with what was run, what was found and what was not reached.
- `work/<area>/`: the scripts and logs behind each area. `work/lead/` holds my own re-runs, with logs in `work/lead/out/`.
- `work/walks-all.log`: every mission's walk at every tier, both ways. `work/repo-tests.log`: the repo's test run.
- `work/window-menus/`, `work/window-play/`, `work/window-3/`: screenshots from the real window.
- `rig/`: the no-window rig (`RigLib/`), the guide the area runs followed (`HELPER_GUIDE.md`, `CAMPAIGN_BRIEF.md`) and a sample script.

**To run a reproduce line again** (the cloud machine keeps nothing, so this starts from zero):

1. Install the .NET 10 SDK (`dotnet-sdk-10.0`). For the window also `xdotool` and `xvfb`.
2. Copy the repo with its LFS files to a scratch folder at the commit above and run `dotnet build -c Release`.
3. Build `rig/RigLib` against that build, and copy all built DLLs and the `data` folder into one folder (the "kit").
4. Put `rig/Directory.Build.props` above a scripts folder and point it at the kit.
5. Copy the script from `work/<area>/` into the scripts folder and run `dotnet run <script>.cs <arguments>`.

For the window: `Xvfb :99 -screen 0 1920x1080x24`, then start `Game.dll` with `DISPLAY=:99` and `LIBGL_ALWAYS_SOFTWARE=1`. `rig/HELPER_GUIDE.md` has the details.
