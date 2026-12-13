# Session 63: play-test with real game windows on the cluster (M9-15, M7-14, M10-27)

The owner asked whether the play-tests could be done without him. Two x86 cluster nodes (huntsman and prince) each ran the real game client
(MonoGame DesktopGL, Linux build of the same commit) in a virtual screen (Xvfb, software OpenGL, PulseAudio null sink), on the host network,
so the two copies talked over the home LAN exactly as two PCs would. Keys and clicks were sent with xdotool; every step was checked on a
screenshot. Scripts: k3s-cluster `claude/rts/s63/ui/` (`gamebld63.sh` builds Game + Tools with LFS data, `ui63.py up|sh|shot|down`,
`uitools.sh` installs the `k` key and `c` click helpers). One game window takes about 5 GB and 2-3 cores under the software renderer.

## What was checked (build ec7c9d8, then 90e966f with the fixes)
| Step | Result |
|---|---|
| Main menu, first-run "New here?" offer, LAN Game screen | OK |
| Host on one machine, the game appears in the other machine's list (discovery) | OK, within a few seconds, with the host's LAN address |
| Join, slot shows "not ready", faction change by the client, Ready, Start | OK |
| Lobby chat both ways | OK |
| Match start on both machines, clocks in step | OK (00:24 / 00:26 at the first look, 01:23 / 01:24 later) |
| Host commands (build a Power Plant), client commands (sail the Command Ship) | OK |
| Space pauses both ("Paused by prince", Resume button) | OK |
| Client frozen (process stopped) → host shows "Waiting for hunt... 0:12" and a "Drop hunt" button after 10 s | OK |
| Drop → an AI takes the dropped slot and the host plays on | OK |
| Dropped client resumes | **Bug (fixed, D-397):** it showed "Waiting for hunt..." (its own name) forever and was never told |
| Esc in a LAN match: Back to the game / Controls / Leave match | OK |
| Expedition on the curated map "rustbelt m2" in the LAN lobby | **Bug (fixed, D-397):** the lobby allowed it; the Command Ship could not deploy anywhere, so the player could never build. The skirmish setup already refused this map for the Expedition |
| Expedition on a generated map: Deploy (D) turns the Command Ship into the Landing Depot; the tier-1 sidebar appears | OK |
| Tutorial (tut_01): briefing, instructor voice, first objective | OK; voice lines play (`audio: voice voice/leader_tut_instructor/intro.ogg 7099 ms (volume 1, state Playing)`), and the recorded output is not silent |

## Fixes (D-397, commit 90e966f, helper package S63-LAN)
- LAN lobby: an open Expedition slot on a hand-made map without a landing coast blocks Start with the skirmish's sentence ("Slot 2: the
  Overseas Expedition needs a map with a landing coast."). A generated map gets one ocean edge for an Expedition slot, as in the skirmish.
- A dropped client is told: the host stores the drop notice and repeats it (at most once a second) when a dropped peer keeps talking; the
  client never lists itself in the waiting overlay, clears it when it is dropped or loses the host, and keeps "You were dropped from the match.
  You can keep watching." on screen. Checked again in the two windows on 90e966f: the resumed client shows that line and keeps watching while
  the AI plays its side.

## Small things seen, not changed
- After switching the lobby map away from a refused one, the host's status line kept the old refusal sentence until Start was pressed (Start
  then worked). Cosmetic.
- The host's slot list shows a tier next to a human client ("2 hunt Authority T2"). The tier only matters if the slot is handed to an AI on a drop.
- What made the host drop the frozen client in the first run (before the Drop button was pressed on purpose) is not proven; the second run
  waited correctly and offered the button.

## Still for the owner (cannot be done on Linux or without hands)
- Windows Firewall prompt on the first Host, one game over Wi-Fi, how it feels to play, and the human-win part of M7-14.
- M10-27: the voice path works on Linux (the code plays the lines and sound comes out), so the silent radio on the owner's PC is something on
  that PC (device, driver or Windows audio settings). The next game log from that PC is still what settles it.
