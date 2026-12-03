# Session 58: Sonnet's habits, the counter-mix fix, the plan's value settled, parked openers

Owner decisions (s58): run the second Sonnet plan / no-plan pair on the Anthropic API (owner's key, Kubernetes Secret `anthropic-key`), include every
plan item, keep the PENDING Q-s56-1 values, send everything heavy to the cluster, merge when Windows CI is green. Cluster scripts: k3s-cluster
`claude/rts/s58/` (bld58*.sh builds, cmd58_*.sh and fix58_noplan.sh API arms, hab58*.sh habit arms, scr58*.sh + mkvar58*.py opener screens,
pair58.py / pairhab.py paired tallies; tally57.py from s57). All games: tier 5 v tier 5, map 64, 30 000 ticks, seeds x swap 0/1, draws count half.

## 1. The plan's value (item 2)
Second pair on the s57 build (3bd4ce0) and menu (the four shipped Authority openers), seeds 17-32, Authority mirror, same scripts as s57.

| Arm | Seeds 1-16 (s57) | Seeds 17-32 (s58) | All 64 | Tokens in / out (64 games) |
|---|---|---|---|---|
| sonnet (plan) | 51.6 | 68.8 | 60.2 (32-19-13) | 3 840 012 / 277 012 |
| sonnetnoplan | 43.8 | 40.6 | 42.2 (21-31-12) | 3 591 248 / 259 882 |

Paired by seed and side: seeds 17-32 +28.1 points (16 better, 4 worse, 12 same); all 64 pairs **+18.0 points, standard error 7.2** (28 better,
11 worse, 25 same). The plan's gain is now well beyond noise: with a plan Sonnet beats plain tier 5 (60.2 % against the plain mirror's 50.8 %),
without one it loses (42.2 %). Spend for the s58 half: about 3.9M input and 0.28M output tokens. Its opener picks were not re-tallied for seeds 17-32 (in s57 it opened with fast_expand at normal tempo every game).

## 2. Sonnet's habits (item 1)
New control: `ai commander --random-directives --random-only none --habits <list> [--habit-permille N|sonnet]` (RandomCommanderSource.Habits, own
random stream). Habits, from Sonnet's s57 no-plan directives (796 decisions): focus cell at its own base (`homecell`, 72 % of decisions), a hold
order at its own base in slot 1 (`hold`, 42 %), strong anti-infantry mix (`aistrong`, 25 %), economy focus (`economy`, 36 %). `sonnet` applies all
four at those rates. Authority mirror, no openers, seeds 1-32 x swap (64 games per arm).

