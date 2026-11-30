-- Directorate 08b: The Order Carried Out (schema 2, S53 C-03; alternative B of the dir_08 slot, design 22 section 3.2). Hero on the radio: the Voice (Odette Larkin); Thrall on the net.
-- Build and destroy: the shift at the shaft head follows the order of the day against the battalion that would not advance, dug in at the south-east yard (slot 1, script-driven).
-- The Voice reads the weather as well; the commander has the order and nothing else. Said straight and cold, in the Directorate's own voice.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.

local SPEAKER = "leader_dir_larkin"
local THRALL = "leader_dir_thrall"

function OnInit()
  state.over = false
  state.ran = false
  state.escaped = false
  state.sortie = false
  state.runners = {}

  Objective.Add("order", "d8b.obj.order", true)
  Objective.Add("shaft", "d8b.obj.shaft", true)
  Objective.SetTarget("order", "battalion_start")
  Objective.SetTarget("shaft", "shaft")
  Media.MessageKey("d8b.start")
  Dialogue.Say(SPEAKER, SPEAKER, "d8b.radio.order")
  Dialogue.Say(SPEAKER, SPEAKER, "d8b.radio.weather")
  Dialogue.Say(THRALL, THRALL, "d8b.radio.thrall")
  Camera.Focus("dir_plateau", 120)

  -- the battalion stays in the game for the whole mission (Player.KeepAlive); it is script-driven only
  Player.KeepAlive(1, true)
  Garrison()

  Mission.Timer("order", Pick({ 24000, 23000, 22000, 21000, 20000 }), OrderLate, "d8b.timer.order")
  Trigger.AfterDelay(Pick({ 6000, 5400, 4800, 4200, 3600 }), Sortie)
  Trigger.AfterDelay(Pick({ 3000, 2800, 2600, 2400, 2200 }), Sighted)
  Trigger.OnEnter("battalion_start", 0, YardEntered)
  Trigger.OnEnter("far_hatch", 1, RunnersHome)
  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.OnDestroyed("vent_a", VentDown)
  Trigger.OnDestroyed("vent_b", VentDown)
  Trigger.OnAllDestroyed(1, BattalionGone)
  Trigger.OnAllDestroyed(0, ShiftLost)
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

-- the yard on top of the twelve in mission.toml: more hands, more ashthrowers, more pillboxes (the vents power up to six), and the section that will run
function Garrison()
  local extra = Squad(Pick({ 0, 1, 2, 4, 20 }), Pick({ 0, 0, 1, 1, 6 }), Pick({ 0, 0, 0, 1, 4 }))
  if #extra > 0 then Actor.CreateGroup(extra, 1, { x = 82, y = 91 }, { tagPrefix = "gar" }) end
  local spots = { { x = 78, y = 89 }, { x = 86, y = 90 }, { x = 80, y = 91 }, { x = 84, y = 91 } }
  for i = 1, Pick({ 0, 1, 2, 2, 4 }) do
    Actor.Create("dir_pillbox", 1, spots[i])
  end
  state.runners = Actor.CreateGroup(Squad(Pick({ 2, 3, 4, 5, 20 }), 0, 0), 1, { x = 86, y = 91 }, { tagPrefix = "run" })
end

function Sighted()
  if state.over then return end
  Media.MessageKey("d8b.sighted")
  Dialogue.Say(THRALL, THRALL, "d8b.radio.sighted")
end

-- the battalion advances at last: a squad leaves the yard for the shaft
function Sortie()
  if state.over or state.sortie then return end
  state.sortie = true
  Media.MessageKey("d8b.sortie")
  Dialogue.Say(SPEAKER, SPEAKER, "d8b.radio.sortie")
  Reinforce.Zone(1, Squad(Pick({ 4, 5, 6, 8, 24 }), Pick({ 0, 1, 1, 2, 6 }), Pick({ 0, 0, 0, 0, 2 })), "battalion_start", Map.Center("dir_plateau"))
end

-- the first soldier of the shift in the yard: the section that was set aside breaks and runs for the far hatch
function YardEntered()
  if state.over or state.ran then return end
  state.ran = true
  Media.MessageKey("d8b.ran")
  Dialogue.Say(THRALL, THRALL, "d8b.radio.ran")
  local cell = Map.Center("far_hatch")
  for _, tag in ipairs(state.runners) do
    if Actor.Alive(tag) then Actor.Order(tag, "attackmove", cell) end
  end
end

function RunnersHome()
  if state.over or state.escaped then return end
  state.escaped = true
  Media.MessageKey("d8b.escaped")
  Dialogue.Say(THRALL, THRALL, "d8b.radio.escaped")
end

-- the vents power the pillboxes: the first one down darkens half the guns
function VentDown()
  if state.over then return end
  Media.MessageKey("d8b.vent")
end

-- nothing of the battalion is left standing
function BattalionGone()
  if state.over then return end
  state.over = true
  Objective.Complete("order")
  Objective.Complete("shaft")
  Media.MessageKey("d8b.win")
  Dialogue.Say(SPEAKER, SPEAKER, "d8b.radio.win")
  Dialogue.Say(THRALL, THRALL, "d8b.radio.done")
  Camera.Focus("battalion_start", 120)
  Mission.Win(0)
end

function OrderLate()
  if state.over then return end
  state.over = true
  Objective.Fail("order")
  Media.MessageKey("d8b.late")
  Mission.Lose(0)
end

function ShaftLost()
  if state.over then return end
  state.over = true
  Objective.Fail("shaft")
  Media.MessageKey("d8b.lost.shaft")
  Mission.Lose(0)
end

function ShiftLost()
  if state.over then return end
  state.over = true
  Objective.Fail("order")
  Media.MessageKey("d8b.lost.shift")
  Mission.Lose(0)
end
