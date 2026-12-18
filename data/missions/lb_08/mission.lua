-- Left Behind 08: Kettle Flat (schema 2, S49 C-12, design 22 section 3.3). Hero on the radio: Jessup Calloway-Ross, war-captain; the Speaker, Marrow Tindall,
-- asks that the old Kettle's loudspeaker comes too. C-03 main path (run): defend / evacuate.
-- 1. "pack": every rig (Mother, Dynamo, Muster, Still) packs; 2. "evac": every packed rig, the two late ones included, is in the far-edge zone.
-- The war band holds the ford while the Authority columns (scripted, neutral role) cross it. Two late rigs arrive by Reinforce.Rig (parkOnly).
-- Hidden bonus: a unit of ours enters the old Kettle's yard, finds the loudspeaker truck, and it reaches the far edge alive.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local TINDALL = "leader_lb_tindall"
local WAVE_AT = { 900, 2700, 4500 }   -- ticks at which the three columns reach the west edge
local DEADLINE = 12000                -- ticks until the main column closes the Flat
local STRAGGLERS = 2
local RIG_TYPES = { "lb_mother_rig", "lb_dynamo_rig", "lb_muster_rig", "lb_still_rig" }
local PACKED = "lb_mother_rig_packed"

function OnInit()
  state.done = false
  state.core = 0
  state.arrived = 0
  state.wave = 0
  state.rigGone = 0
  state.packed = false
  state.kettle = false
  state.speaker = false
  state.hint = false

  state.core = UnpackedRigs()

  Objective.Add("pack", "l8.obj.pack", true)
  Objective.Add("evac", "l8.obj.evac", true)
  Objective.AddHidden("speaker", "l8.obj.speaker", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("pack", "rig")
  Objective.SetTarget("evac", "far_edge")
  Objective.SetTarget("speaker", "kettle")
  Media.MessageKey("l8.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.start")
  Dialogue.Say(TINDALL, TINDALL, "l8.radio.tindall")

  Actor.CreateGroup(StartForce(), 0, { x = 24, y = 46 }, { formation = "box" })
  Camera.Focus("camp", 160)

  Mission.Timer("column", WAVE_AT[1], SendWave, "l8.timer.column")
  Mission.Timer("deadline", DEADLINE, MainColumn, "l8.timer.deadline")
  Trigger.AfterDelay(900, SendStraggler1)
  Trigger.AfterDelay(2400, SendStraggler2)
  Trigger.AfterDelay(1200, HintRadio)
  Trigger.Every(20, CheckMission)
  Trigger.OnEnter("kettle", 0, KettleFound)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The war band that holds the ford: the same at every tier.
function StartForce()
  return { "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner", "lb_hook_runner",
           "lb_buggy", "lb_buggy", "lb_harpoon_wagon", "lb_harpoon_wagon" }
end

function Rep(types, id, n)
  for i = 1, n do types[#types + 1] = id end
end

-- Column 1 / 2 / 3 by tier. Riflemen, jeeps, rocketeers and (late) tanks.
function WaveTypes(n)
  local types = {}
  if n == 1 then
    Rep(types, "auth_rifleman", Pick({ 4, 5, 6, 8, 10 }))
    Rep(types, "auth_jeep", Pick({ 0, 1, 1, 2, 3 }))
  elseif n == 2 then
    Rep(types, "auth_rifleman", Pick({ 5, 6, 8, 10, 12 }))
    Rep(types, "auth_rocketeer", Pick({ 0, 2, 3, 4, 5 }))
    Rep(types, "auth_jeep", Pick({ 0, 0, 1, 2, 3 }))
  else
    Rep(types, "auth_rifleman", Pick({ 6, 7, 9, 12, 14 }))
    Rep(types, "auth_rocketeer", Pick({ 2, 3, 4, 5, 6 }))
    Rep(types, "auth_tank", Pick({ 0, 0, 1, 2, 3 }))
  end
  return types
end

function UnpackedRigs()
  local n = 0
  for i, t in ipairs(RIG_TYPES) do n = n + Actor.Count(0, t) end
  return n
end

function CorePacked()
  local n = 0
  for i, t in ipairs(RIG_TYPES) do n = n + Actor.CountPacked(0, t) end
  return n
end

function HintRadio()
  if not state.packed then Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.hint") end
end

-- A column crosses the ford: it attack-moves on the east-edge gate, so whatever is packed and slow on the road is its target unless the war band stops it.
function SendWave()
  if state.done then return end
  state.wave = state.wave + 1
  local edge = { x = 0, y = 44 + Random.Next(4) }
  local tags = Reinforce.Edge(1, WaveTypes(state.wave), edge, Map.Center("far_edge"))
  if state.wave == 1 then
    Media.MessageKey("l8.wave1")
    Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.wave1")
  elseif state.wave == 2 then
    Media.MessageKey("l8.wave2")
    Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.wave2")
  else
    Media.MessageKey("l8.wave3")
    Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.wave3")
  end
  Camera.Focus("ford", 100)
  if state.wave < #WAVE_AT then
    Mission.Timer("column", WAVE_AT[state.wave + 1] - WAVE_AT[state.wave], SendWave, "l8.timer.column")
  end
end

-- Late rigs: a band's rig that never reached the Gathering. They park packed on the south road and wait for us. The second comes in late, close to the ford,
-- with the Authority columns already on the road, so the war band has to cover its drive east.
function SendStraggler1()
  if state.done then return end
  Reinforce.Rig(0, { x = 30, y = 63 }, { x = 32, y = 59 }, true)
  state.arrived = state.arrived + 1
  Media.MessageKey("l8.late")
  Dialogue.Say(TINDALL, TINDALL, "l8.radio.late")
end

function SendStraggler2()
  if state.done then return end
  Reinforce.Rig(0, { x = 20, y = 63 }, { x = 25, y = 53 }, true)
  state.arrived = state.arrived + 1
  Media.MessageKey("l8.late2")
end

function KettleFound()
  if state.kettle or state.done then return end
  state.kettle = true
  -- S67 W3 (#19, #20): a Tow, not a Hauler (a harvester drives off by itself), and the bonus checks this truck by its tag, not any hauler of ours
  Actor.Create("lb_tow", 0, Map.Center("kettle"), "speaker")
  Objective.Reveal("speaker")
  Media.MessageKey("l8.kettle")
  Dialogue.Say(TINDALL, TINDALL, "l8.radio.kettle")
end

-- The deadline: the main column is on the Flat. Anything left is left.
function MainColumn()
  if state.done then return end
  Objective.Fail("evac")
  LoseMission("l8.lost.time")
end

function CheckMission()
  if state.done then return end
  local unpacked = UnpackedRigs()
  local packed = Actor.Count(0, PACKED)
  if unpacked + packed < state.core + state.arrived then
    state.rigGone = state.rigGone + 1
    if state.rigGone >= 3 then
      Objective.Fail("evac")
      return LoseMission("l8.lost.rig")
    end
  else
    state.rigGone = 0
  end
  if not state.packed and unpacked == 0 and CorePacked() >= state.core then
    state.packed = true
    Objective.Complete("pack")
    Media.MessageKey("l8.packed")
    Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.packed")
  end
  if state.kettle and Objective.Status("speaker") == "active" and TruckIn("far_edge") then
    Objective.Complete("speaker")
    Media.MessageKey("l8.speaker")
    Dialogue.Say(TINDALL, TINDALL, "l8.radio.speaker")
  end
  if state.packed and state.arrived >= STRAGGLERS and unpacked == 0
     and Actor.CountInZone("far_edge", 0, PACKED) >= state.core + state.arrived then
    Objective.Complete("evac")
    WinMission()
  end
end

-- The Kettle's truck itself (its tag), alive and standing in the zone.
function TruckIn(name)
  local c = Actor.Cell("speaker")
  if c == nil then return false end
  local z = Map.Zone(name)
  return c.x >= z.x0 and c.x <= z.x1 and c.y >= z.y0 and c.y <= z.y1
end

function LoseMission(key)
  state.done = true
  if Objective.Status("pack") == "active" then Objective.Fail("pack") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WinMission()
  state.done = true
  Media.MessageKey("l8.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l8.radio.win")
  Dialogue.Say(TINDALL, TINDALL, "l8.radio.winnames")
  Camera.Focus("far_edge", 120)
  Mission.Win(0)
end
