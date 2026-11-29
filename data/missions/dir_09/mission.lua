-- Directorate 09: The Glass Road (schema 2, S49 C-12 wave A, design 22 section 3.2). Hero on the radio: the Voice (Odette Larkin).
-- Cameos: Thrall (the Directorate net) and war-captain Calloway-Ross (a Left Behind caravan plays a Directorate broadcast back with the words changed).
-- Build and destroy: find the soft ground in the glass belt (scout zones), hold the crossing while the line is driven across, destroy the three coast-watch relays.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- The sea wraps the map: all arrivals use Reinforce.Zone (land zones).

local SPEAKER = "leader_dir_larkin"
local THRALL = "leader_dir_thrall"
local CALLOWAY = "leader_lb_calloway_ross"

function OnInit()
  state.soft = false
  state.line = false
  state.relays = 0
  state.done = false
  state.spare = false
  state.fusedN = false
  state.fusedS = false

  Objective.Add("soft", "d9.obj.soft", true)
  Objective.Add("line", "d9.obj.line", true)
  Objective.Add("relays", "d9.obj.relays", true)
  Objective.AddHidden("spare", "d9.obj.spare", false)
  -- Objective targets (M11-05): where the HUD points. The soft ground is NOT marked: finding it is the objective.
  Objective.SetTarget("soft", "home")
  Objective.SetTarget("line", "home")
  Objective.SetTarget("relays", "relay_c")
  Objective.SetTarget("spare", "spare")
  Media.MessageKey("d9.start")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.start")
  Camera.Focus("home", 120)

  -- The enemy base stays home; every pressure on the shift comes from the script (unit count by tier, D-061).
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "home_e")
  PlaceRelays()

  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.OnDestroyed("relay_n", RelayDown)
  Trigger.OnDestroyed("relay_c", RelayDown)
  Trigger.OnDestroyed("relay_s", RelayDown)
  Trigger.OnDestroyed("relay_spare", SpareDown)
  Trigger.OnEnter("fused_n", 0, FusedNorth)
  Trigger.OnEnter("fused_s", 0, FusedSouth)
  Trigger.OnEnter("soft", 0, SoftFound)
  Trigger.OnSeen("relay_spare", 0, SpareSeen)
  Trigger.AfterDelay(500, ThrallRadio)
  Trigger.AfterDelay(2400, PatrolNorth)
  Trigger.AfterDelay(4800, PatrolEast)
  -- the visible clock: the coast net passes the alarm to the pads and the relief column leaves
  Mission.Timer("alarm", 10800, CoastAlarm, "d9.timer.alarm")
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

-- The pickets and turrets of the three relays (the masts and generators are in mission.toml). Turrets need the generator's power.
function PlaceRelays()
  Actor.CreateGroup(Troops(Pick({ 1, 1, 2, 3, 4 }), Pick({ 0, 0, 0, 0, 1 }), 0), 1, Map.Center("relay_n"))
  Actor.CreateGroup(Troops(Pick({ 2, 2, 2, 3, 3 }), Pick({ 0, 0, 0, 1, 1 }), 0), 1, Map.Center("relay_c"))
  Actor.CreateGroup(Troops(Pick({ 1, 1, 2, 3, 4 }), Pick({ 0, 0, 0, 0, 1 }), 0), 1, Map.Center("relay_s"))
  local spots = { { x = 38, y = 36 }, { x = 41, y = 36 }, { x = 38, y = 18 }, { x = 38, y = 55 } }
  for i = 1, Pick({ 0, 0, 1, 1, 1 }) do
    Actor.Create("auth_turret", 1, spots[i])
  end
  local n = Pick({ 0, 1, 1, 2, 2 })
  if n > 0 then Actor.CreateGroup(Troops(n, 0, 0), 1, { x = 22, y = 64 }) end
end

function ThrallRadio()
  if state.done then return end
  Dialogue.Say(THRALL, THRALL, "d9.radio.thrall")
end

