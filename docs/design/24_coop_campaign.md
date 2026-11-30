# Design 24 · C-04 co-op campaign over LAN (design round)

Status: **design round, no code** (session 55, package coop). Every numbered decision below gives options with trade-offs and one
recommendation; **the owner decides, nothing is built from this document until the questions in §5 are answered** (00_START_HERE
"How a session runs"). Item ids C-04-01.. are proposals for ROADMAP.

Inputs: BACKLOG C-04 ("Co-op campaign over LAN", size L, owner), design 20 §4.14 (Q-M9-n: "not in M9; possible later milestone"),
D-005 (campaign > skirmish > LAN), D-015 (missions are Lua inside `Step` with the sim RNG), D-034 (host-star LAN, 2-4 humans, family
use, no public servers), D-054 (fixed teams, team vision), D-213 (owner's M9 answers: no LAN saves, no reconnect, host leaving lets
clients continue vs AI), D-216 (M9 contracts: src/Net, `SimHost.Outbox` + `SimHost.StepWithBundle`), D-220 (dev saves and replays are
disposable), D-289 (par = bot tier-3 median x 2.5), D-355/D-359/D-360 (C-03 choice points and `Mission.Chose`).

## 1 · What co-op could mean here

Co-op means two or more people on one LAN playing the same campaign mission on the same side against the mission's enemies. The
setting stays D-034: host-star over a home network, no servers, no accounts, family and friends. Within that, the shape has four
axes. Each is a decision in §3; the summary here is to fix words.

- **How many humans.** 2 is the common case (two PCs at home). D-034 allows 2-4 per lobby.
- **Control model.**
  - *Shared control*: both humans command the **one existing human player slot** (one base, one money pool, one tech list, one
    fog view). The mission does not know there are two people.
  - *Two slots*: each human has an own player slot on the same team: own base or own share of the start force, own money, own
    tech list. Team vision (D-054) makes the map shared. The mission must know about both slots.
- **Factions.** Shared control is same-faction by definition. Two slots could in principle be mixed factions, but every campaign
  mission is written for one faction's story and tech chain (design 22), so mixed factions only fit new co-op-only maps.
- **Which missions.** All 56 campaign missions (48 spine missions plus 8 C-03 alternatives, `data/missions/{auth,dir,lb,exp}_*`), a
  chosen subset, or new co-op maps. Tutorial `tut_01` and the `drill_*` missions are left out in every option.

## 2 · What exists and what blocks it

### 2.1 Reusable today
- **Lockstep LAN, host-sequenced bundles.** `src/Net/Lockstep/LockstepHost.cs`, `LockstepClient.cs`, `TurnScheduler.cs`; messages in
  `src/Net/NetMessage.cs` (Hello / LobbyState / Start / Input / TurnBundle / Hash / Chat / Pause / PeerDropped / Desync / ResyncBegin /
  FileChunk / Bye). The host stamps `ExecTick` and `Sequence`, so arrival order never matters.
- **Two peers may already command one player.** `TurnScheduler.SetSlot(peer, player)` keeps a peer → player map
  (`_slotOf`, `src/Net/Lockstep/TurnScheduler.cs`), and `Submit` only checks `command.Player == player` for that peer. Nothing in the
  scheduler stops two peers from mapping to the same player; sequences are per player and stamped by the host. `SetupData.PeerSlots`
  (`src/Game/Lan/Lobby/SetupData.cs`) and `LanMatchSetup.PeerSlots` (`src/Game/Lan/LanMatchSetup.cs`) are peer → slot dictionaries,
  so two peers on one slot index is a legal value. What blocks it is the lobby: `LobbySlotState` holds one `Peer` per slot
  (`src/Game/Lan/Lobby/LobbySlotState.cs`).
