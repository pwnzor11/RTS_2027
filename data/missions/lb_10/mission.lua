-- Left Behind 10: The Platform (schema 2, S49 C-12, design 22 section 3.3). Play position 9 (act 3), Tern Point. Defend on two fronts against the Directorate.
-- Hero on the radio: Jessup Calloway-Ross, war-captain. Old Ottoline Vane speaks for the first time and says nothing about what she saw.
-- The Directorate wants the dead locomotives' cores and bores up from two directions: a bore surfaces in the north (the railhead) and one in the
-- west (the beach road). Each surfaced bore is a hatch that pours soldiers until it is broken. Hold the platform until the cores are cut loose.
-- Hidden bonus: the platform ledger (a unit holds the signal hut at the north end of the platform).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local VANE = "leader_lb_vane"
local NORTH_WARN = 1500      -- ticks until the ground shakes in the north
local NORTH_BORE = 2400      -- ticks until the north bore surfaces
local WEST_WARN = 3300       -- ticks until the ground shakes in the west
local WEST_BORE = 4200       -- ticks until the west bore surfaces
local HOLD = 10800           -- ticks until the cores are cut loose (the visible clock)

function OnInit()
  state.northUp = false
  state.westUp = false
  state.northDown = false
  state.westDown = false
  state.northWaves = 0
  state.westWaves = 0
  state.held = false
  state.ledger = false
  state.done = false
  state.rigGone = 0

  Objective.Add("hold", "l10.obj.hold", true)
  Objective.Add("north", "l10.obj.north", true)
  Objective.Add("west", "l10.obj.west", true)
  Objective.AddHidden("ledger", "l10.obj.ledger", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("hold", "platform")
  Objective.SetTarget("north", "bore_n")
  Objective.SetTarget("west", "bore_w")
  Objective.SetTarget("ledger", "ledger")
  Media.MessageKey("l10.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.start")
  Dialogue.Say(VANE, VANE, "l10.radio.vane")

  Player.KeepAlive(1, true)
  Actor.CreateGroup(StartForce(), 0, { x = 55, y = 49 }, { formation = "box" })
  Camera.Focus("platform", 160)

  Mission.Timer("cores", HOLD, CoresFree, "l10.timer.cores")
  Trigger.AfterDelay(NORTH_WARN, NorthWarn)
  Trigger.AfterDelay(NORTH_BORE, NorthSurfaces)
  Trigger.AfterDelay(WEST_WARN, WestWarn)
  Trigger.AfterDelay(WEST_BORE, WestSurfaces)
  Trigger.AfterDelay(2000, HintRadio)
  Trigger.Every(20, CheckMission)
  Trigger.OnHold("ledger", 0, 150, LedgerFound)
end

-- The first Rolling Forts, a harpoon line and the camp guard. More can be built (cash is fixed by the mission, not the tier).
function StartForce()
  return { "lb_rolling_fort", "lb_rolling_fort", "lb_harpoon_wagon", "lb_harpoon_wagon", "lb_drifter_brute", "lb_drifter_brute",
           "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner", "lb_tinker", "lb_buggy", "lb_buggy" }
end

-- Ticks between waves from one bore, by tier.
function WaveGap()
  local gaps = { 1900, 1600, 1350, 1150, 950 }
  return gaps[Mission.Difficulty()]
end

-- One wave from one bore. `n` is that bore's wave number (1, 2, ...). Conscripts, then ash-throwers, sappers, delvers and rocket trucks as the waves go on.
-- Conscripts 4,6,8,10,12 (+1 from wave 4, +1 from wave 7); ash-throwers 0,2,3,4,5; sappers from wave 3 at 0,1,2,2,3; delvers from wave 3 at tier 3 and up
-- (1,1,2 at tiers 3,4,5); rocket trucks from wave 4 at tier 4 and up (one at tiers 4 and 5).
function WaveTypes(n)
  local tier = Mission.Difficulty()
  local conscripts = ({ 4, 6, 8, 10, 12 })[tier]
  if n >= 4 then conscripts = conscripts + 1 end
  if n >= 7 then conscripts = conscripts + 1 end
  local ash = ({ 0, 2, 3, 4, 5 })[tier]
  local sappers = ({ 0, 1, 2, 2, 3 })[tier]
  local delvers = ({ 0, 0, 1, 1, 2 })[tier]
  local trucks = ({ 0, 0, 0, 1, 1 })[tier]
  local types = {}
  for i = 1, conscripts do types[#types + 1] = "dir_conscript" end
  for i = 1, ash do types[#types + 1] = "dir_ashthrower" end
  if n >= 3 then
    for i = 1, sappers do types[#types + 1] = "dir_sapper" end
    for i = 1, delvers do types[#types + 1] = "dir_delver" end
  end
  if n >= 4 then for i = 1, trucks do types[#types + 1] = "dir_rocket_truck" end end
  return types
end

function HintRadio()
  if state.done then return end
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.hint")
end

function NorthWarn()
  if state.done then return end
  Media.MessageKey("l10.warn.north")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.warnnorth")
end

function WestWarn()
  if state.done then return end
  Media.MessageKey("l10.warn.west")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.warnwest")
end

function NorthSurfaces()
  if state.done then return end
  state.northUp = true
  Actor.Create("dir_hatch", 1, Map.Center("bore_n"), "hatch_n")
  Media.MessageKey("l10.north")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.north")
  Camera.Focus("bore_n", 120)
  Trigger.AfterDelay(300, NorthWave)
end

function WestSurfaces()
  if state.done then return end
  state.westUp = true
  Actor.Create("dir_hatch", 1, Map.Center("bore_w"), "hatch_w")
  Media.MessageKey("l10.west")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.west")
  Camera.Focus("bore_w", 120)
  Trigger.AfterDelay(300, WestWave)
end

function NorthWave()
  if state.done or state.northDown then return end
  state.northWaves = state.northWaves + 1
  Reinforce.Zone(1, WaveTypes(state.northWaves), "mouth_n", Map.Center("platform"))
  if state.northWaves == 1 then Media.MessageKey("l10.wave") end
  Trigger.AfterDelay(WaveGap(), NorthWave)
end

function WestWave()
  if state.done or state.westDown then return end
  state.westWaves = state.westWaves + 1
  Reinforce.Zone(1, WaveTypes(state.westWaves), "mouth_w", Map.Center("platform"))
  if state.westWaves == 1 then Media.MessageKey("l10.wave") end
  Trigger.AfterDelay(WaveGap(), WestWave)
end

function NorthBroken()
  state.northDown = true
  Objective.Complete("north")
  Media.MessageKey("l10.north.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.northdown")
end

function WestBroken()
  state.westDown = true
  Objective.Complete("west")
  Media.MessageKey("l10.west.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.westdown")
end

-- The last core is cut loose: the Directorate's bores have nothing left to dig for.
function CoresFree()
  if state.done then return end
  state.held = true
  Objective.Complete("hold")
  Media.MessageKey("l10.cores")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.cores")
end

-- A unit has held the signal hut at the north end of the platform: the ledger is there. Vane says nothing about it.
function LedgerFound()
  if state.done or state.ledger then return end
  state.ledger = true
  Objective.Reveal("ledger")
  Objective.Complete("ledger")
  Player.AddCash(0, 500)
  Media.MessageKey("l10.ledger")
  Dialogue.Say(VANE, VANE, "l10.radio.ledger")
end

function CheckMission()
  if state.done then return end
  if Actor.Count(0, "lb_mother_rig") + Actor.CountPacked(0, "lb_mother_rig") == 0 then
    state.rigGone = state.rigGone + 1
    if state.rigGone >= 2 then return LoseMission("l10.lost.rig") end
  else
    state.rigGone = 0
  end
  if state.northUp and not state.northDown and not Actor.Alive("hatch_n") then NorthBroken() end
  if state.westUp and not state.westDown and not Actor.Alive("hatch_w") then WestBroken() end
  if Mission.AllPrimaryDone() then WinMission() end
end

function LoseMission(key)
  state.done = true
  if Objective.Status("hold") == "active" then Objective.Fail("hold") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WinMission()
  state.done = true
  Media.MessageKey("l10.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l10.radio.win")
  Dialogue.Say(VANE, VANE, "l10.radio.winvane")
  Camera.Focus("platform", 120)
  Mission.Win(0)
end
