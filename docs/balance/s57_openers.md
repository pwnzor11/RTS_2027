# Session 57: A-09 opener tuning, the plan share-yield fix, directive ablation and the Sonnet re-run

Owner decisions (s57): tune the parked openers and screen the tempos on the cluster, let the Tools commander choose factions, re-run Sonnet with
v without a plan on the Anthropic API (owner's key, Kubernetes Secret `anthropic-key`, kept for later work). Cluster scripts: k3s-cluster
`claude/rts/s57/` (bld57*.sh builds, scr57*.sh screens, fscr57.sh factions, abl57*.sh ablations, cmd57*.sh API arms, mkvar57*.py variant files,
tally57.py). All games: tier 5 v tier 5, map 64, 30 000 ticks, seeds x swap 0/1, draws count half.

## Method
- One opener per data copy (`data/ai/openers.toml` holding only that opener, tempo neutral), `ai commander --random-openers`, side A = the plan side,
  side B plain tier 5, both sides the same faction (`--faction-a F --faction-b F`, new this session). Screen on seeds 1-16 (32 games), decide on
  seeds 17-32; ship when the 64-game pool is 40-65 % (D-375).
- Plain controls: `ai match` mirror with the same seeds and swapped starts. Authority 50.8 % (64), Directorate 60.9 / 48.4 (seeds 1-16 / 17-32),
  Left Behind 42.2 / 39.1, Expedition 56.2 / 43.8. Two 32-game blocks of the same opener moved by up to 25 points: only 64-game pools count.
- Before session 57 the `ai commander` harness played both sides as Authority in the sim whatever the profiles said (the faction only reached the
  prompt). The s56 numbers are Authority mirrors.

## The plan share-yield bug (D-374)
All six Expedition openers lost 80-100 % (32 games each) while the plain Expedition mirror was even, and an opener that copied the Expedition's own
default order lost 8 of 8 on the cloud box. Cause (ProductionManager.PlanOver): a unit lane over its plan share waited for the other lane whenever
that lane's bag was buildable, even when the other lane was held (the Expedition infantry cap), army-capped or already busy, and the vehicle lane
also kept the infantry lane's reserve: credits idled for thousands of ticks. Fixed so a lane yields only to a lane that can buy now; no-plan games
are byte-identical (every changed path is behind Plan.Set). The fix affects every faction's plan games: Authority turtle_economy went from 48 % to
80 % (seeds 1-16), and openers that had been overrun at 0-12 % reached 55-65 % after a rework. Every screen below is on the fixed build (3bd4ce0)
unless marked.

## Shipped openers (data/ai/openers.toml, 18)
| Faction | Opener | Version | Seeds 1-16 | Seeds 17-32 | Pool (64) |
|---|---|---|---|---|---|
| Authority | fast_expand | s56 | 57.8 | 67.2 | 62.5 |
| Authority | two_factory_rush | rework rush6: two refineries, barracks, then two factories | 65.6 | 45.3 | 55.5 |
| Authority | tech_to_air | rework air11: turtle base, then Engineering Bay and Airfield, air 150 | 56.2 | 48.4 | 52.3 |
| Authority | early_superweapon | rework sw6: turtle base, then the tech line | 60.9 | 68.8 | 64.8 |
| Directorate | turtle_economy | s56 | 51.6 | 70.3 | 60.9 |
| Directorate | early_superweapon | rework d_sw2: turtle base, then the tech line | 53.1 | 62.5 | 57.8 |
| Directorate | fast_expand | rework d_fe2: Muster Hatch before the second Smelter Vent | 60.9 | 65.6 | 63.3 |
| Directorate | tech_to_air | rework d_air3: turtle base, then Isotope Works and Mooring | 53.1 | 57.8 | 55.5 |
| Left Behind | fast_expand | s56 | 46.9 | 65.6 | 56.2 |
| Left Behind | two_factory_rush | rework l_rush2: two Yards first | 50.0 | 70.3 | 60.2 |
| Left Behind | tech_to_air | rework l_air2: economy and a Spike Nest first | 39.1 | 64.1 | 51.6 |
| Left Behind | turtle_economy | s56 | 46.9 | 68.8 | 57.8 |
| Left Behind | early_superweapon | rework l_sw2: turtle base, then the Bench and Second Drift | 59.4 | 64.1 | 61.7 |
| Expedition | fast_expand | s56 | 65.6 | 53.1 | 59.4 |
| Expedition | two_factory_rush | s56 | 53.1 | 50.0 | 51.6 |
| Expedition | tech_to_air | s56 | 42.2 | 48.4 | 45.3 |
| Expedition | turtle_economy | s56 | 62.5 | 56.2 | 59.4 |
| Expedition | naval_push | s56 | 46.9 | 56.2 | 51.6 |

## Parked (data/ai/openers_unscreened.toml, 4)
| Faction | Opener | Result |
|---|---|---|
| Authority | turtle_economy | 79.7 / 62.5, pool 71.1: too strong after the fix; without the Turret 75.0, expansion 1000 79.7 (32 each) |
| Directorate | two_factory_rush | rework d_rush2 39.1 / 34.4, pool 36.7; s56 version 23.4 (32) |
| Directorate | radiation_siege | 39.1 / 37.5, pool 38.3 |
| Expedition | early_superweapon | 6.2 (32); turtle-first rework 21.9 (32) |

Reworks that lost (32 games, fixed build): the s56 versions of Authority two_factory_rush 23.4, tech_to_air 1.6, early_superweapon 0.0; Directorate
tech_to_air 10.9 (rework d_air2 34.4), the s56 Directorate fast_expand 29.0 and early_superweapon 37.5 / 28.1; Left Behind s56 two_factory_rush 26.6,
tech_to_air 0.0, early_superweapon 25.0. Pattern: openers that spend the opening on a second factory or the tech line are overrun; the same goal
after two refineries (and for tech, a Blockhouse/Turret or Pillbox/Redoubt) holds. `expansion_tick_permille` is inert when the repertoire already
lists two refineries (rush6 v rush7 and sw6 v sw7 played identical games).

## Tempo (Authority, build b114c7e before the fix)
Fast (800, both tempo values set to 800): fast_expand 40.6 / 65.6, pool 53.1; turtle_economy 45.3 / 59.4, pool 52.3. Slow (1250; the random pick
draws slow / normal / fast, so games were split by the logged tempo): fast_expand 60.0 (10 games), turtle_economy 45.0 (10 games). The shipped
values (slow 1250, fast 800) stay.

## Directive ablation (item 4; build b114c7e, Authority mirror, no openers, `--random-directives --random-only <field>`, 32 games each)
| Arm | none (neutral directive) | posture | focus | mix | strong | expand | cell | orders | all |
|---|---|---|---|---|---|---|---|---|---|
| Win % | 53.1 | 40.6 | 50.0 | 50.0 | 53.1 | 59.4 | 53.1 | 46.9 | 34.4 |

Orders split by kind: hold 50.0, reserve 46.9, tech 45.3, clear 53.1, attack 35.9 (13 draws). A neutral directive costs nothing; random posture
(-12) and random attack orders (-17) carry the random control's losses. Sonnet barely uses either (s56 sonnetnoplan: posture balanced in 750 of 834
directives, 21 attack orders) but issues hold orders at its own corner nearly every minute (409) and a strong anti-infantry mix (288): those are the
next things to test (a seeded "hold at home" and "strong mix" arm).

## Sonnet re-run (item 3; build 3bd4ce0, Authority mirror, menu = the four shipped Authority openers, tempos 1250 / 800)
| Arm | Win % (32) | Tokens in / out |
|---|---|---|
| sonnet (plan) | 51.6 (13-12-7) | 1 935 402 / 139 558 |
| sonnetnoplan | 43.8 (12-16-4) | 1 621 400 / 117 265 |

Paired (same seed and side): plan - no plan +7.8 points (12 better, 7 worse, 13 same); about +-13 points is noise at 32 paired games, so the plan's
gain is suggestive, not shown. Sonnet opened with fast_expand at normal tempo in every game and used its re-pick for two_factory_rush in some (the
log restates the plan with every reply: 55 fast_expand and 9 two_factory_rush mentions). With the plan the commander side is level with plain tier 5
(50.8 %); without it Sonnet's directives still cost about 7-9 points (s56 42.2, s57 43.8; the neutral-directive arm 53.1). Next: test the hold-at-home
and strong-mix habits with seeded arms; a 64-game plan v no-plan pair (seeds 17-32) would settle the +7.8.