- **Lobby, discovery, content check.** `src/Game/Lan/Lobby/LobbyHost.cs`, `LobbyClient.cs`, `LobbyData.cs`, `LobbyCodec.cs`,
  `SetupCodec.cs`; `src/Net/Discovery/*`. Lobby and setup payloads are Game-encoded blobs that src/Net never reads (`NetMessage`
  summary). The join check hashes `missions` and `campaigns` folders already (`src/Game/Lan/ContentHash.cs`, `Folders`), so a peer
  with a different mission script cannot join.
- **Drop to AI.** `LanSession` adds an `AiDriver` slot for a dropped peer's player (`src/Game/Lan/LanSession.cs` around line 458,
  `LockstepDrop` in `src/Net/Lockstep/LockstepDrop.cs`).
- **Desync resync and "continue vs AI".** A save is a full state; `LanResync` and `FileChunk` kind 1 carry it
  (`src/Game/Lan/LanResync.cs`). Mission saves already hold the Lua state, triggers, objectives, tier and choices (the "mission"
  state part, `src/Scripting/MissionHost.cs`, format tails up to `ChoicesFormatVersion = 6`), and `MissionGame.FromSave` loads them
  (`src/Game/Sandbox/MissionGame.cs`).
- **Mission scripts are deterministic lockstep citizens.** They run inside `Step` with the script RNG in the saved, hashed state
  part (D-015, `MissionHost` summary). Every peer running the same script with the same setup gets the same game.
- **Team vision and per-player tech.** Allies share vision (D-054; `Simulation.cs` "team vision"). The tech allow-list is per player
  (`MissionHost._granted[p]`, `Simulation.UnlockFilter(player, ...)` in `src/Sim/Simulation.Production.cs`).
- **Map pings and chat** outside the sim (`src/Game/Lan/LanPing.cs`, `NetMessage.Chat`), useful for "go here" between partners.
- **Replays.** Each LAN peer records from the bundle stream; the replay format carries a mission reference
  (`src/Sim/Replay/ReplayMission.cs`: mission id and script hash).

### 2.2 What blocks it today
1. **LAN matches are skirmish only.** `LanSession` builds `SkirmishGame.CreateNetworked(rulesDir, setup.Settings, ...)`
   (`src/Game/Lan/LanSession.cs`); `LanMatchSetup.Settings` is a `SkirmishSettings`. There is no networked `MissionGame`.
2. **Scripts assume one human at slot 0.** All 56 campaign mission.toml files have exactly one `role = "human"` player and it is
   slot 0 (checked with a grep over `[[players]]`). The scripts pass a literal `0` as the player: across the 56 scripts there are
   about 97 `Mission.Lose(0)`, 56 `Mission.Win(0)`, 60 `Actor.Count(0, ...)`, 41 `Trigger.OnEnter(zone, 0, ...)`, 19
   `Trigger.OnAllDestroyed(0, ...)`, 11 `Player.AddCash(0, ...)`, 10 `Actor.CountPacked(0, ...)`, 12 `Actor.Create(..., 0, ...)`,
   16 `Reinforce.*(0, ...)` and a few `Player.KeepAlive/TrackSalvage/Salvaged(0)` (e.g. `data/missions/lb_08b/mission.lua` lines 44,
   108, 179, 192; `data/missions/auth_01/mission.lua` line 127). A second human slot is invisible to all of them.
3. **The engine side also hard-codes one human.** `MissionSession.HumanSlot` is "the first player whose role is human"
   (`src/Scripting/MissionSession.cs` line 45); `MissionGame.LocalPlayer = 0` drives `IsOver` and `LocalWon`
   (`src/Game/Sandbox/MissionGame.cs` lines 20, 71-75); `CampaignService.AllowListFor` and `WithAllowList` fill the tech of the
   first human only (`src/Game/Campaign/CampaignService.cs`).
4. **Win and lose are per player.** `EndMission` (`src/Scripting/MissionHost.Api.cs`) on a win defeats every non-neutral player
   of another team (so a teammate survives a win), but on a loss defeats only the named player; with two slots, `Mission.Lose(0)`
   would end the mission (outcome Lost) while slot 1 stands.
