-- Authority 12: The Ford (schema 2, S49 C-12, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield; Pell by teletype.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: a forward base on the north bank; break the six rocket nests of the Directorate line (they need power, so the two reactor vents behind
-- them are the weak point), then put six units on the far bank of the ford before the ash front closes it. Dirigibles drift in twice to blind the
-- yard: the first real air fight (build an airfield, fly interceptors). Hidden bonus: bring down every dirigible.
-- Pressure is unit counts and the AI tier only (D-061): guards on the nests, a raid on the yard, two dirigible sorties, a sortie when the line cracks.

local SPEAKER = "leader_auth_wrenfield"
local PELL = "leader_auth_pell"

function OnInit()
  state.over = false
  state.nests = 6
  state.crossed = false
  state.sortie = false
  state.sent = 0
  state.shot = 0
  state.sorties = 0
  state.airfield = false
  state.flyers = false
  state.vents = 2

  Objective.Add("nests", "a12.obj.nests", true)
  Objective.Add("ford", "a12.obj.ford", true)
  Objective.Add("yard", "a12.obj.yard", true)
  Objective.Add("air", "a12.obj.air", false)
  Objective.AddHidden("sky", "a12.obj.sky", false)
  Objective.SetTarget("nests", "n1")
  Objective.SetTarget("ford", "far_bank")
  Objective.SetTarget("yard", "yard")
  Objective.SetTarget("air", "yard")
  Objective.SetTarget("sky", "yard")
  Media.MessageKey("a12.start")
  Dialogue.Say(PELL, PELL, "a12.radio.pell")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.start")
  Camera.Focus("yard", 120)

  -- the Directorate's own army stays on the line (AI tier follows the mission tier); the line is a building group with guards
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "nest_line")
  Guards()

  Mission.Timer("front", 14000, AshFront, "a12.timer.front")
  Trigger.AfterDelay(Pick({ 3600, 3300, 3000, 2800, 2600 }), RaidWest)
  Trigger.AfterDelay(Pick({ 6600, 6300, 6000, 5400, 5000 }), AirOne)
  Trigger.AfterDelay(Pick({ 10800, 10200, 9600, 8400, 7800 }), AirTwo)
  Trigger.Every(40, CheckBuild)
  Trigger.Every(20, CheckCrossing)
  Trigger.OnDestroyed("yard", YardLost)
  Trigger.OnAllDestroyed(0, YardLost)
  for i, tag in ipairs({ "n1", "n2", "n3", "n4", "n5", "n6" }) do Trigger.OnDestroyed(tag, NestDown) end
  Trigger.OnDestroyed("v1", VentDown)
  Trigger.OnDestroyed("v2", VentDown)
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

function Sky(count)
  local types = {}
  for i = 1, count do types[#types + 1] = "dir_dirigible" end
  return types
end

-- the line's guards: a squad on each nest, and a picket on the far bank of the ford
function Guards()
  for i, tag in ipairs({ "n1", "n2", "n3", "n4", "n5", "n6" }) do
    Actor.CreateGroup(Squad(Pick({ 1, 1, 2, 2, 3 }), Pick({ 0, 0, 1, 1, 1 }), 0), 1, Actor.Cell(tag))
  end
  local across = Squad(Pick({ 0, 2, 3, 3, 4 }), Pick({ 0, 0, 1, 1, 1 }), 0)
  if #across > 0 then Actor.CreateGroup(across, 1, { x = 52, y = 56 }) end
end

function RaidWest()
  if state.over then return end
  Media.MessageKey("a12.raid")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.raid")
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 6, 8, 10 }), Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 1 })), "spawn_w", Map.Center("home"))
end

-- the dirigibles come in off the line and drift over the yard, blacking out whatever they pass; interceptors and flak bring them down
function Air(count)
  local tags = Reinforce.Zone(1, Sky(count), "air_pad", Map.Center("home"))
  for i, tag in ipairs(tags) do
    state.sent = state.sent + 1
    Trigger.OnDestroyed(tag, AirshipDown)
  end
