# Session 53 — C-03 alternatives wave (shared brief; read after docs/COMMON.md and docs/process/s53_wave_rules.md)

Owner approved the pilot auth_08b "Seal Shaft Four" and said: build the other seven alternatives the same way (D-355).
**Your reference implementation is auth_08b**: data/missions/auth_08b/* (header comment = design, mission.lua, briefing.md, locale.toml),
tests/Scripting.Tests/S53/S53Auth08bTests.cs, and its walk `Auth08b` in tests/Scripting.Tests/M8_15/CampaignWalks.cs (grep it).

## What you build (one alternative mission = option B of a C-03 slot)
1. `data/missions/<alt>/` copying option A's map, act, faction, `next`, `[starts_with]` and `[unlocks_on_win]` EXACTLY (the tech chain must not
   depend on the choice). The human `[players].tech` may add mission-only kit like auth_08b does. Same schema = 2. No `par_seconds` (the lead
   sets pars after the sweep). `choice_label = "<one short imperative line>"` in `[mission]`.
2. Add `choice_label = "<line>"` to option A's `[mission]` (your only edit to option A).
3. Header comment with the design, the mission script, briefing.md in option A's briefing style and voice, locale.toml. Players see seconds or
   minutes, never ticks (20 ticks = 1 second). Only characters option A's own files already name; no new named people, no story outcomes beyond
   the dilemma. Tiers 1-5 scale by unit counts the way option A does (D-061); every Reinforce squad <= 32 units at every tier.
4. Tests: `tests/Scripting.Tests/S53/S53<Alt>Tests.cs` modelled on S53Auth08bTests (loads and runs at tiers 1, 3, 5 with no script errors or
   locale warnings, objectives set up, tech lists equal option A's, tier-3 bot walk wins).
5. Bot walk: implement the stub in YOUR file `tests/Scripting.Tests/M8_15/CampaignWalks.S53<Alt>.cs` (method and its `...Limit` const). The
   switch case and the TickLimit hook already exist in CampaignWalks.cs: do NOT edit CampaignWalks.cs.
6. Tier 5 (D-349): probe 1-2 seeds; raise tier 5 only until the walk loses, then step back one so tier 5 still wins every probed seed.

## You own / do not touch
- YOU OWN: data/missions/<alt>/**, the choice_label line in option A's mission.toml, tests/Scripting.Tests/S53/S53<Alt>Tests.cs,
  tests/Scripting.Tests/M8_15/CampaignWalks.S53<Alt>.cs.
- DO NOT TOUCH: data/campaigns/*.toml (the lead wires the slot), CampaignWalks.cs, src/**, tools/**, other missions, other helpers' files.
- Don't add packages, weaken checks, or stop early to ask: stub a story question with `-- PENDING Q-C03-n` and list it.
- HARD STOP: pushing, deleting files you don't own, external services.

## Tests (lock rules in docs/process/s44_wave_rules.md; seven helpers share 2 CPUs: keep builds few and filters narrow)
- While working: `flock -o /tmp/rts-dn2.lock timeout 580 dotnet test tests/Scripting.Tests -v q -m:1 --disable-build-servers --filter "FullyQualifiedName~S53<Alt>"`
- Once at the end: filter `S53<Alt>|MissionSchema|NoRebuild|MissionReplay`. The lead runs S48UpgradeGate, MissionLinks and the full suite after merging.

## Finish
Commit `feat(campaign): <alt> <Title>, C-03 alternative of <A> [C-03]` with your session's attribution. Don't push. Reply in under 25 lines:
COMMITS / CHECK / tier-5 step table / a proposed `choice_prompt` for the slot (one plain sentence posing the dilemma) / SKIPPED / QUESTIONS /
a 3-line summary of how the mission plays.