5. **Cameras, briefings, dialogue.** `Camera.Focus` stores one hint, `Dialogue.Say` and `Media.Message` one queue
   (`src/Scripting/MissionHost.Media.cs`). Fine for shared control; for two slots the hint would pull both cameras.
6. **Progress, choices and difficulty are one player's.** `CampaignProgress` is one profile and faction: completed, difficulty by
   mission, tech set, `[choice]` (`src/Game/Campaign/CampaignProgress.cs`). `CampaignService.Start` reads it to build the allow-list,
   sets `Mission.Difficulty()` and hands choices to `Mission.Chose` (`CampaignService.cs`). The guest's own file may differ from the
   host's, and the guest's machine must not read its own file during a LAN start or the two sims diverge.
7. **C-03 choice screen** is local (mission select reads one progress file; D-355).
8. **No LAN saves, no reconnect** (D-213: Q-M9-i "never", Q-M9-m "never"). Campaign missions run 10-30 minutes.
9. **Drop to AI in a mission.** The drop path makes a skirmish `AiDriver` for the slot; mission players with `role = "ai"` are
   driven the same way (`MissionGame.SaveTemplate`), so an AI on a human mission slot is plausible, but it has never been run on a
   tech-restricted mission slot (to check in C-04-02).
10. **Par medals and Archive** are written by `CampaignFlow.WinScreen` from `game.Sim.StatsOf(MissionGame.LocalPlayer)` and
    `CampaignService.RecordWin` (`src/Game/Screens/CampaignFlow.cs`), single machine, single player.
11. **Replay header gap**: LAN and mission replays carry the mission id but not tier or choices (BACKLOG line 59); a co-op replay
    would re-run at tier 3 with no choices.

## 3 · Decisions

Effort: S = a package of a day, M = a few packages, L = a milestone. Recommendation in **bold**.

### 3.1 Player count
1. **Two humans.** Matches the "two PCs at home" case; difficulty tuning (3.7) only needs one extra step. S.
2. Two to four. Free under shared control (the scheduler takes any number of peers on one player), but four people on one base
   step on each other's queues, and under two slots every mission would need 3-4 start positions. M (shared) / L (two slots).
3. Two now, the lobby code written for N, the cap a constant. Same effort as 1; keeps the door open.

Recommendation: **option 1 (two), written as option 3 (cap is one constant)**.

### 3.2 Control model (the big one; it decides 3.3, 3.4, 3.8)
1. **Shared control of the one human slot.** Both peers send commands for player 0; the host's `TurnScheduler` already accepts
   that (§2.1). No mission, map, script or sim change. One base, one money pool, one tech list, one fog. Each player has an own
   camera, selection and control groups (all UI-side). Partners split work by talking or with pings ("you run the army, I build").
   Risks: both can cancel each other's build queue or sell the same building; the "No losses" medal is shared. S-M.
2. Two slots on one team, each with an own base. Each human gets a slot, start force and money. Needs a second human player in every
   mission.toml (appended at the end so existing slot numbers stay), a second start area per map, script changes for every literal
   `0` (§2.2 item 2), per-mission retune for two bases. L for all 56 (roughly 280 call sites, plus maps and a 12-seed sweep each).
3. Two slots, split start force, one base: the second human gets part of the units (and, in base missions, no base). Fits the
   no-base commando missions; awkward in build missions. M-L, per mission.
4. Shared control now (option 1), two slots later only for new co-op-written missions (3.3 option 3).

Recommendation: **option 4: shared control for the campaign, two slots only if co-op-only missions are written later**. It turns C-04
from a 56-mission rewrite into a lobby-and-session job, and the C&C-style "commander plus lieutenant" split works in every mission
type, including commando missions.

