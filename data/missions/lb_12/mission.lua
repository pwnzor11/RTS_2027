-- Left Behind 12: The Second Drift (schema 2, S49 C-12, design 22 section 3.3). Hero on the radio: Jessup Calloway-Ross, war-captain.
-- The Speaker, Marrow Tindall, speaks once; Air Marshal Perpetua Kell (leader_exp_kell) cameos on the fleet net.
-- Build-and-destroy: 1. seed the Second Drift's storm over the fleet's anchorage (Trigger.OnSuperweaponFired, S45 C-05), 2. raid the fleet's eyes
-- (the Plotting Room and the two Sonar Pickets) and so blind it before the counter-landing. Hidden bonus: all three eyes down while the dark holds.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count and AI tier; S67 (D-427) also tiers the fleet's cash and purse (tiers 1-3 only).

local SPEAKER = "leader_lb_calloway_ross"
local TINDALL = "leader_lb_tindall"
local KELL = "leader_exp_kell"
local FLEET_DEADLINE = 16000   -- ticks until the second relief wave reaches the coast with its eyes open
local DARK_WINDOW = 2400       -- ticks after a good shot during which the raid still counts as "under cover"
local PATROL_AT = 9000         -- ticks until the fleet sends a patrol at the camp (tiers 3-4); tier 5 sends it at 5500

