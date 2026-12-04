# Session 60: headless LAN test across real machines (M9-16)

**Why.** M9-15 (the owner's two-PC test) had never run. The owner asked whether the lead could run it on the cluster (D-389). The game's existing
`lan soak --udp` keeps every peer in one process on 127.0.0.1, so it never crossed a real network. Session 60 added two headless commands that
run as separate processes on separate machines, and ran them on the home LAN.

## The commands (src/Tools/LanPeer.cs, LanCommands.cs)
- `Tools lan host [--players 2..4] [--port 47270] [--ticks 4000] [--seed 1] [--tier 1..5] [--delay 2|3|4] [--bind ip] [--wait-s 300] [--advertise] [--discovery-port 47271]`
- `Tools lan join (--host ip[:port] | --discover) [--tier 1..5] [--wait-s 300]` (players, ticks, seed and delay come from the host; a joiner that
  passes a different value stops with an error).
- The joiner sends the game's Hello (protocol, build version, rules hash); a mismatch is refused with the lobby's wording. Each machine runs a tiered
  AI for **its own slot** and sends its commands through the lockstep layer, as a human player's commands go; the host runs slot 0 only.
- Real clock, 20 ticks a second (a 6 000-tick match takes about 5 minutes). Every 1 000 ticks a progress line; at the end
  `LAN RESULT role=... finished=... hashes=... desyncs=... final=<hash> rtt_ms=... wall_s=...`, and on the host `replay=ok|bad`
  (the host's bundle stream replayed offline). Exit 0 = in sync to the end.
- Run from a folder with `data/rules` above it (the build output folder works).

## Cluster runs (pods on the host network, so the nodes are on the home subnet like two PCs; script k3s-cluster `claude/rts/s60/lan60.py`)
| Run | Host | Joiners | Players / ticks / tier | Result |
|---|---|---|---|---|
| l1 | huntsman (x86) `--advertise` | sneezy (Pi) `--discover` | 2 / 6 000 / 3 | discovery found "headless host" in 5 s; 375 hashes compared, 0 desyncs, replay ok, same final hash |
| l2 | prince (x86) | doc, sleepy, happy (Pis) | 4 / 6 000 / 3 | 1 125 hashes on the host, 375 per joiner, 0 desyncs, replay ok, all four final hashes equal |
| l3 | sneezy (Pi) | huntsman (x86) | 2 / 20 000 / 5, seed 7 | 1 250 hashes, 0 desyncs, replay ok, 17 minutes; commands: host 701, joiner 1 015, none rejected |
| l5/l6 | prince (x86) | doc, happy (Pis); happy's process killed at ~tick 2 000 | 3 / 4 000 / 3 | the host dropped the dead peer on timeout (tick 1 935) and the match went on; host and doc finished in sync, replay ok |

Side findings: a joiner that arrives after the start is refused with the game's own message ("The game has already started."). The first version
of the headless host never finished after a drop (it waited for hashes from the dropped peer); fixed in the same session.

**What this proves:** real UDP between machines, LAN discovery on a real subnet, the handshake, lockstep with every peer commanding its own slot,
2-4 players, a long tier-5 match, a drop mid-game, and that the simulation stays bit-identical between **arm64 and x86** (a cross-architecture
check two Windows PCs could not give).

**What it does not prove (the owner's remaining check, M9-15, about 10 minutes):** the game windows' LAN lobby screens, the Windows firewall
prompt on first host, Wi-Fi, in-game chat, and the co-op campaign mode in two windows (co-op ran only in the in-process soak, `lan soak --mission`).
USER_CHECKS has the steps.