### 3.3 Which missions
1. **All 56 campaign missions, under shared control.** No mission changes. S (comes with 3.2 option 1).
2. A co-op subset (e.g. 2-3 per faction marked `coop = true` in mission.toml) retuned for two players. Smaller test surface, but
   under shared control there is nothing to retune that 3.7 does not cover. M.
3. New co-op missions on new or reused maps, written for two slots (3.2 option 2), maybe mixed factions. Best co-op play (two bases,
   cross-faction teamwork), most work: map, script, briefing, radio, tuning for each. L per wave of missions.

Recommendation: **option 1 now; option 3 as a later, separate wish if the owner likes co-op after playing it**.

### 3.4 How scripts address players
Only needed for two slots. Under shared control, `0` already means "the humans".
1. **Nothing changes (shared control).** S (zero).
2. `Player.Humans()` returns the list of human slots; `Mission.Humans()` the count. Scripts are edited one by one to loop over the
   list where they count, trigger or end. Explicit, but every script touches it. M API, L scripts.
3. A "human team" argument: a reserved value (e.g. `Player.HUMANS`) that `Actor.Count`, `Trigger.OnEnter`, `OnAllDestroyed`,
   `Mission.Win/Lose` and `Reinforce.*` accept and resolve to all human slots (sum for counts, any for enters, all for
   all-destroyed, team-wide for win and lose). A mechanical rewrite `0` → `Player.HUMANS` keeps solo play byte-identical when there
   is only one human. M API (Opus: script state is hashed and saved), M scripts.
4. Engine maps slot 1 onto slot 0 silently. Not recommended: hidden magic, wrong for counts and triggers.

Recommendation: **option 1 now; option 3 (with option 2's `Mission.Humans()` count for tuning) if two-slot missions come later**.

### 3.5 Progress ownership
1. The host's own solo campaign file decides what is open and receives the win; the guest gets nothing saved. S. Simple, but the
   guest's work is lost and the host's solo story is advanced by co-op play.
2. Each player's own solo file decides its own view and records the win. The two files may disagree (guest has not unlocked the
   mission); the host's file must still decide allow-list and choices, so the guest could "win" a mission locked in their own file.
   M, confusing.
3. **A separate co-op campaign per faction: `campaign_coop_<faction>.toml`, same format as `CampaignProgress`, on every machine.**
   The host's co-op file decides what is open, the allow-list, the tier record and choices; the setup blob carries the result so the
   guest never reads its own file during a start (§2.2 item 6). On a win every peer writes the same record into its own co-op file,
   so either can host the next evening. Solo campaigns are untouched. M; a new persisted file (Sonnet/Opus).
4. Option 3, plus a co-op win also marks the mission completed in each player's solo file. Faster solo progress for the guest, but it
   mixes two playthroughs and their choices. M.

Recommendation: **option 3**. Open sub-point for the owner: does a co-op win count toward opening the next faction
(`IsFactionOpen` reads all solo files today)? Recommended no: co-op stands apart.

### 3.6 C-03 choices in co-op
1. Host decides, guest sees the result. S.
2. **Host decides; the guest sees the same choice view and can mark a preference, shown on the host's screen.** Uses the existing
   chat/ping channel (outside the sim). S-M.
3. Both must pick the same option before Start. Fair, can deadlock; needs a tie rule. M.
4. Whoever picks first. Fast, feels random. S.