end

function AirOne()
  if state.over then return end
  state.sorties = 1
  Objective.Reveal("sky")
  Media.MessageKey("a12.air1")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.air1")
  Air(Pick({ 1, 2, 2, 3, 4 }))
end

function AirTwo()
  if state.over then return end
  state.sorties = 2
  Media.MessageKey("a12.air2")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.air2")
  Air(Pick({ 2, 3, 4, 5, 6 }))
  -- the line's army goes for the yard once, then goes home to defend again
  AI.Wave(1, "line", "home")
end

function AirshipDown()
  if state.over then return end
  state.shot = state.shot + 1
  Media.MessageKey("a12.airship")
  CheckSky()
end

function CheckSky()
  if state.sorties >= 2 and state.shot >= state.sent and Objective.Status("sky") == "active" then
    Objective.Complete("sky")
    Dialogue.Say(PELL, PELL, "a12.radio.sky")
  end
end

-- when half the line is gone the Directorate sends a column down onto the ford
function Sortie()
  if state.over or state.sortie then return end
  state.sortie = true
  Media.MessageKey("a12.sortie")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.sortie")
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 6, 8, 10 }), Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 2 })), "nest_line", Map.Center("ford"))
end

-- the build beats: airfield standing, then two interceptors flying
function CheckBuild()
  if state.over then return end
  if not state.airfield and Actor.Count(0, "auth_airfield") >= 1 then
    state.airfield = true
    Media.MessageKey("a12.airfield")
    Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.airfield")
  end
  if not state.flyers and Actor.Count(0, "auth_interceptor") >= 2 then
    state.flyers = true
    Objective.Complete("air")
    Media.MessageKey("a12.flyers")
    Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.flyers")
  end
end

function CheckCrossing()
  if state.over or state.crossed then return end
  if Actor.CountInZone("far_bank", 0) >= 6 then
    state.crossed = true
    Objective.Complete("ford")
    Media.MessageKey("a12.crossed")
    Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.crossed")
    Camera.Focus("far_bank", 100)
    CheckWin()
  end
end

-- the HUD marker follows the first nest still standing
function Retarget()
  for i, tag in ipairs({ "n1", "n2", "n3", "n4", "n5", "n6" }) do
    if Actor.Alive(tag) then Objective.SetTarget("nests", tag) break end
  end
end

function NestDown()
  if state.over then return end
  state.nests = state.nests - 1
  Media.MessageKey("a12.nest")
  if state.nests == 3 then
    Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.half")
    Trigger.AfterDelay(Pick({ 600, 600, 500, 400, 300 }), Sortie)
  end
  if state.nests <= 0 then Objective.Complete("nests") end
  Retarget()
  CheckWin()
end

function VentDown()
  if state.over then return end
  state.vents = state.vents - 1
  Media.MessageKey("a12.vent")
  if state.vents <= 0 then Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.dark") end
end

function CheckWin()
  if state.over or state.nests > 0 or not state.crossed then return end
  state.over = true
  Mission.TimerCancel("front")
  Objective.Complete("yard")
  CheckSkyAtEnd()
  Media.MessageKey("a12.win")
  Dialogue.Say(SPEAKER, SPEAKER, "a12.radio.win")
  Dialogue.Say(PELL, PELL, "a12.radio.pellwin")
  Camera.Focus("far_bank", 120)
  Mission.Win(0)
end

-- a quick win that ends the air fight early still pays the bonus if nothing that came in is left flying
function CheckSkyAtEnd()
  if Objective.Status("sky") == "active" and state.sent > 0 and state.shot >= state.sent then
    Objective.Complete("sky")
  end
end

function YardLost()
  if state.over then return end
  state.over = true
  Objective.Fail("yard")
  Media.MessageKey("a12.lost.yard")
  Mission.Lose(0)
end

function AshFront()
  if state.over then return end
  state.over = true
  Media.MessageKey("a12.lost.front")
  Mission.Lose(0)
end
