#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (c) RTS_2027 contributors. See LICENSE.
"""Developer notes (S66-DEVNOTES-AGENT): list, show and close the notes the Debug build writes to .devnotes/.

Commands (Python 3 standard library only):
  notes.py list                                   new notes, oldest first, one JSON object per line
  notes.py show <id>                              the whole note file
  notes.py done <id> --summary "..." --commit <sha>   status "processed" + the processed object
  notes.py skip <id> --reason "..."               status "needs_owner" (a design decision or unclear note)
  notes.py selftest                               a tiny self-test in a temp folder

A note whose status is not "new" is never listed again. The notes folder is <repo root>/.devnotes (override with --dir).
"""
import argparse
import datetime
import json
import os
import sys
import tempfile

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEFAULT_DIR = os.path.join(REPO, ".devnotes")


def note_path(folder, note_id):
    path = os.path.join(folder, note_id + ".json")
    if os.path.basename(note_id) != note_id or not os.path.isfile(path):
        raise SystemExit("no such note: " + note_id)
    return path


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def save(path, data):
    """Atomic write: temp file in the same folder, flushed, then renamed over the note."""
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")
        f.flush()
        os.fsync(f.fileno())
    os.replace(tmp, path)


def all_notes(folder):
    notes = []
    if not os.path.isdir(folder):
        return notes
    for name in sorted(os.listdir(folder)):
        if not name.endswith(".json"):
            continue
        try:
            data = load(os.path.join(folder, name))
        except (OSError, ValueError):
            continue
        if isinstance(data, dict) and "id" in data:
            notes.append(data)
    notes.sort(key=lambda n: (str(n.get("created", "")), str(n.get("id", ""))))
    return notes


def scene_summary(note):
    scene = note.get("scene") or {}
    keys = ("kind", "mission_id", "map", "biome", "map_seed", "sim_seed", "layout", "ai_tier", "player_faction", "tick")
    return {k: scene[k] for k in keys if scene.get(k) is not None}


def cmd_list(folder, _args):
    for n in all_notes(folder):
        if n.get("status") != "new":
            continue
        print(json.dumps({
            "id": n["id"], "created": n.get("created"), "note": n.get("note", ""), "scene": scene_summary(n),
            "screen": n.get("screen"), "screenshot": os.path.join(folder, n.get("screenshot", n["id"] + ".png")),
        }, ensure_ascii=False))


def cmd_show(folder, args):
    print(json.dumps(load(note_path(folder, args.id)), indent=2, ensure_ascii=False))


def now_iso():
    return datetime.datetime.now().astimezone().replace(microsecond=0).isoformat()


def cmd_done(folder, args):
    path = note_path(folder, args.id)
    data = load(path)
    data["status"] = "processed"
    data["processed"] = {"at": now_iso(), "summary": args.summary, "commit": args.commit}
    save(path, data)
    print("processed " + args.id)


def cmd_skip(folder, args):
    path = note_path(folder, args.id)
    data = load(path)
    data["status"] = "needs_owner"
    data["processed"] = {"at": now_iso(), "reason": args.reason}
    save(path, data)
    print("needs_owner " + args.id)


def selftest():
    with tempfile.TemporaryDirectory() as folder:
        def write(i, created, status="new"):
            save(os.path.join(folder, i + ".json"), {"id": i, "created": created, "status": status, "note": "n " + i,
                                                     "screenshot": i + ".png", "scene": {"kind": "skirmish", "tick": 5, "map": None}, "processed": None})
        write("b", "2026-12-17T10:00:00-06:00")
        write("a", "2026-12-17T09:00:00-06:00")
        write("c", "2026-12-17T08:00:00-06:00", status="processed")
        ids = [n["id"] for n in all_notes(folder) if n["status"] == "new"]
        assert ids == ["a", "b"], ids
        assert scene_summary(load(os.path.join(folder, "a.json"))) == {"kind": "skirmish", "tick": 5}
        ns = argparse.Namespace(id="a", summary="fixed it", commit="abc123", reason="why?")
        cmd_done(folder, ns)
        d = load(os.path.join(folder, "a.json"))
        assert d["status"] == "processed" and d["processed"]["commit"] == "abc123" and d["processed"]["summary"] == "fixed it"
        assert [n["id"] for n in all_notes(folder) if n["status"] == "new"] == ["b"]
        cmd_skip(folder, ns.__class__(id="b", reason="design call"))
        d = load(os.path.join(folder, "b.json"))
        assert d["status"] == "needs_owner" and d["processed"]["reason"] == "design call"
        assert not [n for n in all_notes(folder) if n["status"] == "new"]
        assert not [f for f in os.listdir(folder) if f.endswith(".tmp")]
        try:
            note_path(folder, "../x")
        except SystemExit:
            pass
        else:
            raise AssertionError("a path in the id must be refused")
    print("selftest ok")


def main(argv):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--dir", default=DEFAULT_DIR, help="notes folder (default: <repo>/.devnotes)")
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("list")
    sub.add_parser("selftest")
    s = sub.add_parser("show"); s.add_argument("id")
    d = sub.add_parser("done"); d.add_argument("id"); d.add_argument("--summary", required=True); d.add_argument("--commit", required=True)
    k = sub.add_parser("skip"); k.add_argument("id"); k.add_argument("--reason", required=True)
    args = p.parse_args(argv)
    if args.cmd == "selftest":
        selftest()
    else:
        {"list": cmd_list, "show": cmd_show, "done": cmd_done, "skip": cmd_skip}[args.cmd](args.dir, args)


if __name__ == "__main__":
    main(sys.argv[1:])