Recommendation: **option 2**. Choices are campaign state (the co-op file's `[choice]`), not sim state, so none of the options touch
lockstep; the chosen mission id simply goes in the setup blob and `Mission.Chose` gets the host's co-op choices (D-360).

### 3.7 Difficulty for two humans
Missions scale by `Mission.Difficulty()` tables (`Pick({t1..t5})`) and, in a few missions, `AI.SetTier` (BACKLOG C-09).
1. **Same tier picker as solo, no automatic change; the lobby notes "two commanders make it easier: consider one tier up".** Under
   shared control there is no second economy, only more attention, so the gain is modest. S.
2. Automatic +1 tier, capped at 5 (tier 5 co-op equals tier 5 solo). Deterministic, simple; overshoots for a parent playing with a
   child. S.
3. Per-human scaling in scripts via `Mission.Humans()` (more waves per human). Right for two-slot missions, pointless for shared
   control. M per mission.
4. Engine-level enemy boost for co-op (mission AI cash or build speed multiplier). Touches the sim (rules or handicap path), needs a
   sweep. M.

Recommendation: **option 1** for shared control; option 3 only together with two-slot missions. The tier recorded in the co-op file
is the tier played.

### 3.8 Drop and reconnect
Under shared control a dropped guest leaves the base fully in the host's hands; no AI is needed.
1. **Guest drops: the host keeps playing alone, no AI takeover, a notice says who left. Host drops: the guest gets "Continue alone"
   (D-213 Q-M9-j), which writes an ordinary single-player mission save of the last stepped tick and loads it; a win then is recorded
   in the guest's co-op file.** No reconnect (D-213 Q-M9-m). S-M (the converter exists for skirmish; a mission save is the existing
   `MissionGame` save path).
2. As 1, but an AI takes the dropped human's share. Meaningless with one shared slot; only for two slots. M.
3. Allow reconnect for co-op only (host pauses, sends the save, the guest rejoins). Contradicts Q-M9-m; needs a new D entry. M.

Recommendation: **option 1**.

### 3.9 Saves and replays
1. **No co-op saves (D-213 Q-M9-i stands); one sitting per mission. The "Continue alone" save of 3.8 is the only save, and it is a
   solo save. Each peer writes a LAN replay from the bundle stream with the mission reference; add tier and choices to the replay
   header in the same package, which also fixes the BACKLOG line-59 gap for solo mission replays.** S-M (replay header is a persisted
   format: Sonnet/Opus; D-220 means no loader for old replays).
2. Host-only save and resume for co-op (resume opens a lobby from the save, the guest rejoins). Contradicts Q-M9-i; a new D entry;
   needs the save transfer (FileChunk kind 1 exists for resync). M.
3. No saves and no replays in co-op. Least work, loses the desync-report tool. Not recommended.

Recommendation: **option 1**. If evenings run out mid-mission, option 2 is the natural follow-up, decided separately.

### 3.10 Rewards: par medals and Archive
1. **Each machine records the medals and Archive unlocks a solo win would give, from the shared stats** (`ProfileRecorder` and
   `ArchiveProgress.MarkCampaignMission`, `CampaignFlow.WinScreen`). S.
2. Archive yes, medals no (par times were set for one player, D-289). S.
3. Separate co-op medals (a third column on the profile). M, little value.

Recommendation: **option 1**. Par is a bot-based time; two humans beating it is fine for a family game.

### 3.11 UI
1. **LAN lobby gets a mode switch "Skirmish / Co-op campaign".** In co-op mode the host picks faction and mission from the host's
   co-op progress (same mission-select model as solo, `MissionSelectModel`), and the tier; the slot list shows "Commander" (host)
   and "Lieutenant" (guest) on the one human slot; the map is the mission's and cannot change. On Start both see the briefing, both
   press Ready, then the mission starts. On a win both see the debrief; on a loss the host gets Retry (a new Start with the same
   mission) and the guest waits. M.
2. A separate "Co-op" entry on the main menu with its own lobby screen. Clearer for a child, duplicates lobby code. M-L.
3. Co-op launched from the solo campaign screen ("Invite a LAN partner"). Natural from the story side, but the campaign screen then
   needs the whole LAN join flow. M-L.

Recommendation: **option 1**, reusing `LobbyScreen` and the mission-select model.

## 4 · Phased build plan

Model guide (00_START_HERE): Sonnet/Opus for netcode, persisted formats and anything that changes hashed state; Haiku for UI wiring
and text once the contracts exist. All phases assume the recommendations of §3; a different answer to 3.2 replaces phases 2-4 with
the two-slot plan at the end.

