-- Left Behind 08b: Hold the Flat (schema 2, S53 C-03, alternative B of the lb_08 slot, design 22 section 3.3). Hero on the radio: Jessup Calloway-Ross, war-captain;
-- the Speaker, Marrow Tindall, asks that the old Kettle's loudspeaker is not lost. Defend: the rigs stay and the Gathering digs in at the camp.
-- 1. "hold": the Mother Rig stands until the reprisal breaks (fails if it falls, packed or not); the breaking is the fourth column dead, or on the Flat 3600 ticks.
-- The Authority columns (scripted, neutral role) cross the ford and attack-move on the camp. Hidden bonus: a unit of ours enters the old Kettle's yard, finds the loudspeaker
-- truck (a Tow), and it reaches the camp alive.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local TINDALL = "leader_lb_tindall"
local WAVE_AT = { 1200, 3000, 5000, 7200 }   -- ticks at which the four columns reach the west edge
local RELIEF_AT = { 600, 2400, 4400, 6200, 7000 }   -- ticks at which the Gathering's rear guard rides in from the east road (the same at every tier)
local ROUT = 3600                            -- ticks the last column may stay on the Flat before it routs
local ENEMY_TYPES = { "auth_rifleman", "auth_rocketeer", "auth_jeep", "auth_tank" }
local MOTHER = "lb_mother_rig"
local MOTHER_PACKED = "lb_mother_rig_packed"

