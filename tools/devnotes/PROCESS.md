# Processing developer notes (agent procedure)

The owner plays a Debug build, presses Ctrl+F1 (or Pause/Break, or Scroll Lock), types a note, and the game saves `.devnotes/<stamp>.json`
(+ a `.png`, git-ignored) at the repo root. Your job: turn each new note into one small, separately revertable fix.

Read `docs/00_START_HERE.md` first and obey its hard rules. In particular:
- **Determinism:** nothing in `src/Sim` may use float, wall-clock time or unseeded RNG. If a fix changes sim behaviour, re-pin the goldens the
  way `docs/HANDOFF.md` describes (`RTS_UPDATE_GOLDEN=1`, CombatTests final hash, SkirmishDefaultHashTests) and say so in the summary.
- **Licensing:** no EA code, names or assets; keep `docs/LICENSING.md` right.
- **Never guess an owner decision.** Balance numbers, story text, names, art direction and other design choices are not yours to pick: run
  `notes.py skip` with a concrete question instead of changing anything.

## Setup (once per run)
1. `git status` must be clean. Work on a branch `devnotes/<yyyy-mm-dd>` (create it from main if you are not on it). Never push to main
   directly: land by pull request per the repo rule when the owner asks, or leave the branch for them.
2. `python3 tools/devnotes/notes.py list` prints the new notes oldest first, one JSON object per line (id, created, note, scene,
   screen, screenshot path). If an id was passed as an argument, handle only that note (`notes.py show <id>`). Nothing new: say so and stop.

## For each note, in order
1. **Look.** Read the screenshot image (Read tool on the `screenshot` path; the PNG may be missing on a fresh clone: then work from the
   text) and `notes.py show <id>`. The JSON tells you the screen, scene (mission id or map, seeds, AI tier, faction, tick), camera,
   selection and recent log errors: use the seeds and tick to reproduce.
2. **Find the cause.** Search the code for what the note and picture show. State the cause in one sentence before editing.
3. **Decide.** If the note asks for a design or balance decision, is unclear, or cannot be traced: `notes.py skip <id> --reason "<question>"`,
   commit that file alone (`chore(devnote): needs owner [note <id>]`), and go on to the next note.
4. **Fix** with the smallest change that removes the cause. No refactors, no neighbouring clean-ups.
5. **Test.** When the bug is testable, add or adjust a test that fails before the fix and passes after (check the "fails before" half by
   running it on the unfixed code, or by reasoning if that is impossible). Build both configs that matter
   (`dotnet build RTS_2027.slnx -c Debug -v q`, `-c Release`) and run the scoped tests (`dotnet test tests/<Project> --filter ...`). A red
   test that is not yours (for example Git LFS asset stubs) is reported, not fixed.
6. **Close the note.** `python3 tools/devnotes/notes.py done <id> --summary "<what you changed, 1-3 sentences>" --commit pending`.
   A commit cannot contain its own sha, so the note says `pending`; `git log --oneline -- .devnotes/<id>.json` finds the commit.
   (If you want the sha in the file, add a second tiny `chore(devnote): record sha [note <id>]` commit; the fix commit stays revertable alone.)
7. **One git commit per note**, containing the code fix, the test, and the updated `.devnotes/<id>.json`:
   ```
   fix(devnote): <short summary> [note <id>]

   Note: "<the owner's note text, verbatim>"

   <what changed and why, in two or three lines; mention re-pinned goldens if any>
   ```
   One note, one commit, so `git revert <sha>` undoes exactly that fix. Never mix two notes in a commit.

## Finish
Report a table for the owner, one row per note: **note -> commit -> how to check it -> how to roll back** (`git revert <sha>`), then the
notes you skipped with the question for each. Do not push or merge unless the owner said so.