- **C-04-01 · Shared slot in the lobby and setup (S, Sonnet).** `LobbySlotState` gets a co-commander peer (or `LobbyData` a
  peer → slot list), `LobbyCodec`/`SetupCodec` encode it, the host calls `TurnScheduler.SetSlot` for both peers on player 0,
  `NetProtocol.Version` goes to 2 (wire change). Tests: two peers' commands for player 0 are both sealed; a third peer's command for
  player 0 is refused; loopback soak with two peers on one slot of a skirmish shows 0 desyncs.
  *Owner can try:* LAN skirmish in two game windows on one PC (the second joins by IP 127.0.0.1), both commanding the same base.
- **C-04-02 · Networked mission game (M, Opus).** A `MissionGame` built from a setup blob instead of a local progress file:
  faction, mission id, tier, allow-list, choices and seed travel in Start (a "mission setup" variant of `SetupData`; `LanMatchSetup`
  takes either settings type). `LanSession` hosts a `MissionGame` (script host, objectives, outputs) through the same
  `SimHost.StepWithBundle` seam; `IsOver`/`LocalWon` read the shared slot. `Tools lan soak --mission <id>` runs two in-process peers
  with the AI on player 0 over loopback with loss and jitter and compares hashes. Check that an `AiDriver` plays a tech-restricted
  human slot correctly (§2.2 item 9). Resync with a mission save in a test.
  *Owner can try:* `Tools lan soak --mission auth_01 --minutes 10` prints 0 desyncs; two windows play auth_01 together from a debug
  start.
- **C-04-03 · Co-op progress and flow (M, Sonnet for the file, Haiku for screens).** `campaign_coop_<faction>.toml` (format of
  `CampaignProgress`, own path), co-op mode in the lobby (3.11), mission select from the host's co-op file, briefing on both
  machines with Ready, debrief on both, win recorded on every peer, medals and Archive per machine (3.10).
  *Owner can try:* menu → LAN Game → Co-op campaign, play auth_01 and auth_02 with the second PC, see both machines' co-op files list
  them.
- **C-04-04 · Drops and host leaving (S, Sonnet).** Guest leaves: notice, host plays on. Host leaves: guest's "Continue alone"
  writes a solo mission save (with co-op linkage so a win goes to the co-op file) and loads it.
  *Owner can try:* pull the host's network cable mid-mission; the guest continues and wins alone.
- **C-04-05 · Choices and replays (S-M, Sonnet).** C-03 choice view on both machines, guest preference shown to the host (3.6);
  replay header gains tier and choices (persisted format; D-220, no old loader); co-op replay plays back headless in a test.
  *Owner can try:* a C-03 slot (e.g. auth_08 / auth_08b) chosen by the host with the guest's mark shown; watch the replay.
- **C-04-06 · Acceptance (S).** Loopback mission soak in CI for one mission per faction, the owner's two-PC evening (one build
  mission, one commando mission, one C-03 slot), golden co-op replay.

**Smallest useful first version: C-04-01 + C-04-02 + C-04-03** (about 3-4 packages): two humans, shared control of the one human
slot, all 56 missions, host picks mission, tier and choices from a separate co-op progress file, no saves, a dropped guest just
leaves. C-04-04 and C-04-05 are small follow-ups.

**If the owner picks two slots (3.2 option 2) instead:** C-04-01 as above but one slot per human; then (a) the human-team script API
(3.4 option 3, M, Opus: script state is hashed and saved); (b) engine fixes for `HumanSlot`, `LocalPlayer`, `AllowListFor`,
`EndMission` loss rule (M, Opus); (c) per-mission conversion in waves of 8 missions: second `[[players]]` appended last, second start
area, `0` → `Player.HUMANS`, per-human wave scaling, 12-seed sweep per mission (L overall, Haiku for edits, Sonnet for tuning);
(d) AI takeover of a dropped human's slot (M). Roughly a milestone of its own.