function ShaftLost()
  if state.done then return end
  state.done = true
  Media.MessageKey("d9.lost")
  Mission.Lose(0)
end

-- Scouting. A citizen standing on a candidate crossing tells the shift what is under it.
function FusedNorth()
  if state.soft or state.fusedN then return end
  state.fusedN = true
  Media.MessageKey("d9.fused")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.fusedn")
end

function FusedSouth()
  if state.soft or state.fusedS then return end
  state.fusedS = true
  Media.MessageKey("d9.fused")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.fuseds")
end

function SoftFound()
  if state.soft or state.done then return end
  state.soft = true
  Objective.Complete("soft")
  Objective.SetTarget("line", "soft")
  Media.MessageKey("d9.soft")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.soft")
  Camera.Focus("soft", 120)
  -- the line is driven across while the shift holds the ground
  Trigger.OnHold("soft", 0, 600, LineAcross)
  Trigger.AfterDelay(300, CaravanCameo)
end

-- A Left Behind caravan on the ridge plays the Directorate broadcast back with the words changed (the Kettle's retuned loudspeaker).
function CaravanCameo()
  if state.done then return end
  Media.MessageKey("d9.caravan")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.caravan1")
  Dialogue.Say(CALLOWAY, CALLOWAY, "d9.radio.caravan2")
end

function LineAcross()
  if state.line or state.done then return end
  state.line = true
  Objective.Complete("line")
  Media.MessageKey("d9.line")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.line")
  -- the first Agitprop Crawler comes up the line
  Actor.Create("dir_agitprop", 0, { x = 26, y = 37 })
  CheckWin()
end

function RelayDown()
  if state.done then return end
  state.relays = state.relays + 1
  Media.MessageKey("d9.relay" .. state.relays)
  if state.relays >= 3 then
    Objective.Complete("relays")
    Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.relays")
    CheckWin()
  end
end

function SpareSeen()
  if Objective.Status("spare") == "active" then
    Objective.Reveal("spare")
    Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.spare")
  end
end

function SpareDown()
  if state.spare then return end
  state.spare = true
  if Objective.Status("spare") == "active" then
    Objective.Reveal("spare")
    Objective.Complete("spare")
  end
  Media.MessageKey("d9.spare")
end

-- A patrol from the north looks for the shift's new ground.
function PatrolNorth()
  if state.done then return end
  Media.MessageKey("d9.patrol")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.patrol")
  Reinforce.Zone(1, Troops(Pick({ 2, 3, 4, 5, 6 }), Pick({ 0, 0, 1, 1, 1 }), 0), "spawn_n", Map.Center("soft"))
end

-- A column out of the east comes for the line (tier 2 and up).
function PatrolEast()
  if state.done then return end
  local types = Troops(Pick({ 0, 0, 1, 3, 4 }), Pick({ 0, 0, 0, 1, 1 }), Pick({ 0, 0, 0, 0, 1 }))
  if #types == 0 then return end   -- tier 1 has no east column
  Media.MessageKey("d9.east")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.east")
  Reinforce.Zone(1, types, "spawn_e", Map.Center("soft"))
end

-- The visible clock: the relays that still stand pass the alarm and the relief column comes for the shaft.
function CoastAlarm()
  if state.done then return end
  Media.MessageKey("d9.alarm")
  Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.alarm")
  Reinforce.Zone(1, Troops(Pick({ 1, 2, 2, 5, 8 }), Pick({ 0, 0, 0, 1, 2 }), Pick({ 0, 0, 0, 0, 1 })), "spawn_e", Map.Center("home"))
  Camera.Focus("relay_c", 120)
end

function CheckWin()
  if not state.done and Mission.AllPrimaryDone() then
    state.done = true
    if Objective.Status("spare") == "active" then Objective.Reveal("spare") end
    Media.MessageKey("d9.win")
    Dialogue.Say(SPEAKER, SPEAKER, "d9.radio.win")
    Mission.Win(0)
  end
end