| Arm (habit build f239314) | Win % | Paired v neutral |
|---|---|---|
| none (neutral directive) | 46.1 | |
| homecell, every decision | 46.1 | identical games (the focus cell does nothing at balanced posture) |
| hold, every decision | 39.1 | -7.0 (se 5.9) |
| aistrong, every decision | 15.6 | **-30.5 (se 6.6)** |
| economy, every decision | 50.0 | +3.9 (se 6.2) |
| all four, every decision | 14.8 | |
| sonnet (all four at Sonnet's rates) | 31.2 | |
| aistrong at 250 per 1000 | 36.7 | |

The strong anti-infantry mix is what costs: at 950 per 1000 every build in both lanes is the best anti-infantry unit per credit (riflemen and light
vehicles), and the opponent's tier-5 tank army beats it.

**Fix (D-379):** a counter mix (anti-armour, anti-infantry) is followed in proportion to how much of the enemy army seen lately is the armour it beats
(TierPlanner's saved armour memory: heavy for anti-armour, unarmoured for anti-infantry); before any enemy is seen the mix is followed as asked. Three
variants were measured (separate builds, 64 games per arm):

| Arm | Before | cv1: full from 50 % seen | cv2: in proportion (full at 100 %) | cv3: cv1 + counters from the bag only | cv4: cv2 + bag only |
|---|---|---|---|---|---|
| aistrong | 15.6 | 22.7 | **26.6** | 22.7 | 26.6 |
| aistrong at 250 | 36.7 | 41.4 | **43.0** | 41.4 | 43.0 |
| sonnet | 31.2 | 31.5 (62 games: 5 errored after a pod restart) | **36.7** | 32.0 | 36.7 |

cv2 ships (cv4 played the same games as cv2). Paired gains of cv2 over the old build: aistrong +10.9 (se 5.6, 15 better / 6 worse), aistrong at 250
+6.2 (se 4.4), the sonnet arm +5.5 (se 4.3, 9 better / 4 worse). Neutral games are byte-identical (none 46.1 on every build: no counter mix, no change).

What is left on cv2 (paired v the neutral arm, 64 games each): hold at Sonnet's rate -5.5 (se 6.9), the other three habits at Sonnet's rates -3.1
(se 7.1), the full sonnet arm -9.4 (se 7.8). None is beyond noise, so how the AI obeys a hold order is unchanged (it already only moves the rally while
the AI's own waves still launch, D-278).

Sonnet itself on the fix: a no-plan arm on integ-s58 (seeds 1-16, paired with s57's sonnetnoplan) — see section 4.

## 3. Parked openers (item 3)
Build 1052eaf (main after s57; the AI is the same as the s57 fixed build: the parked versions replayed their s57 numbers, o_ta 79.7, o_dr 39.1, o_rs
39.1, o_es 6.2). Method as s57: one opener per data copy, `--random-openers`, same-faction mirror, screen on seeds 1-16, decide on seeds 17-32, ship
on a 64-game pool of 40-65 % (D-375). Plain mirrors on this build: Authority 50.0 / 51.6, Directorate 60.9 / 48.4, Expedition 56.2 / 43.8.

| Faction / opener | Variant | Seeds 1-16 | Seeds 17-32 | Pool (64) |
|---|---|---|---|---|
| Authority turtle_economy | ta2: one refinery, Blockhouse and Turret, then the second refinery | 68.8 | 62.5 | 65.6 |
| | ta3: s57 order plus a second Turret | 64.1 | 60.9 | 62.5 |
| | **ta6: ta2 plus a second Turret before the factory (ships)** | 50.0 | 65.6 | **57.8** |
| | ta7: ta3 plus a second Blockhouse | 71.9 | 67.2 | 69.5 |
| | ta4 (two of each) 75.0, ta5 (infantry 650) 76.6 | | | |
| Directorate two_factory_rush | **dr3: Muster Hatch before the second Smelter Vent, a Pillbox between the Bores (ships)** | 48.4 | 56.2 | **52.3** |
| | dr4: dr3 with shares 450 / 550 | 59.4 | 48.4 | 53.9 |
| | dr5: a Reactor Vent between the Bores, expansion 700 | 50.0 | 45.3 | 47.7 |
| | dr6: turtle start (Cistern, Pillbox) then two Bores | 60.9 | 81.2 | 71.1 |
| Directorate radiation_siege | **rs2: second Smelter Vent and a Bore behind a Pillbox, then the siege (ships)** | 51.6 | 51.6 | **51.6** |
| | rs3: turtle start (Cistern, Pillbox, Redoubt) | 53.1 | 62.5 | 57.8 |
| | rs4: no Pillbox, shares 500 / 500 | 51.6 | 48.4 | 50.0 |
| | rs5: turtle start without the Redoubt | 56.2 | 75.0 | 65.6 |
| Expedition early_superweapon | es3 turtle base then the tech line 26.6, es4 fast-expand base 20.3, es5 es3 with expansion 1000 26.6, es6 es3 without the Gun Battery 29.0, es7 / es8 fast-expand base with defences 12.5 / 14.1, es9 extra Pile Houses 26.6 (32 games each, seeds 1-16) | | | stays parked |

The opener menu now has 21 openers (Authority 5, Directorate 6, Left Behind 5, Expedition 5); only Expedition early_superweapon stays parked. The Salvo
Array line (Plotting Room 700, Core Hall 1 500, Salvo Array 2 500 credits after a 1 800 Dredge Works) is overrun with every base tried; it needs an AI
change (army before tech for that plan) or a cheaper line, not another order.

## 4. Sonnet without a plan on the fix
integ-s58 (691c02b), no openers (tempo 1250 / 800 as s57), Authority mirror, seeds 1-16 x swap, paired with s57's sonnetnoplan (same seeds, sides
and setup): **43.8 % (12-16-4), paired +0.0 (se 5.9; 4 better, 4 worse, 24 same)**; 1 694 561 input / 122 287 output tokens. Sonnet still asked for
a strong counter mix in 330 of 824 directives (anti-infantry 214, anti-armour 116). So the fix removes the large loss the habit arm showed, but on
Sonnet's real games it made no measurable difference at 32 games: its no-plan deficit (the Sonnet-rate habit arm is still -9.4, se 7.8, against the neutral directive on cv2) is not mainly the
counter mix. With the plan (section 1) Sonnet is already ahead of plain tier 5; no further obedience change is planned until a bigger effect shows.
