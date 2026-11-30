-- Directorate 11b: Tanker Run (schema 2, S53 C-03 alternative B of the dir_11 slot, design 22 section 3.2). Commissar Thrall gives the order; Dr. Perpetua Lund asks on the radio what the fuel is for.
-- Shape: raid. The dredge works is left to work. Three convoys of loaded tankers leave the beachhead's tank farms and sail east along the south shore; the shift raises a force on the
-- shore west of the beachhead and sinks at least two thirds of them before they reach the east exit (zone far_sea). Pressure is escorts, garrison and the AI tier by unit count only (D-061).
-- PENDING Q-C03-1: "destroy or capture" - a tanker (exp_supply_tender) cannot be boarded by any Directorate unit, so only sinking is offered.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.

local THRALL = "leader_dir_thrall"
local LUND = "leader_dir_lund"
local LANE_WEST = { x = 8, y = 95 }      -- the sea edge the convoys come from
local WAYPOINTS = { { x = 24, y = 91 }, { x = 44, y = 91 }, { x = 66, y = 91 }, { x = 87, y = 92 } }   -- the lane along the shore, the last is the east exit
local FIRST_CONVOY = 2400
local CONVOY_GAP = 3600
local EXIT_X = 82                        -- a tanker east of this column has got away (zone far_sea)

