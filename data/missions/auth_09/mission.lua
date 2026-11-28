-- Authority 09: Fenn's Map (schema 2, S49 C-12, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield (she/her). Cameos: Chief Surveyor Fenn
-- (the engineer of the party) and the Left Behind war-captain Calloway-Ross on the watchers' band.
-- No base: the survey party is all there is. Fenn must stand at each of four survey markers for a short reading, in order; the last marker is a sealed
-- depot that is on no map (Fenn's secret: hinted, never stated). Left Behind watchers shadow the party and strike at the markers.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.

local SPEAKER = "leader_auth_wrenfield"
local FENN = "leader_auth_fenn"
local CALLOWAY = "leader_lb_calloway_ross"
local READ_TICKS = 100        -- (tune) how long Fenn must stand in a marker for the reading
local DEPOT_TICKS = 200       -- (tune) the sealed depot takes longer

function OnInit()
  state.marker = 1          -- the marker Fenn is working on (1..4)
  state.held = 0            -- ticks Fenn has stood in the current marker
  state.watch = {}          -- tags of every watcher (Left Behind) unit
  state.stand = false
  state.over = false

  Objective.Add("m1", "a9.obj.m1", true)
  Objective.Add("m2", "a9.obj.m2", true)
  Objective.Add("m3", "a9.obj.m3", true)
  Objective.Add("m4", "a9.obj.m4", true)
  Objective.AddHidden("stand", "a9.obj.stand", false)
  Objective.SetTarget("m1", "m1")
  Objective.SetTarget("m2", "m2")
  Objective.SetTarget("m3", "m3")
  Objective.SetTarget("m4", "m4")
  Objective.SetTarget("stand", "stand")

  Media.MessageKey("a9.start")
  Dialogue.Say(SPEAKER, SPEAKER, "a9.radio.start")
  Dialogue.Say(FENN, FENN, "a9.radio.fenn.start")
  Camera.Focus("m1", 120)

  -- the watchers are never defeated early (Player.KeepAlive, S47); their squads are the pressure (counts follow the tier, D-061)
  Player.KeepAlive(1, true)

  Mission.Timer("light", 4800, LightFails, "a9.timer.light")
  Trigger.AfterDelay(Pick({ 900, 900, 900, 800, 700 }), FirstWatchers)
  Trigger.Every(10, CheckReading)
  Trigger.Every(300, Shadow)
  Trigger.OnEnter("stand", 0, StandFound)
  Trigger.OnDestroyed("fenn", FennLost)
  -- no base: the sim will not end the mission when the party dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, PartyLost)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Squad(scavengers, runners, slingers)
  local types = {}
  for i = 1, scavengers do types[#types + 1] = "lb_scavenger" end
  for i = 1, runners do types[#types + 1] = "lb_hook_runner" end
  for i = 1, slingers do types[#types + 1] = "lb_slinger" end
  return types
end

-- send a squad in from a land zone toward where Fenn stands, and remember its tags so the watchers can keep shadowing her
function Watchers(types, zone)
  if #types == 0 then return end
  local tags = Reinforce.Zone(1, types, zone, FennCell())
  for _, tag in ipairs(tags) do state.watch[#state.watch + 1] = tag end
end

function FennCell()
  local c = Actor.Cell("fenn")
  if c == nil then return Map.Center("home") end
  return c
end

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

-- the watchers shadow her: every few seconds each one still alive is sent to where she stands now
function Shadow()
  if state.over then return end
  local c = FennCell()
  for _, tag in ipairs(state.watch) do
    if Actor.Alive(tag) then Actor.Order(tag, "attackmove", c) end
  end
end

function FirstWatchers()
  if state.over then return end
  Media.MessageKey("a9.watch1")
  Dialogue.Say(SPEAKER, SPEAKER, "a9.radio.watch1")
  Watchers(Squad(Pick({ 2, 2, 2, 3, 3 }), Pick({ 0, 0, 1, 1, 1 }), 0), "ws1")
end

-- Fenn reads a marker by standing in it; the markers go in order
function CheckReading()
  if state.over then return end
  local c = Actor.Cell("fenn")
  if c == nil then return end
  local name = "m" .. state.marker
  if InZone(c, name) then
    state.held = state.held + 10
    local need = READ_TICKS
    if state.marker == 4 then need = DEPOT_TICKS end
    if state.held >= need then MarkerRead() end
  else
    state.held = 0
  end
end

function MarkerRead()
  local k = state.marker
  state.held = 0
  Objective.Complete("m" .. k)
  if k == 1 then
    Media.MessageKey("a9.m1")
    Dialogue.Say(FENN, FENN, "a9.radio.m1")
    Watchers(Squad(Pick({ 2, 2, 3, 4, 5 }), Pick({ 0, 1, 1, 1, 1 }), 0), "ws2")
  elseif k == 2 then
    Media.MessageKey("a9.m2")
    Dialogue.Say(FENN, FENN, "a9.radio.m2")
    Dialogue.Say(CALLOWAY, CALLOWAY, "a9.radio.drift")
    Watchers(Squad(Pick({ 2, 2, 4, 5, 6 }), Pick({ 0, 0, 1, 1, 1 }), Pick({ 0, 0, 0, 1, 1 })), "ws3")
    Objective.Reveal("stand")
  elseif k == 3 then
    Media.MessageKey("a9.m3")
    Dialogue.Say(FENN, FENN, "a9.radio.m3")
    Dialogue.Say(SPEAKER, SPEAKER, "a9.radio.m3.wren")
    Camera.Focus("m4", 100)
    Watchers(Squad(Pick({ 3, 3, 4, 5, 7 }), Pick({ 0, 1, 1, 2, 2 }), 0), "ws4")
  else
    state.over = true
    Mission.TimerCancel("light")
    Media.MessageKey("a9.win")
    Dialogue.Say(FENN, FENN, "a9.radio.m4")
    Dialogue.Say(SPEAKER, SPEAKER, "a9.radio.win")
    Mission.Win(0)
    return
  end
  state.marker = k + 1
end

function StandFound()
  if state.over or state.stand then return end
  state.stand = true
  Objective.Reveal("stand")
  Objective.Complete("stand")
  Media.MessageKey("a9.stand")
  Dialogue.Say(FENN, FENN, "a9.radio.stand")
end

function LightFails()
  if state.over then return end
  state.over = true
  FailOpen()
  Media.MessageKey("a9.lost.light")
  Mission.Lose(0)
end

function FennLost()
  if state.over then return end
  state.over = true
  FailOpen()
  Media.MessageKey("a9.lost.fenn")
  Mission.Lose(0)
end

function PartyLost()
  if state.over then return end
  state.over = true
  FailOpen()
  Media.MessageKey("a9.lost.party")
  Mission.Lose(0)
end

function FailOpen()
  for k = state.marker, 4 do Objective.Fail("m" .. k) end
end
