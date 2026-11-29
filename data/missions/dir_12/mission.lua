-- Directorate 12: Order Seven (schema 2, S49 C-12 wave B, design 22 section 3.2). Hero on the radio: the Voice (Odette Larkin); Commissar Thrall by loudspeaker; one Authority net line (Fenn).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- No base. Flow: take the tunnel line over the one causeway of the river, past the Authority pickets, to the head site on the south bank, break a Bore through into a hatch within eight cells of the
-- Ash Ridge command (the rule dir_04 opens with) before the dawn clock runs out, and hold that hatch while the line is sealed. Hidden bonus: the listening post west of the start.
-- Enemy pressure is unit count only (D-061): pickets by tier, a patrol, a sortie when the party crosses, and two counter-waves while the hatch is sealed.

local SPEAKER = "leader_dir_larkin"
local THRALL = "leader_dir_thrall"
local FENN = "leader_auth_fenn"

function OnInit()
  state.over = false
  state.crossed = false
  state.hatch = false
  state.sealed = false
  state.gap = 0
  state.waves = 0

  Objective.Add("cross", "d12.obj.cross", true)
  Objective.Add("hatch", "d12.obj.hatch", true)
  Objective.AddHidden("listen", "d12.obj.listen", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("cross", "south_bank")
  Objective.SetTarget("hatch", "head_site")
  Objective.SetTarget("listen", "zone_listen")
  Media.MessageKey("d12.start")
  Dialogue.Say(THRALL, THRALL, "d12.radio.thrall")
  Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.start")
  Camera.Focus("north_bank", 120)

  -- The Authority has no base here: both its pieces stay in the game whatever happens to them (Player.KeepAlive, S47); only this script ends the mission.
  Player.KeepAlive(1, true)
  PlacePickets()

  -- no base: the sim will not end the mission when the party dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, PartyLost)
  Trigger.OnDestroyed("listen_post", ListenDown)
  Trigger.OnSeen("zone_listen", 0, ListenSeen)
  Trigger.Every(20, Poll)
  Trigger.AfterDelay(500, FennRadio)
  Trigger.AfterDelay(1500, Patrol)
  -- the visible clock: the dawn shift change; a hatch must stand by then
  Mission.Timer("dawn", Pick({ 9600, 9000, 8400, 7800, 7200 }), Dawn, "d12.timer.dawn")
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Troops(rifles, rockets, jeeps)
  local types = {}
  for i = 1, rifles do types[#types + 1] = "auth_rifleman" end
  for i = 1, rockets do types[#types + 1] = "auth_rocketeer" end
  for i = 1, jeeps do types[#types + 1] = "auth_jeep" end
  return types
end

-- The pickets: one on the north end of the causeway, one on the south end, one on the south bank near the head site.
function PlacePickets()
  Picket(Troops(Pick({ 2, 2, 2, 3, 4 }), Pick({ 0, 0, 0, 1, 1 }), 0), { x = 53, y = 43 })
  Picket(Troops(Pick({ 1, 1, 2, 3, 4 }), Pick({ 0, 0, 1, 1, 1 }), 0), { x = 54, y = 51 })
  Picket(Troops(Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 1 }), 0), { x = 60, y = 61 })
end

-- A tier can leave a picket empty.
function Picket(types, cell)
  if #types > 0 then Actor.CreateGroup(types, 1, cell) end
end

function FennRadio()
  if state.over then return end
  Dialogue.Say(FENN, FENN, "d12.radio.fenn")
end

-- A patrol up from the ridge walks the south bank toward the causeway.
function Patrol()
  if state.over then return end
  Media.MessageKey("d12.patrol")
  Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.patrol")
  Reinforce.Zone(1, Troops(Pick({ 2, 2, 3, 4, 5 }), Pick({ 0, 0, 0, 1, 1 }), 0), "spawn", Map.Center("south_bank"))
end

-- One poll covers the crossing, the hatch, the seal and every lose check.
function Poll()
  if state.over then return end
  local bores = Actor.Count(0, "dir_bore")
  local hatch = Actor.CountInZone("head_site", 0, "dir_hatch")
  local across = Actor.CountInZone("south_bank", 0)
  if not state.crossed and across >= 4 then
    state.crossed = true
    Objective.Complete("cross")
    Media.MessageKey("d12.cross")
    Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.cross")
    Camera.Focus("south_bank", 100)
    Sortie()
  end
  if hatch >= 1 and not state.hatch then
    state.hatch = true
    Media.MessageKey("d12.hatch")
    Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.hatch")
    Camera.Focus("head_site", 120)
    Mission.TimerCancel("dawn")
    StartSeal()
  end
  if state.hatch and not state.sealed and hatch == 0 then
    -- the hatch fell before the line was sealed: the spare Bore may raise another
    state.hatch = false
    Mission.TimerCancel("seal")
    Media.MessageKey("d12.hatchlost")
  end
  -- nothing left that can raise a hatch (a Bore breaking through counts for a few polls: it is neither Bore nor hatch for a moment)
  if hatch == 0 and bores == 0 and not state.sealed then
    state.gap = state.gap + 1
    if state.gap >= 5 then Fail("d12.lost.bores") end
  else
    state.gap = 0
  end
  CheckWin()
end

-- The sortie from the ridge when the party is across.
function Sortie()
  Media.MessageKey("d12.sortie")
  Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.sortie")
  Reinforce.Zone(1, Troops(Pick({ 2, 3, 4, 5, 6 }), Pick({ 0, 0, 0, 1, 1 }), Pick({ 0, 0, 0, 0, 1 })), "spawn", Map.Center("head_site"))
end

-- The hatch stands: the line is sealed when it has stood for the visible clock. Two counter-waves come at it.
function StartSeal()
  Mission.Timer("seal", Pick({ 900, 1000, 1100, 1200, 1300 }), Sealed, "d12.timer.seal")
  Trigger.AfterDelay(Pick({ 200, 200, 180, 160, 120 }), CounterWave)
  Trigger.AfterDelay(Pick({ 520, 500, 480, 440, 400 }), CounterWave)
end

function CounterWave()
  if state.over or state.sealed or not state.hatch then return end
  state.waves = state.waves + 1
  Media.MessageKey("d12.wave")
  Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.wave")
  Reinforce.Zone(1, Troops(Pick({ 2, 3, 4, 5, 6 }), Pick({ 0, 0, 1, 1, 1 }), Pick({ 0, 0, 0, 1, 1 })), "spawn", Map.Center("head_site"))
  Camera.Focus("head_site", 120)
end

function Sealed()
  if state.over or state.sealed or not state.hatch then return end
  state.sealed = true
  Objective.Complete("hatch")
  Media.MessageKey("d12.sealed")
  CheckWin()
end

function PartyLost()
  if state.over then return end
  Fail("d12.lost.party")
end

function Dawn()
  if state.over or state.hatch then return end
  Fail("d12.lost.dawn")
end

function Fail(key)
  if state.over then return end
  state.over = true
  Mission.TimerCancel("dawn")
  Mission.TimerCancel("seal")
  Media.MessageKey(key)
  Mission.Lose(0)
end

function ListenSeen()
  if Objective.Status("listen") == "active" then
    Objective.Reveal("listen")
    Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.listen")
  end
end

function ListenDown()
  if Objective.Status("listen") == "active" then
    Objective.Reveal("listen")
    Objective.Complete("listen")
    Media.MessageKey("d12.listen.down")
  end
end

function CheckWin()
  if not state.over and state.sealed and Mission.AllPrimaryDone() then
    state.over = true
    Mission.TimerCancel("dawn")
    if Objective.Status("listen") == "active" then Objective.Reveal("listen") end
    Media.MessageKey("d12.win")
    Dialogue.Say(SPEAKER, SPEAKER, "d12.radio.win")
    Mission.Win(0)
  end
end