function OnInit()
  state.done = false
  state.tags = {}          -- tanker tag -> "sailing" | "sunk" | "away"
  state.order = {}         -- tanker tags in launch order
  state.shiplist = {}      -- the same tags in launch order (iteration is by index)
  state.ships = {}         -- every ship of the convoys (tankers and escorts) -> the waypoint it is sailing to
  state.sunk = 0
  state.away = 0
  state.convoys = 0
  state.farms = false
  state.total = 3 * Pick({ 3, 3, 3, 4, 4 })
  state.quota = Pick({ 6, 6, 6, 8, 8 })   -- two thirds of the tankers

  Objective.Add("sink", "d11b.obj.sink", true)
  Objective.AddHidden("farms", "d11b.obj.farms", false)
  Objective.SetTarget("sink", "west_shore")
  Objective.SetTarget("farms", "tank1")
  Media.MessageKey("d11b.start")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.start")
  Camera.Focus("west_shore", 120)

  -- the beachhead's own AI plays at the chosen tier and stays home; the convoys come from the script (unit count by tier, D-061)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "beachhead")
  Player.KeepAlive(1, true)   -- only this script ends the mission
  PlaceGarrison()

  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.Every(20, Poll)
  Trigger.AfterDelay(900, LundRadio)
  Trigger.AfterDelay(FIRST_CONVOY, ConvoyOne)
  Trigger.AfterDelay(FIRST_CONVOY + CONVOY_GAP, ConvoyTwo)
  Trigger.AfterDelay(FIRST_CONVOY + 2 * CONVOY_GAP, ConvoyThree)
  -- the visible clock: the first convoy leaves the tank farms
  Mission.Timer("convoy", FIRST_CONVOY, ConvoyTimer, "d11b.timer.convoy")
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Marines(n)
  local types = {}
  for i = 1, n do types[#types + 1] = "exp_marine" end
  return types
end

-- The garrison of the beachhead (the buildings are in mission.toml): marines and hoverlanders, a few pillboxes on the shore line.
function PlaceGarrison()
  local types = Marines(Pick({ 3, 5, 6, 8, 11 }))
  if Mission.Difficulty() >= 3 then types[#types + 1] = "exp_hoverlander" end
  if Mission.Difficulty() >= 5 then types[#types + 1] = "exp_hoverlander" end
  Actor.CreateGroup(types, 1, { x = 47, y = 83 })
  local pills = { { x = 44, y = 87 }, { x = 51, y = 88 }, { x = 57, y = 88 } }
  for i = 1, Pick({ 0, 0, 1, 2, 3 }) do
    Actor.Create("exp_pillbox", 1, pills[i])
  end
end

function LundRadio()
  if state.done then return end
  Dialogue.Say(LUND, LUND, "d11b.radio.lund")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.thrall2")
end

function ShaftLost()
  if state.done then return end
  state.done = true
  Media.MessageKey("d11b.lost")
  Objective.Fail("sink")
  Mission.Lose(0)
end

-- A convoy: tankers in from the west sea edge (tracked by tag), destroyers with them from tier 3.
function Convoy(n)
  state.convoys = state.convoys + 1
  local types = {}
  for i = 1, Pick({ 3, 3, 3, 4, 4 }) do types[#types + 1] = "exp_supply_tender" end
  local tags = Reinforce.Naval(1, types, LANE_WEST, WAYPOINTS[1])
  for i, tag in pairs(tags) do
    state.tags[tag] = "sailing"
    state.order[#state.order + 1] = tag
    state.ships[tag] = 1
    state.shiplist[#state.shiplist + 1] = tag
  end
  local escorts = {}
  local extra = 0
  if n == 3 then extra = Pick({ 0, 0, 0, 1, 2 }) end
  for i = 1, Pick({ 0, 0, 1, 1, 3 }) + extra do escorts[#escorts + 1] = "exp_destroyer" end
  if #escorts > 0 then
    for i, tag in pairs(Reinforce.Naval(1, escorts, LANE_WEST, WAYPOINTS[1])) do
      state.ships[tag] = 1
      state.shiplist[#state.shiplist + 1] = tag
    end
  end
  Camera.Focus("lane_west", 100)
end

function ConvoyTimer()
  -- the clock is only a label: the convoy itself leaves through ConvoyOne at the same tick
end

function ConvoyOne()
  if state.done then return end
  Media.MessageKey("d11b.convoy")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.convoy1")
  Convoy(1)
end

function ConvoyTwo()
  if state.done then return end
  Media.MessageKey("d11b.convoy")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.convoy2")
  Convoy(2)
end

function ConvoyThree()
  if state.done then return end
  Media.MessageKey("d11b.convoy")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.convoy3")
  Convoy(3)
end

-- Every ship follows the lane: at each waypoint it is sent on to the next (the lane keeps the convoys within reach of the west shore).
function SailOn()
  for i, tag in ipairs(state.shiplist) do
    local leg = state.ships[tag]
    if Actor.Alive(tag) and leg < #WAYPOINTS then
      local c = Actor.Cell(tag)
      local w = WAYPOINTS[leg]
      if math.abs(c.x - w.x) + math.abs(c.y - w.y) <= 4 then
        state.ships[tag] = leg + 1
        Actor.Order(tag, "move", WAYPOINTS[leg + 1])
      end
    end
  end
end

-- One poll: sort every tanker into sunk or away, then the objective checks and the end checks.
function Poll()
  if state.done then return end
  SailOn()
  for i, tag in ipairs(state.order) do
    if state.tags[tag] == "sailing" then
      if not Actor.Alive(tag) then
        state.tags[tag] = "sunk"
        state.sunk = state.sunk + 1
        Media.MessageKey("d11b.sunk")
      elseif Actor.Cell(tag).x >= EXIT_X then
        state.tags[tag] = "away"
        state.away = state.away + 1
        Media.MessageKey("d11b.away")
      end
    end
  end
  if not state.farms and not Actor.Alive("tank1") and not Actor.Alive("tank2") then
    state.farms = true
    Objective.Reveal("farms")
    Objective.Complete("farms")
    Media.MessageKey("d11b.farms")
  end
  if state.sunk >= state.quota then
    Win()
  elseif state.total - state.away < state.quota then
    Lose("d11b.lost.away")
  end
end

function Win()
  state.done = true
  Objective.Complete("sink")
  Mission.TimerCancel("convoy")
  if Objective.Status("farms") == "active" then Objective.Reveal("farms") end
  Media.MessageKey("d11b.win")
  Dialogue.Say(THRALL, THRALL, "d11b.radio.win")
  Mission.Win(0)
end

function Lose(key)
  state.done = true
  Objective.Fail("sink")
  Media.MessageKey(key)
  Dialogue.Say(THRALL, THRALL, "d11b.radio.lost")
  Mission.Lose(0)
end