function OnInit()
  state.shot = false
  state.wasted = 0
  state.dark = false
  state.eyes = false
  state.patrol = false
  state.patrolTags = {}
  state.done = false
  state.rigGone = 0

  Objective.Add("seed", "l12.obj.seed", true)
  Objective.Add("eyes", "l12.obj.eyes", true)
  Objective.AddHidden("dark", "l12.obj.dark", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("seed", "anchorage")
  Objective.SetTarget("eyes", "plot")
  Objective.SetTarget("dark", "plot")
  Media.MessageKey("l12.start")
  Media.MessageKey("l12.supply")   -- S67 W3 (#54): the start force is already past the supply cap (Mother Rig only): say how to make room
  Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.start")
  Dialogue.Say(TINDALL, TINDALL, "l12.radio.tindall")

  -- The built-in AI holds the anchorage at the chosen tier; the script adds the scramble after the shot and the patrol.
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "beach")
  -- S67 (D-427): the fleet's starting cash follows the tier (800 is the tier 4 design value): 0, 0, 200, 800, 1200.
  Player.AddCash(1, Pick({ -800, -800, -600, 0, 400 }))
  Trigger.Every(100, FleetPurse)
  ReinforceBeach()

  Actor.CreateGroup(StartForce(), 0, { x = 46, y = 24 }, { formation = "box" })
  Actor.CreateGroup(StartInfantry(), 0, { x = 52, y = 24 }, { formation = "box" })
  Camera.Focus("camp", 160)

  Mission.Timer("fleet", FLEET_DEADLINE, FleetArrives, "l12.timer.fleet")
  Trigger.AfterDelay(1800, HintRadio)
  Trigger.AfterDelay(Pick({ PATROL_AT, PATROL_AT, PATROL_AT, PATROL_AT, 5500 }), Patrol)
  Trigger.Every(20, CheckMission)
  Trigger.OnSuperweaponFired(0, DriftFired)
  Trigger.OnDestroyed("drift", DriftDown)
  Trigger.OnDestroyed("plot", EyeDown)
  Trigger.OnDestroyed("pick1", EyeDown)
  Trigger.OnDestroyed("pick2", EyeDown)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function StartForce()
  return { "lb_rolling_fort", "lb_rolling_fort", "lb_harpoon_wagon", "lb_harpoon_wagon", "lb_harpoon_wagon", "lb_organ", "lb_organ",
           "lb_buggy", "lb_buggy", "lb_tinker", "lb_veilwalker", "lb_veilwalker" }
end

function StartInfantry()
  return { "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_drifter_brute", "lb_drifter_brute", "lb_drifter_brute", "lb_drifter_brute",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner" }
end

function Marines(n, scouts)
  local types = {}
  for i = 1, n do types[#types + 1] = "exp_marine" end
  for i = 1, scouts do types[#types + 1] = "exp_pathfinder" end
  return types
end

-- Extra marines at the anchorage by tier: 0,1,3,10,15 (S67 D-427 eased tiers 2-3).
function ReinforceBeach()
  local n = Pick({ 0, 1, 3, 10, 15 })
  if n > 0 then Actor.CreateGroup(Marines(n, 0), 1, { x = 47, y = 76 }, { formation = "line" }) end
end

-- S67 (D-427): at tiers 1-3 the fleet's yard cannot bank more than a small purse, so its army at the anchorage stays small (tier 4-5: no limit).
function FleetPurse()
  local cap = Pick({ 0, 0, 0, 100000, 100000 })
  local cash = Player.Cash(1)
  if cash > cap then Player.AddCash(1, cap - cash) end
end

function HintRadio()
  if not state.shot then Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.hint") end
end

-- True if the cell lies inside the named zone rectangle.
function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

-- Every accepted shot of the player's Second Drift lands here. A shot over the anchorage seeds the storm; any other is wasted (it recharges).
function DriftFired(player, building, cell)
  if state.done then return end
  if InZone(cell, "anchor") then
    if state.shot then return end
    state.shot = true
    Objective.Complete("seed")
    Media.MessageKey("l12.shot")
    Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.shot")
    Dialogue.Say(KELL, KELL, "l12.radio.kell")
    Camera.Focus("anchor", 120)
    Trigger.AfterDelay(DARK_WINDOW, DarkOver)
    -- The fleet scrambles a reserve to the anchorage out on the plain (counts follow the tier).
    local n = Pick({ 0, 1, 3, 8, 12 })
    if n > 0 then
      Reinforce.Zone(1, Marines(n, Pick({ 0, 0, 0, 1, 2 })), "landing", Map.Center("anchor"))
      Media.MessageKey("l12.scramble")
    end
  else
    state.wasted = state.wasted + 1
    Media.MessageKey("l12.wasted")
    Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.wasted")
  end
end

function DarkOver()
  state.darkOver = true
end

function DriftDown()
  if state.done or state.shot then return end
  LoseMission("l12.lost.drift", "seed")
end

function EyeDown()
  if state.done then return end
  Media.MessageKey("l12.eye.down")
  if not Actor.Alive("plot") and not Actor.Alive("pick1") and not Actor.Alive("pick2") and not state.eyes then
    state.eyes = true
    Objective.Complete("eyes")
    Media.MessageKey("l12.eyes.down")
    Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.eyes")
    if state.shot and not state.darkOver and not state.dark then
      state.dark = true
      Objective.Reveal("dark")
      Objective.Complete("dark")
      Player.AddCash(0, 600)
      Media.MessageKey("l12.dark")
      Dialogue.Say(TINDALL, TINDALL, "l12.radio.dark")
    end
  end
end

-- Tiers 3-5: a fleet patrol comes ashore at the landing and walks at the camp while the column is away.
function Patrol()
  if state.done then return end
  local n = Pick({ 0, 0, 3, 7, 11 })
  if n <= 0 then return end
  state.patrol = true
  state.patrolTags = Reinforce.Zone(1, Marines(n, Pick({ 0, 0, 0, 1, 2 })), "landing", Map.Center("camp"))
  Media.MessageKey("l12.patrol")
  Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.patrol")
end

function FleetArrives()
  if state.done or state.eyes then return end
  state.done = true
  Objective.Fail("eyes")
  Media.MessageKey("l12.lost.fleet")
  Mission.Lose(0)
end

function CheckMission()
  if state.done then return end
  if Actor.Count(0, "lb_mother_rig") + Actor.CountPacked(0, "lb_mother_rig") == 0 then
    state.rigGone = state.rigGone + 1
    if state.rigGone >= 2 then return LoseMission("l12.lost.rig", "seed") end
  else
    state.rigGone = 0
  end
  if Mission.AllPrimaryDone() then WinMission() end
end

function LoseMission(key, objective)
  state.done = true
  if Objective.Status(objective) == "active" then Objective.Fail(objective) else Objective.Fail("eyes") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WinMission()
  state.done = true
  Media.MessageKey("l12.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l12.radio.win")
  Camera.Focus("anchor", 120)
  Mission.Win(0)
end