## 5 · Open questions (ready to paste into docs/OPEN_QUESTIONS.md under "Open")

- ⚪ Q-107 · C-04 control model. Options: (a) **shared control: both humans command the one human slot of every mission (one base, one
  money pool); no mission changes**; (b) two slots on one team with two bases, which needs every one of the 56 missions edited and
  retuned; (c) shared control now, two slots only for new co-op-only missions later. Recommendation: (c) (it starts as (a)).
  docs/design/24_coop_campaign.md §3.2.
- ⚪ Q-108 · C-04 player count. Options: (a) **two humans (cap kept as one constant)**; (b) up to four on the shared base.
  Recommendation: (a). §3.1.
- ⚪ Q-109 · C-04 which missions. Options: (a) **all 56 campaign missions (tutorial and drills excluded)**; (b) a marked co-op subset;
  (c) new co-op missions only. Recommendation: (a), and (c) later only if wanted. §3.3.
- ⚪ Q-110 · C-04 progress. Options: (a) host's solo campaign file; (b) each player's solo file; (c) **a separate co-op campaign file per
  faction on every machine: the host's decides what is open, every peer records the win; solo campaigns untouched, and a co-op win does
  not open the next faction**; (d) (c) plus the win also counts in each solo file. Recommendation: (c). §3.5.
- ⚪ Q-111 · C-04 C-03 choices. Options: (a) host decides; (b) **host decides, the guest's preferred option is shown to the host**;
  (c) both must agree; (d) first pick wins. Recommendation: (b). §3.6.
- ⚪ Q-112 · C-04 difficulty. Options: (a) **same tier picker as solo, no automatic change, a lobby hint to try one tier up**; (b) automatic
  +1 tier capped at 5; (c) more enemies per human in scripts (two-slot missions only). Recommendation: (a). §3.7.
- ⚪ Q-113 · C-04 drops, saves, replays. Options: (a) **keep D-213 (no LAN saves, no reconnect): a dropped guest just leaves; if the
  host leaves, the guest may continue alone from a solo mission save; replays from the bundle stream, with tier and choices added to
  the replay header**; (b) as (a) plus host-only co-op save and resume (new D entry, overrides Q-M9-i for co-op). Recommendation: (a).
  §3.8, §3.9.
- ⚪ Q-114 · C-04 rewards and UI. Options: (a) **each machine records medals and Archive unlocks as for a solo win; co-op is a mode switch
  in the existing LAN lobby (Commander and Lieutenant on the one slot; briefing and debrief on both machines)**; (b) Archive only, no
  medals; (c) a separate main-menu Co-op screen. Recommendation: (a). §3.10, §3.11.
- ⚪ Q-115 · C-04 scope and timing. Options: (a) **build the smallest useful version (C-04-01..03) in one session, then C-04-04..06**;
  (b) all of C-04-01..06 in one go; (c) park C-04 behind C-12 (the remaining expansion missions). Recommendation: (a). §4.

## 6 · Risks and notes
- **Setup must come from the host only.** Allow-list, tier, choices and seed travel in Start; a guest reading its own progress during
  a LAN start would desync on tick 1. C-04-02's test: a guest with an empty co-op file and one with a full one both match the host.
- **Shared-control friction.** Two people can cancel each other's queue or sell each other's buildings. Accepted for family play;
  pings and chat exist. A later nicety: show the partner's camera rectangle on the minimap (UI only).
- **Mission outputs are global.** `Camera.Focus` pulls both cameras and radio plays on both machines: right for shared control.
- **Mission length vs no saves.** Some missions run 20-30 minutes; Q-113 (b) is the escape hatch if that hurts.
- **No sim, rules-hash or save-format change** in the recommended path; protocol version 2 and the replay header (tier, choices)
  are the only format changes, both covered by D-220.
