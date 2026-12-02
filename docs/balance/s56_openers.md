# Session 56: A-09 opener screen and the model swap test

Owner decisions (s56): named openers + tempo at minute 0, one re-pick, plan shown as chat flavour, judged by a 32-game swap test against a
seeded random-opener control (stop if the model does not beat it). Cluster scripts: k3s-cluster `claude/rts/s56/` (bld56*.sh, scr56*.sh,
cmd56*.sh). All games: tier 5 v tier 5, default factions (commander side Authority), map 64, 30 000 tick limit, seeds 1-16 x swap 0/1.

## Plain baseline (base56)
`ai match --a tiered:5 --b tiered:5`, 8 games: 4-3-1, average end tick 15 611.

## Opener screen (one Authority opener per variant, `--random-openers`, tempo neutral, no directives)
Win % counts a draw as half. 32 games per row.

| Opener | Build 959c522 (opener replaced the tier's unbuilt order) | Build 0ffe6ba (fix: opener first, then the tier's remaining order) |
|---|---|---|
| fast_expand | 33 % (9-20-3), avg end 13 575 | 44 % (11-15-6), avg end 16 858 |
| two_factory_rush | 0 % (0-32), avg end 10 014 | 12 % (4-28), avg end 11 687 |
| tech_to_air | 0 % (0-32), avg end 8 783 | 2 % (0-31-1), avg end 10 869 |
| turtle_economy | 48 % (13-14-5), avg end 15 696 | 48 % (13-14-5), avg end 15 696 |
| early_superweapon | 0 % (0-32), avg end 7 474 | 3 % (1-31), avg end 9 049 |

Reading: the first build dropped every unbuilt step of the tier's order (tier 5 uses the faction's full built-in order), so the AI stopped
building after the opener's 7-9 structures. With that fixed, three openers are still overrun by minute 5-6: they spend the opening on
structures (a second factory, the Engineering Bay and Airfield, the superweapon path) while tier 5 attacks early. They need a tuning pass
(earlier barracks or defences, smaller first steps), not a mechanism change.

Shipped (lead's call, data only): Authority fast_expand and turtle_economy. Parked in `data/ai/openers_unscreened.toml` (not loaded):
the three Authority openers above and every Directorate, Left Behind and Expedition opener (the Tools commander path plays Authority only,
so those were not screened; those factions play as today). Tempo values (slow 1250, fast 800) are not screened yet.

## Model swap test (cmd56, build e8a8e25, two-opener menu: fast_expand, turtle_economy)
Side A = the commander side; win % counts a draw as half; 32 games per arm on the same seeds (paired). Anthropic API, no call errors.

| Arm | Plan | Directives | Win % | Tokens in / out |
|---|---|---|---|---|
| control | seeded random opener + tempo, one re-pick | seeded random | 15.6 | - |
| ctlnoplan | none (no openers) | seeded random | 34.4 | - |
| haiku (claude-haiku-5-5) | model | model | 37.5 | 1 812 712 / 263 908 |
| sonnet (claude-sonnet-5-5) | model | model | 45.3 | 1 599 200 / 114 994 |
| opus (claude-opus-5-5) | model | model | 35.9 | 1 755 980 / 161 934 |
| sonnetnoplan | none (no openers) | model (Sonnet) | 42.2 | 1 714 784 / 125 213 |

Paired differences (same seed and side): control v ctlnoplan -18.8 points (5 better, 11 worse): random openers and tempos hurt.
Sonnet v control +29.7 (14 better, 4 worse); Haiku v control +21.9; Opus v control +20.3: every model beats its random-opener control.
Sonnet v sonnetnoplan +3.1 (7 better, 6 worse, 19 same): the plan itself adds nothing measurable. The models picked fast_expand at normal
tempo in almost every game.

Reading: the owner's test (beat the random-opener control) is passed, but only because random picks (mostly the unscreened slow/fast tempos
and re-picks) are harmful; with two near-even openers there is little for a plan to win. Model differences (Sonnet 45, Haiku 38, Opus 36)
are inside the noise of 32 games (about +-17 points). Every commander arm is below plain tier 5 (about 50 %): the commander's directives
cost the tier-5 AI strength on their own (sonnetnoplan 42 %). Next: tune the parked openers and screen the tempos, then re-run
sonnet v sonnetnoplan; a plan can only help once the menu has real choices.
