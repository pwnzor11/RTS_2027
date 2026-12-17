---
description: Process the new developer notes in .devnotes/ (optional argument: one note id)
---
Process the developer notes the owner left from the Debug build. Read `tools/devnotes/PROCESS.md` and follow it exactly: list the new notes
with `python3 tools/devnotes/notes.py list`, look at each screenshot and note, make the smallest fix, test it, close the note with
`notes.py done`, and make one git commit per note. Never guess an owner decision (use `notes.py skip`). Do not push or merge.

Argument (optional): a note id. If given, process only that note: $ARGUMENTS