function OnInit()
  state.done = false
  state.wave = 0
  state.last = false
  state.gone = 0
  state.relief = 0
  state.kettle = false
  state.hint = false

  Objective.Add("hold", "l8b.obj.hold", true)
  Objective.AddHidden("speaker", "l8b.obj.speaker", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("hold", "ford")
  Objective.SetTarget("speaker", "kettle")
  Media.MessageKey("l8b.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.start")
  Dialogue.Say(TINDALL, TINDALL, "l8b.radio.tindall")

  Actor.CreateGroup(StartForce(), 0, { x = 24, y = 46 }, { formation = "box" })
  Camera.Focus("camp", 160)

  Mission.Timer("column", WAVE_AT[1], SendWave, "l8b.timer.column")
  for i, at in ipairs(RELIEF_AT) do Trigger.AfterDelay(at, Relief) end
  Trigger.AfterDelay(600, HintRadio)
  Trigger.Every(20, CheckMission)
  Trigger.OnEnter("kettle", 0, KettleFound)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The war band that holds the ford: the same at every tier (and the same as lb_08's).
function StartForce()
  return { "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner", "lb_hook_runner",
           "lb_buggy", "lb_buggy", "lb_harpoon_wagon", "lb_harpoon_wagon" }
end

function Rep(types, id, n)
  for i = 1, n do types[#types + 1] = id end
end

-- Column 1 / 2 / 3 / 4 by tier. Riflemen, jeeps, rocketeers and (late) tanks. Every column is at most 32 units at every tier.
function WaveTypes(n)
  local types = {}
  if n == 1 then
    Rep(types, "auth_rifleman", Pick({ 3, 4, 5, 6, 6 }))
    Rep(types, "auth_jeep", Pick({ 0, 1, 1, 2, 2 }))
  elseif n == 2 then
    Rep(types, "auth_rifleman", Pick({ 4, 5, 6, 7, 7 }))
    Rep(types, "auth_rocketeer", Pick({ 0, 2, 3, 3, 3 }))
    Rep(types, "auth_jeep", Pick({ 0, 0, 1, 1, 1 }))
  elseif n == 3 then
    Rep(types, "auth_rifleman", Pick({ 5, 6, 7, 8, 8 }))
    Rep(types, "auth_rocketeer", Pick({ 2, 3, 4, 4, 4 }))
    Rep(types, "auth_tank", Pick({ 0, 0, 1, 1, 1 }))
  else
    Rep(types, "auth_rifleman", Pick({ 4, 5, 6, 6, 7 }))
    Rep(types, "auth_rocketeer", Pick({ 1, 2, 3, 3, 3 }))
    Rep(types, "auth_jeep", Pick({ 0, 1, 1, 1, 1 }))
    Rep(types, "auth_tank", Pick({ 0, 1, 1, 1, 1 }))
  end
  return types
end

-- The rear guard: scavengers and hook runners from bands that came in late, riding to the camp from the east road.
function Relief()
  if state.done then return end
  state.relief = state.relief + 1
  local types = {}
  Rep(types, "lb_scavenger", 6)
  Rep(types, "lb_hook_runner", 6)
  Reinforce.Edge(0, types, { x = 63, y = 44 + Random.Next(4) }, Map.Center("camp"))
  if state.relief == 1 then
    Media.MessageKey("l8b.relief")
    Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.relief")
  end
end

function EnemyCount()
  local n = 0
  for i, t in ipairs(ENEMY_TYPES) do n = n + Actor.Count(1, t) end
  return n
end

function MotherCount()
  return Actor.Count(0, MOTHER) + Actor.Count(0, MOTHER_PACKED)
end

function HintRadio()
  if not state.done then Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.hint") end
end

-- A column crosses the ford: it attack-moves on the camp, so the war band and whatever the camp has built are what it meets.
function SendWave()
  if state.done then return end
  state.wave = state.wave + 1
  local edge = { x = 0, y = 44 + Random.Next(4) }
  Reinforce.Edge(1, WaveTypes(state.wave), edge, Map.Center("camp"))
  if state.wave == 1 then
    Media.MessageKey("l8b.wave1")
    Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.wave1")
  elseif state.wave == 2 then
    Media.MessageKey("l8b.wave2")
    Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.wave2")
  elseif state.wave == 3 then
    Media.MessageKey("l8b.wave3")
    Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.wave3")
  else
    state.last = true
    Media.MessageKey("l8b.wave4")
    Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.wave4")
    Mission.Timer("rout", ROUT, Rout, "l8b.timer.rout")
  end
  Camera.Focus("ford", 100)
  if state.wave < #WAVE_AT then
    Mission.Timer("column", WAVE_AT[state.wave + 1] - WAVE_AT[state.wave], SendWave, "l8b.timer.column")
  end
end

function KettleFound()
  if state.kettle or state.done then return end
  state.kettle = true
  -- S67 W3 (#19): a Tow, not a Hauler: a hauler is a harvester and drove to the camp by itself (the bonus was free)
  Actor.Create("lb_tow", 0, Map.Center("kettle"), "speaker")
  Objective.Reveal("speaker")
  Media.MessageKey("l8b.kettle")
  Dialogue.Say(TINDALL, TINDALL, "l8b.radio.kettle")
end

-- The fourth column has been on the Flat too long to stay: what is left of it turns back.
function Rout()
  if state.done then return end
  Broken()
end

function CheckMission()
  if state.done then return end
  if MotherCount() == 0 then
    state.gone = state.gone + 1
    if state.gone >= 3 then
      Objective.Fail("hold")
      return LoseMission("l8b.lost.rig")
    end
  else
    state.gone = 0
  end
  if state.kettle and Objective.Status("speaker") == "active" and TruckIn("camp") then
    Objective.Complete("speaker")
    Media.MessageKey("l8b.speaker")
    Dialogue.Say(TINDALL, TINDALL, "l8b.radio.speaker")
  end
  if state.last and EnemyCount() == 0 then Broken() end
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
  Media.MessageKey(key)
  Mission.Lose(0)
end

-- The reprisal breaks: the Gathering held the Flat.
function Broken()
  state.done = true
  Mission.TimerCancel("rout")
  Mission.TimerCancel("column")
  Objective.Complete("hold")
  Media.MessageKey("l8b.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l8b.radio.win")
  Dialogue.Say(TINDALL, TINDALL, "l8b.radio.winnames")
  Camera.Focus("ford", 120)
  Mission.Win(0)
end
