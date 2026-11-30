# Session 53 — shared rules for helpers (read after docs/COMMON.md; your brief wins if they disagree)

## Where you work and how you build
- Follow docs/process/s44_wave_rules.md "Where you work" and "Building and testing" exactly (worktree `/home/claude/wt/<id>`, branch
  `wp/s53-<id>` based on `integ-s53`, the `flock -o /tmp/rts-dn2.lock` lock, build servers off, `-m:1`, scoped tests only).
- dotnet is at `~/.dotnet/dotnet` (add `export PATH=$HOME/.dotnet:$PATH`). Git LFS files are pulled in the main clone only: in your worktree
  run `git lfs pull` once if a Game test fails on a pointer file.
- Never push, never stash, never touch another worktree or `/home/claude/rts_2027`. Commit on your branch when done.

## C-03 choice points: the contract (D-355, assumed — confirm)
D-030 / D-341 Q7: each faction has two choice slots (play positions 6 and 10). The slot's existing mission is option A; a new mission is
option B. Both rejoin at the same next mission.

Campaign file (`data/campaigns/<faction>.toml`), on the slot's entry only:
```toml
[[missions]]
id = "auth_08"
requires = ["auth_07"]
alternative = "auth_08b"                       # C-03: option B for this slot (a mission folder that exists)
choice_prompt = "Dray's bearings are good. Storm Shaft Four now, or seal it and wait?"   # plain text (titles are plain text too)
```
- The alternative is NOT listed as its own `[[missions]]` entry. Its mission.toml has the same `act`, `faction`, `next`,
  `starts_with` and `unlocks_on_win` as option A (so the tech chain is identical whichever is won), and `[mission] choice_label`
  (one short imperative line, plain text, e.g. "Seal the shaft and starve it."). Option A's mission.toml gets its own `choice_label`.
- Requirements: `requires = ["auth_08"]` on a later entry is met when EITHER auth_08 or its alternative has been won.
- Lock rule: before either is won, the player may start either. Once one is won, the slot is decided: the other shows as "not taken"
  and cannot be started. Replaying the won one stays allowed.
- Progress file: records the won mission id per slot as `choice.<slot mission id> = "<won id>"` so endings can read it later.
- Choice screen: when the player selects a slot that is still open, show choice_prompt and the two options
  (mission title + choice_label each); picking one goes to that mission's normal briefing.
</content>
</invoke>
