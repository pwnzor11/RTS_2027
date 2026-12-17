# Developer notes (Debug builds only)

Spot a problem while playing, leave a note without leaving the game, and let Claude Code fix it later.

1. **Run a Debug build:** `dotnet run --project src/Game -c Debug` (or F5 in Visual Studio). Release builds, CI and the shipped game do not
   contain this feature at all (the code is not compiled outside Debug; a Release test guards it).
2. **Press Ctrl+F1 (or Pause/Break, or Scroll Lock)** on any screen. The game takes a screenshot first, then opens a small window with a thumbnail and a text
   box (Backquote is already the game's "cycle subtype" key, so it is not used). Type a short note (500 characters at most; it may be empty).
3. **Enter or the Send button** saves the note; **Esc** closes the window without saving. While it is open the game is paused (in a LAN match it
   keeps running) and takes no input. The window title confirms "dev note saved".
4. **Where the notes go:** `.devnotes/` at the repo root: `<yyyyMMdd_HHmmss>.png` (git-ignored, it is large) and `<same name>.json` (tracked): your
   note, screen, scene (mission or map, seeds, AI tier, faction, tick), camera, selection and recent log errors. Outside a checkout they go to a
   `devnotes` folder in the game's data folder.
5. **Let the agent fix them:** in your open Claude Code session in this repo run `/process-new-notes` (or `/process-new-notes <id>` for one
   note). It follows `tools/devnotes/PROCESS.md`: one fix, one test where possible, one commit per note on a `devnotes/<date>` branch.
   Notes that need your decision are marked `needs_owner` with a question instead of being changed.
6. **Roll one fix back:** `git revert <sha>` (the report lists the commit for every note; `git log --oneline -- .devnotes/<id>.json` finds it).
7. **Check the notes by hand:** `python3 tools/devnotes/notes.py list` / `show <id>`; `python3 tools/devnotes/notes.py selftest` runs the self-test.
