-- Left Behind 07: A Name for the Brigadier (schema 2, S49 C-12 wave A, design 22 section 3.3). Hero on the radio: Jessup Calloway-Ross, war-captain;
-- the Speaker, Marrow Tindall, asks that the envoy carrier be let go; Brigadier Wrenfield (leader_auth_wrenfield, "she") speaks once over the carrier's loud-hailer.
-- No base: the war band is all there is. Ambush the Authority column's fuel trucks (scrapers stand in for the bowsers) before they reach the west line.
-- Hidden bonus: the white-flag envoy carrier (its own neutral player, never auto-targeted) leaves the map alive. The brother is never named.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local TINDALL = "leader_lb_tindall"
local WRENFIELD = "leader_auth_wrenfield"
local COLUMN_DELAY = 300      -- ticks until the column rolls in at the east gate
local TRUCK_LAG = 450         -- ticks between the escort and the trucks at the gate
local REAR_DELAY = 900       -- ticks after the escort appears until the rear guard follows
local LINE_ETA = 1950         -- ticks from the escort until the trucks are through the west line if nobody stops them (the visible clock)
local SEND_OFF = 1500         -- ticks the envoy gets to drive out after the last truck burns

function OnInit()
  state.trucks = {}
  state.escort = {}
  state.fuelDone = false
  state.envoyOut = false
  state.envoyLost = false
  state.done = false
  state.seen = false

  Objective.Add("fuel", "l7.obj.fuel", true)
  Objective.AddHidden("envoy", "l7.obj.envoy", false)
  Objective.SetTarget("fuel", "ambush")
  Objective.SetTarget("envoy", "line")
  Media.MessageKey("l7.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.start")
  Dialogue.Say(TINDALL, TINDALL, "l7.radio.tindall")

  Actor.CreateGroup(StartForce(), 0, { x = 28, y = 18 }, { formation = "box" })
  Camera.Focus("ambush", 160)

  -- the Authority road service never has a base: keep it alive so the sim does not end the mission when its column is gone
  Player.KeepAlive(1, true)
  -- no base: the sim will not end the mission when the war band dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, WarBandLost)

  Trigger.AfterDelay(COLUMN_DELAY, EscortArrives)
  Trigger.AfterDelay(2400, HintRadio)
  Trigger.Every(20, CheckMission)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The war band that comes with the war-captain's word: no rig, no yard, nothing to build. Two harpoon wagons for the trucks' armour.
function StartForce()
  return { "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner", "lb_hook_runner",
           "lb_buggy", "lb_buggy", "lb_buggy", "lb_buggy", "lb_harpoon_wagon", "lb_harpoon_wagon", "lb_tinker" }
end

function Repeat(types, id, n)
  for i = 1, n do types[#types + 1] = id end
end

function TruckTypes()
  local types = {}
  Repeat(types, "auth_scraper", Pick({ 2, 3, 4, 4, 5 }))
  return types
end

function EscortTypes()
  local types = {}
  Repeat(types, "auth_jeep", Pick({ 1, 1, 1, 2, 2 }))
  Repeat(types, "auth_rifleman", Pick({ 2, 3, 4, 5, 6 }))
  Repeat(types, "auth_marksman", Pick({ 0, 0, 0, 1, 1 }))
  Repeat(types, "auth_rocketeer", Pick({ 0, 0, 0, 0, 0 }))
  Repeat(types, "auth_tank", Pick({ 0, 0, 0, 0, 0 }))
  return types
end

function RearTypes()
  local types = {}
  Repeat(types, "auth_jeep", Pick({ 0, 0, 1, 1, 1 }))
  Repeat(types, "auth_rifleman", Pick({ 0, 2, 3, 3, 4 }))
  return types
end

-- The escort rolls in first and holds the road; the trucks follow with the carrier at their head (Reinforce.Edge returns tags in list order).
function EscortArrives()
  if state.done then return end
  local line = Map.Center("line")
  state.escort = Reinforce.Edge(1, EscortTypes(), { x = 63, y = 27 }, line)
  Mission.Timer("line", LINE_ETA, ColumnThrough, "l7.timer.line")
  Media.MessageKey("l7.column")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.column")
  Camera.Focus("gate", 120)
  Trigger.AfterDelay(TRUCK_LAG, TrucksArrive)
  Trigger.AfterDelay(REAR_DELAY, RearGuard)
end

function TrucksArrive()
  if state.done then return end
  local line = Map.Center("line")
  state.trucks = Reinforce.Edge(1, TruckTypes(), { x = 63, y = 27 }, line)
  -- the white-flag carrier drives with the trucks for the line
  Actor.Create("auth_carrier", 2, { x = 61, y = 27 }, "envoy")
  Actor.Order("envoy", "move", line)
  Trigger.OnEnter("line", 2, EnvoyOut)
  Trigger.OnDestroyed("envoy", EnvoyDestroyed)
  Media.MessageKey("l7.trucks")
  Dialogue.Say(WRENFIELD, WRENFIELD, "l7.radio.wren")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.trucks")
end

function RearGuard()
  if state.done or state.fuelDone then return end
  local types = RearTypes()
  if #types == 0 then return end   -- tier 1 has no rear guard
  Media.MessageKey("l7.rear")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.rear")
  Reinforce.Edge(1, types, { x = 63, y = 26 + Random.Next(3) }, Map.Center("line"))
end

function HintRadio()
  if state.done or state.fuelDone then return end
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.hint")
end

function TrucksAlive()
  local n = 0
  for i, tag in ipairs(state.trucks) do
    if Actor.Alive(tag) then n = n + 1 end
  end
  return n
end

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

function CheckMission()
  if state.done or #state.trucks == 0 then return end
  for i, tag in ipairs(state.trucks) do
    local c = Actor.Cell(tag)
    if c ~= nil and InZone(c, "line") then return LoseMission("l7.lost.through") end
  end
  if not state.fuelDone and TrucksAlive() == 0 then FuelDone() end
end

function FuelDone()
  state.fuelDone = true
  Objective.Complete("fuel")
  Mission.TimerCancel("line")
  Media.MessageKey("l7.fuel.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.fuel")
  if state.envoyOut or state.envoyLost then
    Finish()
  else
    Dialogue.Say(TINDALL, TINDALL, "l7.radio.letgo")
    Trigger.AfterDelay(SEND_OFF, Finish)
  end
end

function EnvoyOut()
  if state.envoyOut or state.envoyLost then return end
  state.envoyOut = true
  Objective.Reveal("envoy")
  Objective.Complete("envoy")
  Media.MessageKey("l7.envoy.out")
  Dialogue.Say(TINDALL, TINDALL, "l7.radio.envoyout")
  if state.fuelDone then Finish() end
end

function EnvoyDestroyed()
  if state.envoyOut or state.envoyLost then return end
  state.envoyLost = true
  Objective.Reveal("envoy")
  Objective.Fail("envoy")
  Media.MessageKey("l7.envoy.lost")
  Dialogue.Say(TINDALL, TINDALL, "l7.radio.envoylost")
  if state.fuelDone then Finish() end
end

function Finish()
  if state.done then return end
  state.done = true
  Media.MessageKey("l7.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l7.radio.win")
  Camera.Focus("ambush", 120)
  Mission.Win(0)
end

function ColumnThrough()
  if state.done or state.fuelDone then return end
  LoseMission("l7.lost.through")
end

function WarBandLost()
  if state.done then return end
  LoseMission("l7.lost.band")
end

function LoseMission(key)
  state.done = true
  Objective.Fail("fuel")
  Media.MessageKey(key)
  Mission.Lose(0)
end
