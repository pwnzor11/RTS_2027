-- Authority 08: Shaft Four (schema 2, S49 C-12 wave A, design 22 section 3.1; C-03 slot, main path). Hero on the radio: Brigadier Wrenfield;
-- Pell by teletype (a hint only, Q9 b). Dray's log gave the tunnel bearings; they are the reason this mission exists, never a line of text.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: raise the army at the south-west yard, march on the shaft ground in the north-west, break three tunnel heads and the hoist before the
-- visible shift-change clock runs out. Moles surface behind the column. Hidden bonus: Dray's pump house in the spoil.
-- Pressure is unit counts and the AI tier only (D-061): guards on the heads, two mole surfacings, a third when the first head falls.

local SPEAKER = "leader_auth_wrenfield"
local PELL = "leader_auth_pell"

function OnInit()
  state.over = false
  state.heads = 3
  state.hoist = false
  state.entered = false
  state.pump = false
  state.light = false
  state.mortar = false
  state.third = false

  Objective.Add("heads", "a8.obj.heads", true)
  Objective.Add("hoist", "a8.obj.hoist", true)
  Objective.Add("yard", "a8.obj.yard", true)
  Objective.AddHidden("pump", "a8.obj.pump", false)
  Objective.SetTarget("heads", "head_c")
  Objective.SetTarget("hoist", "hoist")
  Objective.SetTarget("yard", "yard")
  Media.MessageKey("a8.start")
  Dialogue.Say(PELL, PELL, "a8.radio.pell")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.start")
  Camera.Focus("yard", 120)

  -- the shift's own army stays in the shaft ground and defends it (AI tier follows the mission tier)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "shaft_ground")
  Guards()

  Mission.Timer("shift", 16000, ShiftChange, "a8.timer.shift")
  Trigger.AfterDelay(Pick({ 6000, 5200, 4000, 2400, 1200 }), MolesFirst)
  Trigger.AfterDelay(Pick({ 10000, 9000, 7000, 4200, 2400 }), MolesSecond)
  Trigger.Every(40, CheckBuild)
  Trigger.OnEnter("shaft_ground", 0, GroundEntered)
  Trigger.OnEnter("cache", 0, PumpFound)
  Trigger.OnDestroyed("yard", YardLost)
  Trigger.OnDestroyed("head_a", HeadDown)
  Trigger.OnDestroyed("head_b", HeadDown)
  Trigger.OnDestroyed("head_c", HeadDown)
  Trigger.OnDestroyed("hoist", HoistDown)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Squad(conscripts, ashthrowers, sappers)
  local types = {}
  for i = 1, conscripts do types[#types + 1] = "dir_conscript" end
  for i = 1, ashthrowers do types[#types + 1] = "dir_ashthrower" end
  for i = 1, sappers do types[#types + 1] = "dir_sapper" end
  return types
end

-- the shift's guards: a squad on each head and on the hoist, and pillboxes on the road in from the town (none at tier 1)
function Guards()
  for i, tag in ipairs({ "head_a", "head_b", "head_c" }) do
    Actor.CreateGroup(Squad(Pick({ 2, 3, 5, 10, 19 }), Pick({ 0, 0, 1, 4, 8 }), Pick({ 0, 0, 0, 2, 4 })), 1, Actor.Cell(tag))
  end
  Actor.CreateGroup(Squad(Pick({ 2, 3, 4, 8, 21 }), Pick({ 0, 1, 1, 4, 6 }), Pick({ 0, 0, 1, 3, 5 })), 1, Actor.Cell("hoist"))
  local spots = { { x = 10, y = 16 }, { x = 12, y = 15 }, { x = 8, y = 15 }, { x = 11, y = 12 }, { x = 9, y = 13 }, { x = 13, y = 16 } }
  for i = 1, Pick({ 0, 1, 2, 4, 6 }) do
    Actor.Create("dir_pillbox", 1, spots[i])
  end
end

-- a mole squad surfaces in the open ground between the yard and the shaft ground, then goes for the yard
function Surface(zone, conscripts, ashthrowers, sappers)
  Reinforce.Zone(1, Squad(conscripts, ashthrowers, sappers), zone, Map.Center("home_sw"))
end

function MolesFirst()
  if state.over then return end
  Media.MessageKey("a8.moles1")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.moles1")
  Surface("mole_a", Pick({ 3, 4, 6, 12, 21 }), Pick({ 0, 1, 1, 3, 6 }), Pick({ 0, 0, 1, 2, 4 }))
end

function MolesSecond()
  if state.over then return end
  Media.MessageKey("a8.moles2")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.moles2")
  Surface("mole_b", Pick({ 3, 5, 7, 12, 21 }), Pick({ 0, 1, 2, 3, 6 }), Pick({ 0, 0, 1, 2, 4 }))
  -- the army that was defending the ground comes out once, then goes home to defend again
  AI.Wave(1, "shift", "home_sw")
end

-- when the first head falls the shift answers with a third surfacing, right behind the column
function MolesThird()
  if state.over or state.third then return end
  state.third = true
  Media.MessageKey("a8.moles3")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.moles3")
  Surface("mole_a", Pick({ 2, 3, 5, 9, 16 }), Pick({ 0, 1, 1, 3, 5 }), Pick({ 0, 0, 1, 2, 3 }))
end

-- the build beats: first searchlight, first seismic mortar
function CheckBuild()
  if state.over then return end
  if not state.light and Actor.Count(0, "auth_searchlight") >= 1 then
    state.light = true
    Media.MessageKey("a8.light")
    Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.light")
  end
  if not state.mortar and Actor.Count(0, "auth_seismic_mortar") >= 1 then
    state.mortar = true
    Media.MessageKey("a8.mortar")
    Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.mortar")
  end
end

function GroundEntered()
  if state.over or state.entered then return end
  state.entered = true
  Objective.Reveal("pump")
  Objective.SetTarget("pump", "cache")
  Media.MessageKey("a8.ground")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.ground")
end

function PumpFound()
  if state.over or state.pump then return end
  state.pump = true
  if Objective.Status("pump") == "active" then
    Objective.Reveal("pump")
    Objective.Complete("pump")
  end
  Media.MessageKey("a8.pump")
end

-- the HUD marker follows the first head still standing
function Retarget()
  for i, tag in ipairs({ "head_c", "head_a", "head_b" }) do
    if Actor.Alive(tag) then Objective.SetTarget("heads", tag) break end
  end
end

function HeadDown()
  if state.over then return end
  state.heads = state.heads - 1
  Media.MessageKey("a8.head")
  if state.heads == 2 then
    Dialogue.Say(PELL, PELL, "a8.radio.pell2")
    Trigger.AfterDelay(Pick({ 500, 500, 400, 300, 200 }), MolesThird)
  end
  if state.heads <= 0 then Objective.Complete("heads") end
  Retarget()
  CheckWin()
end

function HoistDown()
  if state.over then return end
  state.hoist = true
  Media.MessageKey("a8.hoist")
  Objective.Complete("hoist")
  CheckWin()
end

function CheckWin()
  if state.heads > 0 or not state.hoist then return end
  state.over = true
  Mission.TimerCancel("shift")
  Objective.Complete("yard")
  Media.MessageKey("a8.win")
  Dialogue.Say(SPEAKER, SPEAKER, "a8.radio.win")
  Camera.Focus("shaft_ground", 120)
  Mission.Win(0)
end

function YardLost()
  if state.over then return end
  state.over = true
  Objective.Fail("yard")
  Media.MessageKey("a8.lost.yard")
  Mission.Lose(0)
end

function ShiftChange()
  if state.over then return end
  state.over = true
  Media.MessageKey("a8.lost.shift")
  Mission.Lose(0)
end
