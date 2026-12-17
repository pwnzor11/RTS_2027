# Session 67: changes for the owner to review

You chose "Fix all, list changes" (D-418). Everything below is already made on the PR branch. Anything you don't like
can be put back one line at a time. "Tier" means difficulty 1-5; tiers 1-3 must be winnable by the simple test player
with the mission AI on (D-420); tiers 4-5 are only measured.

## Game rules (all missions and skirmish)

| What | Before | Now | Item |
|---|---|---|---|
| Building on or covering a refinery dock or factory exit | allowed | refused: "Blocks a refinery dock" / "Blocks a factory exit" / "Its dock would be blocked" / "Its exit would be blocked" | PT-6 |
| A unit with two weapons | used the first weapon even when it could not hit | uses any weapon that can hit the target | PT-9 |
| Giving the same attack-move order again | restarted the fight (units dropped their target); results depended on how often you clicked | ignored only while a unit is already fighting a live mobile target on the way to that spot; a unit with no target, a building target, or that is blocked or stuck still restarts | PT-89 |
| Attack-move toward a building | kept shooting the building while armed units shot back | switches to an armed mobile threat in range | PT-46 |
| Ash Sower and Ash Thrower radiation resistance | 600 per mille | 1000 (immune) | PT-10, D-424 |
| Your units standing in your own fallout | no warning | alert "Your units are in your own fallout" | PT-53 |
| Expedition Command Ship at sea | counted as a base forever | counts as a base for the first 5 minutes only | PT-8, D-423 |
| Skirmish no-rebuild loss | hidden 2-minute clock | HUD line "NO WAY TO REBUILD: you lose in m:ss", alert "No way to rebuild: you lose in 2 minutes", How to Play line | PT-47, D-426 |
| Units and buildings a mission script places or spawns | the enemy AI could take them over and sell buildings | stay under the script until it releases them (AI.Release / AI.Wave) | D-419 |
| Drills | autosaved | no autosave; a finished game deletes its own autosave | PT-92 |
| Playing a campaign option you did not take | recorded | plays unrecorded, with "This option was not taken in your campaign. The result will not be recorded." | PT-5 |

## Tier 5 (D-421: tier 5 = the larger of tier 4 + 1 and 1.5 x tier 4)

- 128 `Pick` tables in 22 missions (full list: the session's smoothing log, summarised in SESSION_LOG).
- 9 plain per-tier tables the first pass missed: dir_01 wave sizes {1,2,2,3,**10**} -> 5 and {2,2,3,4,**10**} -> 6;
  dir_02 {1,1,1,2,**5**} -> 3; dir_03 {2,3,3,4,**11**} -> 6; dir_04 wave sizes {2,3,3,4,**11**} -> 6, {2,3,4,4,**11**} -> 6,
  {3,3,4,5,**12**} -> 8; exp_02 extra {0,0,0,2,**4**} -> 3; lb_11b sizes {1,1,2,2,**7**} -> 3.

## Missions

| Mission | Change | Visible? |
|---|---|---|
| drill_raid (Drill: Raid) | the squad is two jeeps and four rocketeers (were four riflemen); rifles barely scratch buildings, so the old drill was only won by luck of click timing | yes |
| tut_01 | the yard cannot be sold ("This building cannot be sold in this mission."); lesson 6 completes once you have stored credits; the camp is defended | yes |
| dir_04 | a command-post kill by anything but the Device after the Device is charged now loses | yes |
| dir_11 | the beachhead AI plays at the easiest AI level at tiers 1-3 (was tier = difficulty) and starts with 0 cash at tiers 1-3 (was 1500); 3 free pillboxes by the shaft at tiers 1-3, none at 4-5 | yes |
| lb_04 | landed marines go to the camp, so the counter completes | yes |
| lb_05 | the well's AI cash 800 at every tier -> 0 / 300 / 600 / 800 / 1200 | indirectly |
| lb_06 | ash to bank before the crews come: 800 at every tier -> 500 / 550 / 800 / 800 / 1200, with matching objective texts | yes |
| lb_09 | clock 3:30 -> 1:20; hints at 0:15, 0:30, 0:50 (were 0:30, 1:15, 2:20) | yes |
| lb_12 | the fleet AI's cash 800 at every tier -> 0 / 0 / 200 / 800 / 1200, and at tiers 1-3 its banked cash is capped at 0; extra anchorage marines 0/2/5/10/15 -> 0/1/3/10/15 and scramble marines 0/2/4/8/12 -> 0/1/3/8/12; a third Dynamo Rig at the camp so the Drift charges on time (fires at about 4:00, as the hint says) | yes (a new building) |
| auth_01 | lose after 1:00 with no armed unit left (new text "a1.lost.stranded") | yes |
| exp_05 | wreck guards fixed (objective bug) | no |
| exp_07 | the cliffs gate, cape gate and harbour now also need a warship beside the tenders; texts: start line adds "with a warship beside them: tenders alone are not cleared"; objectives "Take the tenders and an escort past the Directorate cliffs", "Round the cape under the Authority shore gun, escort alongside", "Bring at least three tenders and an escort into the roads" | yes |
| exp_09 | the lift checks fixed (objective bug); no number changes | no |
| exp_10 | win needs at least three of the Ironbound party back: "Get at least three of the party back to the south beach" | yes |
| exp_11 | raid sizes, tiers 1-5: raid 1 {2,3,4,4,5} -> {4,5,5,5,8}; raid 2 {2,3,5,5,6} -> {4,5,6,6,9}; raid 3 {3,4,6,6,7} -> {5,6,7,7,11} | yes |
| exp_11b | raid 1 size {2,3,4,4,4} -> {4,5,6,6,9}; raid 1 lead tier 5 1 -> 2 | yes |

## Voices (D-425)

- 420 new radio lines across the 40 missions that had none (Kokoro-82M, CC0 output).
- New leader voices: Lund af_nova, Tindall af_jessica, Vane af_kore (each unique, not used by unit barks).

## Test-only changes (no effect on the game)

- Campaign walks now play with the mission AI on; tiers 1-3 must win. The remaining skip list is in
  tests/Scripting.Tests/M8_15/CampaignWalks.AiFailures.cs.
- Walk plans improved for auth_04, exp_04, exp_07, exp_11b and dir_11 (they built too little or attacked into held lines).
- dir_04's simple-player test covers tiers 1-4 (tier 5 is measured only).

- lb_01's own bot test holds the road at (28,13) instead of (34,16) since held actors changed the convoy's escort.
- dir_11b's tier-5 test checks a clean run only (tier 5 is measured, D-420).

_Wave 2 (UI and text items) comes in its own PR and adds its own list._
