# Session 67 wave 2: UI and text changes for the owner to review

Same rule as wave 1 ("Fix all, list changes", D-418). PT numbers refer to docs/reviews/2026-12-17_playtest_report.md.

## Screens and flow

| Item | Before | Now |
|---|---|---|
| PT-72 | radio lines still queued when you saved were lost on load | they are saved with the mission (mission-state format v8) |
| PT-73 | a damaged save header could load | out-of-range values in a save header are refused |
| PT-75 | locked campaign entries: "opens after act 2/3 of ..." | "Opens after mission 4/8 of ..." (play order) |
| PT-77 | replaying a finished mission started with the tech of later missions | starts with the tech it had the first time |
| PT-78 | an Archive entry unlocked by only one of two alternative missions | unlocks on either; hint joins names with " or " |
| PT-79 | an ending skipped tier-gated scenes silently | says "Some scenes show only on harder tiers." |
| PT-80 | a user map could be saved outside the user maps folder | saved relative to the user maps folder |
| PT-81 | command-line usage missed commands | lists every command |
| PT-82 | a damaged campaign file could show several notices | one notice per file: "Some of your {name} campaign progress was damaged and was skipped." / "Your {name} campaign progress was damaged. It was set aside, and that campaign starts over." |
| PT-83 | an unknown campaign choice could break loading | dropped with a warning |
| PT-84 | your own lobby row was not marked | "+ Ann (you)" |
| PT-85 | "Player 2 left (left)." | "Player 2 left." |
| PT-86 | save list "vs recruit tier 2" | "vs Regular (tier 2)" |
| PT-87 | "Join as: player"; "At least two slots must be open."; map label "rustbelt_m2" | "Join as a player"; "Open at least two player slots."; "Rustbelt" |
| PT-91 | the Hold drill counted turrets wrongly | counts standing turrets |
| PT-93 | drill results showed "time" for a losses medal | e.g. "Silver  2 lost" |
| PT-95 | drill briefings said "The limits are shown when you finish." | sentence removed |
| PT-96 | a greyed tier button gave no reason | "Needs the tier below first." |
| PT-97 | spectator headers "BUILT", "LOST", "KILLS" (counted units only) | "ALL BUILT", "ALL LOST", "ALL KILLS" (units and structures) |
| PT-100 | "Slot N: the Overseas Expedition needs a map with a landing coast." | "Slot N: the Expedition needs a landing coast." |
| PT-101 | Controls hint and key-conflict text ran out of the panel | wrap onto two lines |
| PT-102 | map editor validation rows cut with "..."; "Mirror diag" did not fit | rows wrap; "Diagonal" |
| PT-104 | a lost mission showed the skirmish score table | shows the reason: "Failed: <objective>", else the last mission message, else "The mission was lost." |
| PT-105 | graph axis labels 0, 2, 5, 7, 10 | whole steps: 0, 5, 10 |
| PT-106 | key names ".", ",", "-", "=", "/", ";", "'", "`", "[", "]", "\" | "Period", "Comma", "Minus", "Equals", "Slash", "Semicolon", "Quote", "Tilde", "Left bracket", "Right bracket", "Backslash" |
| PT-107 | some sidebar tab captions showed their key letter, some not | all do |
| PT-109 | typed map names stored as typed | file-stem form: "My Map" -> "my_map" |
| PT-110 | a setup refusal stayed after the setup became valid | clears |
| PT-112 (part) | test maps listed in the editor's Open list; Tier button on human slots | hidden; Tier button only on computer slots |

Not done in this wave: PT-101 long single-line key descriptions; PT-102 validation header line; PT-112 drill title shown twice and Settings font size.

## Text (README, How to Play, Field Manual sources, missions)

| Item | Before | Now |
|---|---|---|
| PT-130 | "Ashthrowers" | "Ash Throwers" (dir_08 manual text, dir_08b radio) |
| PT-131 | "four campaigns of four missions" | "12 missions each, and two of them have an alternative mission" |
| PT-133 | README costs: Marine 150, Glide Tank 960 | 130, 900 (match the rules) |
| PT-134 | "(the tether comes later)", "(swimming comes later)", "(mines come later)" | "with a tether", "that swims", "that lays mines" |
| PT-135/136 | How to Play | names all four factions; harvesting "carries it back to a refinery and unloads" |
| PT-137 | Provision Store "adds 10, up to" | adds 10 while stocked by a recent shipment, 5 when not |
| PT-138/068/139/143 | release notes | AI tiers named; "Radio voices. Every campaign mission has voiced radio lines."; unit-voice line removed from Known issues; Known issues notes the Field Manual PDF predates the last text fixes |
| PT-142 | Packed Rig, Supply Tender, Command Ship listed as buildable | marked "Not built: ..." |
| PT-144 | Field Manual p.24 "Campaign and Skirmish each offer New and Load" | "Campaign lists the tutorial, each faction's campaign and Load game. Skirmish offers New Skirmish and Load Skirmish." |
| PT-146 | keyboard appendix showed a doubled backslash | single |
| PT-147 | a building note "6 min" | "4 min" (4800 ticks) |
| PT-113 | lb_12 "six minutes" | "four minutes" |
| PT-114 | exp_03 "and the air raid" | "and any bombers that come" |
| PT-115 | drill_build "War Factory" | "Vehicle Factory" |
| PT-116 | auth_05 "Bring it home with you." / "Their patrols will come up" | "Keep moving." / "may come up" |
| PT-117 | auth_01 "Riflemen on the east road" | "Raiders on the east road" |
| PT-118 | auth_12 "Walk past them if you like..." | "Every one still has to come down, Commander. Break them all." |
| PT-119 | auth_10 "I am going in with you"; briefing "THE BRIGADIER GOES IN PERSON" | "I am on the radio"; "DIRECTS BY RADIO" |
| PT-120 | auth_07 Dray's culvert line always | only if the log was not taken |
| PT-121 | auth_02 "blind on the north road" was not true | north raids are held 60 s once the mast falls |
| PT-122 | auth_04 vent objective completed before it was shown | shown first |
| PT-123 | dir_02 tiers 4-5 second-post line before the reserve | the first reserve is sent first |
| PT-124/125 | dir_08b "The yard is sighted on the long road"; "Ten conscripts, two Ash Throwers" | "Word from the long road: the battalion has dug in at the yard."; "A garrison of conscripts and Ash Throwers" |
| PT-126 | exp_11b "A last flight" | "One more flight" |
| PT-127 | exp_02 win "...and the dock stands" even with no dock | if no Anchorage stands: "The supply line is open. The garrison is broken." |
| PT-128 | exp_08b slot 2 faction wrong | "directorate" |
| PT-94/103 | tut_01 "Structure tab", "(E)", "ON THE RIGHT"; first-run "5-minute tutorial"; drill_hold "a power plant" | "Structures tab", no "(E)", "ON THE LEFT"; "short tutorial"; "two power plants" |
| PT-148/149 | campaign doc and USER_CHECKS numbers out of date | corrected |

Left for you: **PT-145**, the DRAFT stamp on Field Manual Part V (pages 137-144). USER_CHECKS says it stays until you approve the whole book.
