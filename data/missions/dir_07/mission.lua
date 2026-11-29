-- Directorate 07: Shaft Seven (schema 2, S49 C-12 wave B, design 22 section 3.2). Hero on the radio: the Voice (Odette Larkin).
-- Dr. Perpetua Lund (Isotope Works) wants the reactor core of the flooded Shaft Seven; Thrall speaks once, on every speaker, halfway through.
-- Defend: hold the shaft head while the winch brings the core up (visible timer), then two moles carry it down the core route to the hatch yard
-- against an Authority column. Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys. Voice lines are text only.

local SPEAKER = "leader_dir_larkin"
local LUND = "leader_dir_lund"
local THRALL = "leader_dir_thrall"

function OnInit()
  state.phase = 1          -- 1: hold the head while the winch turns; 2: haul the core to the hatch yard
  state.done = false
  state.silo = false

  Objective.Add("hold", "d7.obj.hold", true)
  Objective.Add("core", "d7.obj.core", true)
  Objective.AddHidden("silo", "d7.obj.silo", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("hold", "head")
  Objective.SetTarget("core", "head")
  Objective.SetTarget("silo", "camp_silo")
  Media.MessageKey("d7.start")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.start")
  Dialogue.Say(LUND, LUND, "d7.radio.lund")
  Camera.Focus("shaft_seven", 120)

  -- the Authority team stays in the game whatever happens to its camp; every pressure on the shift comes from the script (counts by tier, D-061)
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "auth_camp")
  Actor.CreateGroup(Troops(Pick({ 1, 2, 2, 3, 4 }), 0, 0), 1, { x = 77, y = 21 })

  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.OnDestroyed("head", HeadLost)
  Trigger.OnDestroyed("camp_silo", SiloDown)
  Trigger.OnSeen("camp_silo", 0, SiloSeen)
  Trigger.Every(10, CheckCore)
  Trigger.AfterDelay(500, WinchRadio)
  Trigger.AfterDelay(1800, FirstColumn)
  Trigger.AfterDelay(2400, NorthProbe)
  -- the visible clock: the winch brings the core up at tick 3000, the halfway point of the mission
  Mission.Timer("winch", 3000, CoreSurfaces, "d7.timer.winch")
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

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

function ShaftLost()
  if state.done then return end
  state.done = true
  Media.MessageKey("d7.lost")
  Mission.Lose(0)
end

function HeadLost()
  if state.done or state.phase ~= 1 then return end
  state.done = true
  Objective.Fail("hold")
  Media.MessageKey("d7.headlost")
  Mission.Lose(0)
end

function WinchRadio()
  if state.done then return end
  Dialogue.Say(LUND, LUND, "d7.radio.winch")
end

-- The first column leaves the Authority camp for the shaft head.
function FirstColumn()
  if state.done then return end
  Media.MessageKey("d7.column1")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.column1")
  Reinforce.Zone(1, Troops(Pick({ 2, 3, 5, 7, 10 }), Pick({ 0, 0, 1, 1, 2 }), Pick({ 0, 0, 0, 1, 1 })), "auth_camp", Map.Center("shaft_seven"))
  Camera.Focus("auth_camp", 120)
  Trigger.AfterDelay(700, SecondColumn)
end

function SecondColumn()
  if state.done or state.phase ~= 1 then return end
  local types = Troops(Pick({ 0, 1, 2, 3, 4 }), Pick({ 0, 0, 0, 1, 1 }), 0)
  if #types == 0 then return end   -- tier 1 has one column only
  Media.MessageKey("d7.column2")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.column2")
  Reinforce.Zone(1, types, "auth_camp", Map.Center("shaft_seven"))
end

-- A few riflemen off the north edge look for the shaft head (tier 2 and up).
function NorthProbe()
  if state.done then return end
  local n = Pick({ 0, 2, 3, 4, 5 })
  if n == 0 then return end
  Media.MessageKey("d7.probe")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.probe")
  Reinforce.Edge(1, Troops(n, 0, 0), { x = 62 + Random.Next(9), y = 0 }, Map.Center("shaft_seven"))
end

-- The winch stops: the core is up. Two moles carry it; Thrall speaks on every speaker; the Authority column cuts the road.
function CoreSurfaces()
  if state.done then return end
  state.phase = 2
  Objective.Complete("hold")
  Actor.Create("dir_mole", 0, { x = 43, y = 18 }, "core_a")
  Actor.Create("dir_mole", 0, { x = 46, y = 18 }, "core_b")
  Trigger.OnDestroyed("core_a", CoreLost)
  Trigger.OnDestroyed("core_b", CoreLost)
  Objective.SetTarget("core", "core_exit")
  Media.MessageKey("d7.core")
  Dialogue.Say(LUND, LUND, "d7.radio.core")
  Dialogue.Say(THRALL, THRALL, "d7.radio.thrall")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.route")
  Camera.Focus("shaft_seven", 120)
  Trigger.AfterDelay(500, CutoffTimer)
  Trigger.AfterDelay(1800, ChaseColumn)
end

function CutoffTimer()
  if state.done then return end
  Mission.Timer("cutoff", 900, Cutoff, "d7.timer.cutoff")
end

-- The road is cut from the east edge, across the core route.
function Cutoff()
  if state.done then return end
  Media.MessageKey("d7.cutoff")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.cutoff")
  local types = Troops(Pick({ 2, 3, 5, 7, 9 }), Pick({ 0, 0, 1, 1, 2 }), Pick({ 0, 1, 1, 2, 3 }))
  Reinforce.Edge(1, types, { x = 95, y = 44 + Random.Next(7) }, Map.Center("core_route"))
  Camera.Focus("core_route", 120)
end

-- What is left of the camp follows the shift down the road (tier 2 and up).
function ChaseColumn()
  if state.done then return end
  local types = Troops(Pick({ 0, 2, 3, 4, 6 }), Pick({ 0, 0, 1, 1, 2 }), 0)
  if #types == 0 then return end
  Media.MessageKey("d7.chase")
  Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.chase")
  Reinforce.Zone(1, types, "auth_camp", Map.Center("core_route"))
end

function CoreLost()
  if state.done then return end
  state.done = true
  Objective.Fail("core")
  Media.MessageKey("d7.corelost")
  Mission.Lose(0)
end

-- The core is home when both moles stand in the hatch yard.
function CheckCore()
  if state.done or state.phase ~= 2 then return end
  local a = Actor.Cell("core_a")
  local b = Actor.Cell("core_b")
  if a == nil or b == nil then return end
  if InZone(a, "core_exit") and InZone(b, "core_exit") then
    state.done = true
    Objective.Complete("core")
    if Objective.Status("silo") == "active" then Objective.Reveal("silo") end
    Media.MessageKey("d7.win")
    Dialogue.Say(LUND, LUND, "d7.radio.win")
    Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.winv")
    Camera.Focus("core_exit", 120)
    Mission.Win(0)
  end
end

function SiloSeen()
  if Objective.Status("silo") == "active" then
    Objective.Reveal("silo")
    Dialogue.Say(SPEAKER, SPEAKER, "d7.radio.silo")
  end
end

function SiloDown()
  if state.silo then return end
  state.silo = true
  if Objective.Status("silo") == "active" then
    Objective.Reveal("silo")
    Objective.Complete("silo")
  end
  Media.MessageKey("d7.silo")
end
