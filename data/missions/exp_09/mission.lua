-- Expedition 09: Kell's Flight (schema 2, S49 C-12 wave A, design 22 section 3.4). Voice on the radio: Air Marshal Kell (leader_exp_kell);
-- Commissioner Strand (leader_exp_strand) sends one telex line (the flight has no orders). The people in the pocket were on no manifest: hinted only, never stated.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: three Skyhooks, four Gunships and two Jets fly east from the forward strip to a dune pocket, lift the stranded group aboard and bring twelve of the fourteen home
-- before the weather window closes, while Left Behind bands, an Authority patrol and Authority fighters close in on the pocket (unit counts only, D-061).

local KELL = "leader_exp_kell"
local STRAND = "leader_exp_strand"
local TOTAL = 14   -- the stranded group
local NEED = 12    -- how many must be back on the strip

function OnInit()
  state.over = false
  state.reached = false
  state.camp = false
  state.survivors = {}

  Objective.Add("reach", "e9.obj.reach", true)
  Objective.Add("lift", "e9.obj.lift", true)
  Objective.AddHidden("camp", "e9.obj.camp", false)
  Objective.SetTarget("reach", "pocket")
  Objective.SetTarget("lift", "strip")
  Objective.SetTarget("camp", "camp")

  Media.MessageKey("e9.start")
  Dialogue.Say(KELL, KELL, "e9.radio.start")
  Camera.Focus("strip", 120)

  -- both enemy teams stay in the game after their last unit (Player.KeepAlive, S47), so only this script ends the mission
  Player.KeepAlive(1, true)
  Player.KeepAlive(2, true)

  -- the stranded group: fourteen pioneers in the pocket, unarmed (tags surv1..surv14)
  local types = {}
  for i = 1, TOTAL do types[#types + 1] = "exp_pioneer" end
  state.survivors = Actor.CreateGroup(types, 0, Map.Center("pocket"), { formation = "box", tagPrefix = "surv" })

  Mission.Timer("window", 5400, WindowClosed, "e9.timer.window")
  Trigger.OnEnter("camp", 0, CampFound)
  -- the flight is all there is to carry them: the script ends the mission when it is gone
  Trigger.OnAllDestroyed(0, FlightLost)
  Trigger.AfterDelay(240, Recall)
  Trigger.AfterDelay(450, BandOne)
  Trigger.AfterDelay(1500, PatrolOne)
  Trigger.AfterDelay(1800, Fighters)
  Trigger.AfterDelay(2700, BandTwo)
  Trigger.AfterDelay(3600, PatrolTwo)
  Trigger.Every(10, Poll)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Band(scavengers, runners, wagons)
  local types = {}
  for i = 1, scavengers do types[#types + 1] = "lb_scavenger" end
  for i = 1, runners do types[#types + 1] = "lb_hook_runner" end
  for i = 1, wagons do types[#types + 1] = "lb_harpoon_wagon" end
  return types
end

function Patrol(riflemen, jeeps, rocketeers)
  local types = {}
  for i = 1, riflemen do types[#types + 1] = "auth_rifleman" end
  for i = 1, jeeps do types[#types + 1] = "auth_jeep" end
  for i = 1, rocketeers do types[#types + 1] = "auth_rocketeer" end
  return types
end

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

function Recall()
  if state.over then return end
  Media.MessageKey("e9.recall")
  Dialogue.Say(STRAND, STRAND, "e9.radio.strand")
  Dialogue.Say(KELL, KELL, "e9.radio.kell")
end

function PocketReached()
  if state.over or state.reached then return end
  state.reached = true
  Objective.Complete("reach")
  Media.MessageKey("e9.reached")
  Dialogue.Say(KELL, KELL, "e9.radio.reached")
  Camera.Focus("pocket", 100)
end

function CampFound()
  if state.over or state.camp then return end
  state.camp = true
  Objective.Reveal("camp")
  Objective.Complete("camp")
  Media.MessageKey("e9.camp")
  Dialogue.Say(KELL, KELL, "e9.radio.camp")
end

function BandOne()
  if state.over then return end
  Media.MessageKey("e9.band")
  Dialogue.Say(KELL, KELL, "e9.radio.band")
  Camera.Focus("east_dunes", 100)
  Reinforce.Zone(1, Band(Pick({ 2, 3, 4, 6, 7 }), Pick({ 0, 1, 2, 3, 3 }), 0), "east_dunes", Map.Center("pocket"))
end

function PatrolOne()
  if state.over then return end
  Media.MessageKey("e9.patrol")
  Dialogue.Say(KELL, KELL, "e9.radio.patrol")
  Camera.Focus("north_dunes", 100)
  Reinforce.Zone(2, Patrol(Pick({ 2, 3, 4, 6, 8 }), Pick({ 0, 1, 1, 2, 3 }), 0), "north_dunes", Map.Center("pocket"))
end

-- Authority fighters out of the east: from tier 2 up (unit count only). s68: the Interceptor is five times as fast (D-432), so the warning comes 45 s before
-- the fighters do: they reach the pocket when they did before, and the jets have time to meet them.
local FIGHTERS = { 0, 1, 1, 2, 2 }

function Fighters()
  if state.over or Pick(FIGHTERS) == 0 then return end
  Media.MessageKey("e9.fighters")
  Dialogue.Say(KELL, KELL, "e9.radio.fighters")
  Trigger.AfterDelay(900, FightersArrive)
end

function FightersArrive()
  if state.over then return end
  local types = {}
  for i = 1, Pick(FIGHTERS) do types[i] = "auth_interceptor" end
  Reinforce.Edge(2, types, { x = 95, y = 56 }, Map.Center("pocket"))
end

function BandTwo()
  if state.over then return end
  Media.MessageKey("e9.band2")
  Dialogue.Say(KELL, KELL, "e9.radio.band2")
  Reinforce.Zone(1, Band(Pick({ 2, 3, 4, 6, 8 }), Pick({ 0, 0, 1, 2, 3 }), Pick({ 0, 0, 1, 1, 2 })), "east_dunes", Map.Center("pocket"))
end

function PatrolTwo()
  if state.over then return end
  Media.MessageKey("e9.patrol2")
  Dialogue.Say(KELL, KELL, "e9.radio.patrol2")
  Reinforce.Zone(2, Patrol(Pick({ 2, 3, 4, 6, 9 }), 0, Pick({ 0, 0, 1, 2, 3 })), "north_dunes", Map.Center("pocket"))
end

-- A Skyhook (tags hook1..hook3) over the pocket reaches it. The stranded pioneers stand there from tick 0, so they never count (PT-25).
function HookInPocket()
  for i = 1, 3 do
    local c = Actor.Cell("hook" .. i)
    if c ~= nil and InZone(c, "pocket") then return true end
  end
  return false
end

-- One poll covers the win and the lose checks. A rider's cell is its transport's cell (Actor.Cell reads the synced position), so a lifted survivor over the strip counts.
function Poll()
  if state.over then return end
  if not state.reached and HookInPocket() then PocketReached() end
  local alive = 0
  local home = 0
  for i = 1, #state.survivors do
    local tag = state.survivors[i]
    if Actor.Alive(tag) then
      alive = alive + 1
      local c = Actor.Cell(tag)
      if c ~= nil and InZone(c, "strip") then home = home + 1 end
    end
  end
  if home >= NEED then
    state.over = true
    Objective.Complete("lift")
    Mission.TimerCancel("window")
    Media.MessageKey("e9.win")
    Dialogue.Say(KELL, KELL, "e9.radio.win")
    Camera.Focus("strip", 120)
    Mission.Win(0)
    return
  end
  if alive < NEED then
    Fail("e9.lost.group")
    return
  end
  if Actor.Count(0, "exp_skyhook") == 0 then
    Fail("e9.lost.hooks")
  end
end

function Fail(key)
  state.over = true
  Mission.TimerCancel("window")
  Objective.Fail("lift")
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WindowClosed()
  if state.over then return end
  Fail("e9.lost.window")
end

function FlightLost()
  if state.over then return end
  Fail("e9.lost.flight")
end
