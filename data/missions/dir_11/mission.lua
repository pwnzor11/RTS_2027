-- Directorate 11: Fuel for the Fleet (schema 2, S49 C-12 wave B, design 22 section 3.2). Play position 10 (act 4), the C-03 main path: strike the fleet.
-- Commissar Thrall gives the order; Dr. Perpetua Lund asks on the radio what the fuel is for. Build and destroy: raise a force on the plain, take the
-- Expedition's dredge works and its beachhead on the south shore before the carrier group arrives (the visible "fleet" timer).
-- The Isotope Works lends two dirigibles: their Blackout cloud blinds the SAM mounts on the north edge of the beachhead (they deal no damage themselves).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys. Voice lines are text only.

local THRALL = "leader_dir_thrall"
local LUND = "leader_dir_lund"
local SEA_EDGE = { x = 48, y = 95 }
local SHORE = { x = 45, y = 88 }
local FLEET_TICKS = 13000

function OnInit()
  state.dredge = false
  state.beach = false
  state.sams = false
  state.done = false

  Objective.Add("dredge", "d11.obj.dredge", true)
  Objective.Add("beach", "d11.obj.beach", true)
  Objective.AddHidden("sams", "d11.obj.sams", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("dredge", "dredge")
  Objective.SetTarget("beach", "depot")
  Objective.SetTarget("sams", "sam_line")
  Media.MessageKey("d11.start")
  Dialogue.Say(THRALL, THRALL, "d11.radio.start")
  Camera.Focus("beachhead", 120)

  -- The beachhead's own AI (the recruit profile at tiers 1-3, D-427) defends its ground; every sortie of the fleet comes from the script (unit count by tier, D-061).
  AI.SetTier(1, Pick({ 1, 1, 1, 4, 5 }))   -- S67 (D-427): the beachhead AI plays the recruit profile at tiers 1-3
  AI.Defend(1, "beachhead")
  Player.KeepAlive(1, true)   -- only this script ends the mission, never the beachhead's last building
  -- S67 (D-427): the beachhead lands with a thin purse at tiers 1-3, so it cannot build out to the shift's own ground before the first boat.
  Player.AddCash(1, Pick({ -1500, -1500, -1500, 0, 0 }))
  PlaceGarrison()
  -- S67 (D-427): pickets by the shaft (tiers 1-3), so the shaft is not lost while the shift is away on the beachhead.
  local pickets = { { x = 44, y = 64 }, { x = 49, y = 64 }, { x = 43, y = 68 } }
  for i = 1, Pick({ 3, 3, 3, 0, 0 }) do
    Actor.Create("dir_pillbox", 0, pickets[i])
  end

  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.Every(20, Poll)
  Trigger.AfterDelay(900, LundRadio)
  Trigger.AfterDelay(1500, SamRadio)
  Trigger.AfterDelay(Pick({ 3000, 2800, 2600, 2400, 2600 }), ShipOne)
  Trigger.AfterDelay(Pick({ 6200, 6000, 5600, 5200, 5600 }), ShipTwo)
  -- the visible clock: the carrier group comes up from the south edge
  Mission.Timer("fleet", FLEET_TICKS, FleetArrives, "d11.timer.fleet")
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

-- The garrison, the SAM mounts and the turrets of the beachhead (the buildings are in mission.toml). The mounts and the battery need the pile houses' power.
function PlaceGarrison()
  local types = Marines(Pick({ 4, 6, 8, 11, 10 }))
  if Mission.Difficulty() >= 3 then types[#types + 1] = "exp_hoverlander" end
  if Mission.Difficulty() >= 5 then types[#types + 1] = "exp_hoverlander" end
  Actor.CreateGroup(types, 1, { x = 47, y = 77 })
  local sams = { { x = 42, y = 76 }, { x = 47, y = 75 }, { x = 53, y = 75 }, { x = 57, y = 78 }, { x = 51, y = 77 } }
  for i = 1, Pick({ 2, 2, 3, 4, 3 }) do
    Actor.Create("exp_sam", 1, sams[i], "sam" .. i)
  end
  local pills = { { x = 44, y = 75 }, { x = 51, y = 74 }, { x = 56, y = 76 } }
  for i = 1, Pick({ 0, 0, 1, 2, 1 }) do
    Actor.Create("exp_pillbox", 1, pills[i])
  end
  if Mission.Difficulty() >= 4 then Actor.Create("exp_gun_battery", 1, { x = 54, y = 86 }, "battery") end
end

function LundRadio()
  if state.done then return end
  Dialogue.Say(LUND, LUND, "d11.radio.lund")
  Dialogue.Say(THRALL, THRALL, "d11.radio.thrall2")
end

function SamRadio()
  if state.done then return end
  Dialogue.Say(THRALL, THRALL, "d11.radio.sam")
  Camera.Focus("sam_line", 100)
end

function ShaftLost()
  if state.done then return end
  state.done = true
  Media.MessageKey("d11.lost")
  Mission.Lose(0)
end

-- Boats from the south edge: a landing craft with marines aboard, sailing in to the shore.
function Shipment(marines)
  local types = { "exp_landing_craft" }
  for i = 1, marines do types[#types + 1] = "exp_marine" end
  Reinforce.Naval(1, types, SEA_EDGE, SHORE)
end

function ShipOne()
  if state.done then return end
  Media.MessageKey("d11.ship")
  Dialogue.Say(THRALL, THRALL, "d11.radio.ship")
  Shipment(Pick({ 3, 4, 5, 6, 5 }))
end

function ShipTwo()
  if state.done then return end
  Media.MessageKey("d11.ship")
  Shipment(Pick({ 4, 5, 6, 7, 6 }))
end

-- One poll covers the objective checks and the win check.
function Poll()
  if state.done then return end
  if not state.dredge and not Actor.Alive("dredge") then
    state.dredge = true
    Objective.Complete("dredge")
    Media.MessageKey("d11.dredge")
    Dialogue.Say(THRALL, THRALL, "d11.radio.dredge")
  end
  if not state.beach and not Actor.Alive("depot") and not Actor.Alive("billet") and not Actor.Alive("yard") then
    state.beach = true
    Objective.Complete("beach")
    Media.MessageKey("d11.beach")
    Dialogue.Say(THRALL, THRALL, "d11.radio.beach")
  end
  if Actor.Count(1, "exp_sam") > 0 then state.samSeen = true end
  if state.samSeen and not state.sams and Actor.Count(1, "exp_sam") == 0 then
    state.sams = true
    Objective.Reveal("sams")
    Objective.Complete("sams")
    Media.MessageKey("d11.sams")
  end
  CheckWin()
end

-- The carrier group arrives. If the works or the beachhead still stand, the shift is cut off.
function FleetArrives()
  if state.done then return end
  Media.MessageKey("d11.fleet")
  Dialogue.Say(THRALL, THRALL, "d11.radio.fleet")
  Reinforce.Naval(1, { "exp_carrier", "exp_destroyer", "exp_destroyer" }, SEA_EDGE, SHORE)
  Camera.Focus("shore", 120)
  state.done = true
  if not state.dredge then Objective.Fail("dredge") end
  if not state.beach then Objective.Fail("beach") end
  Media.MessageKey("d11.lost.fleet")
  Mission.Lose(0)
end

function CheckWin()
  if not state.done and Mission.AllPrimaryDone() then
    state.done = true
    Mission.TimerCancel("fleet")
    if Objective.Status("sams") == "active" then Objective.Reveal("sams") end
    Media.MessageKey("d11.win")
    Dialogue.Say(THRALL, THRALL, "d11.radio.win")
    Mission.Win(0)
  end
end
