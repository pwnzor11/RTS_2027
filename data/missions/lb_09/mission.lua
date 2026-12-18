-- Left Behind 09: Strangers with Loudspeakers (schema 2, S49 C-12). Hero on the radio: Jessup Calloway-Ross, war-captain.
-- No base: a raid party of buggies and harpoon wagons hunts the Directorate agitprop crawlers (spawned here, count by tier) before they reach the stranded rigs.
-- Hidden bonus: a crawler whose crew bolted stands in their way; a Tinker beside it retunes the loudspeaker, and it must reach our start zone intact.
-- Sandbox rules: integers only, TOP-LEVEL named callbacks, data in the global `state`. Pressure follows Mission.Difficulty() by unit count only (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local CLOCK = 1600        -- ticks until the crawlers are on the air at the rigs, if any still run: they arrive at 1220 to 1540 ticks unopposed (PT-33)
local RETUNE_HOLD = 160   -- ticks a Tinker has to stand beside the broken crawler

function OnInit()
  state.over = false
  state.crawlers = Pick({ 3, 3, 4, 6, 7 })
  state.killed = 0
  state.hold = 0
  state.retuned = false
  state.bonus = false

  Objective.Add("hunt", "l9.obj.hunt", true)
  Objective.Add("rigs", "l9.obj.rigs", true)
  Objective.AddHidden("retune", "l9.obj.retune", false)
  Objective.SetTarget("hunt", "spawn_ne")
  Objective.SetTarget("rigs", "rigs")
  Objective.SetTarget("retune", "broken")
  Media.MessageKey("l9.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.start")
  Camera.Focus("raid_start", 160)

  -- nobody is defeated by the sim here (no base, EverHadBase); the script decides
  Player.KeepAlive(0, true)
  Player.KeepAlive(1, true)
  Player.KeepAlive(2, true)

  -- the crawlers and their escort leave the north-east corner for the rigs together
  local rigs = Map.Center("rigs")
  for i = 1, state.crawlers do
    Actor.Create("dir_agitprop", 1, { x = 73 + ((i - 1) % 3) * 2, y = 11 + ((i - 1) - (i - 1) % 3) * 2 / 3 }, "crawler" .. i)
    Actor.Order("crawler" .. i, "move", rigs)
  end
  state.escort = Pick({ 2, 3, 5, 14, 21 })
  for i = 1, state.escort do
    local t = "dir_conscript"
    if i % 3 == 0 then t = "dir_ashthrower" end
    Actor.Create(t, 1, { x = 72 + ((i - 1) % 4) * 2, y = 14 + ((i - 1) - (i - 1) % 4) * 2 / 4 }, "esc" .. i)
    Actor.Order("esc" .. i, "attackmove", rigs)
  end
  -- a standing picket around the broken crawler
  Actor.CreateGroup(Squad(Pick({ 1, 2, 3, 8, 10 }), Pick({ 0, 0, 1, 4, 5 })), 1, { x = 34, y = 52 })

  Mission.Timer("air", CLOCK, OnTheAir, "l9.timer.air")
  Trigger.AfterDelay(300, Hint)
  Trigger.AfterDelay(600, Halfway)
  Trigger.AfterDelay(1000, Close)
  Trigger.Every(20, Watch)
  Trigger.OnDestroyed("broken", BrokenLost)
  Trigger.OnDestroyed("rig1", RigDown)
  Trigger.OnDestroyed("rig2", RigDown)
  Trigger.OnAllDestroyed(0, ColumnLost)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Squad(conscripts, ashthrowers)
  local types = {}
  for i = 1, conscripts do types[#types + 1] = "dir_conscript" end
  for i = 1, ashthrowers do types[#types + 1] = "dir_ashthrower" end
  return types
end

function Hint()
  if state.over then return end
  Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.hint")
end

function Halfway()
  if state.over then return end
  Media.MessageKey("l9.half")
  Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.half")
end

function Close()
  if state.over then return end
  Media.MessageKey("l9.close")
  Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.close")
end

-- every 20 ticks: count the crawlers down, the retune hold, and the crawlers that reached the rigs
function Watch()
  if state.over then return end
  local alive = 0
  for i = 1, state.crawlers do
    if Actor.Alive("crawler" .. i) then alive = alive + 1 end
  end
  state.killed = state.crawlers - alive

  if not state.retuned and Actor.Alive("broken") and Actor.CountInZone("broken", 0, "lb_tinker") >= 1 then
    state.hold = state.hold + 20
    if state.hold >= RETUNE_HOLD then Retune() end
  elseif not state.retuned then
    state.hold = 0
  end
  if state.retuned and not state.bonus and Actor.Alive("broken") and Actor.CountInZone("raid_start", 2, "dir_agitprop") >= 1 then
    state.bonus = true
    Objective.Reveal("retune")
    Objective.Complete("retune")
    Media.MessageKey("l9.bonus")
    Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.bonus")
  end

  if alive == 0 then
    state.over = true
    Objective.Complete("hunt")
    Objective.Complete("rigs")
    if state.retuned and not state.bonus and Actor.Alive("broken") then
      Objective.Reveal("retune")
      Objective.Complete("retune")
    end
    Media.MessageKey("l9.win")
    Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.win")
    Mission.Win(0)
    return
  end

  -- two crawlers on the air at the rigs and the caravans register
  if Actor.CountInZone("rigs", 1, "dir_agitprop") >= 2 then
    state.over = true
    Objective.Fail("rigs")
    Media.MessageKey("l9.lost.rigs")
    Mission.Lose(0)
  end
end

-- the Tinker has stood beside the broken crawler long enough: its speaker plays our tune, and it drives home
function Retune()
  state.retuned = true
  Media.MessageKey("l9.retune")
  Dialogue.Say(SPEAKER, SPEAKER, "l9.radio.retune")
  Actor.Order("broken", "move", Map.Center("raid_start"))
end

function BrokenLost()
  if state.over or state.bonus then return end
  Media.MessageKey("l9.broken")
end

function RigDown()
  if state.over then return end
  if not Actor.Alive("rig1") and not Actor.Alive("rig2") then
    state.over = true
    Objective.Fail("rigs")
    Media.MessageKey("l9.lost.rigdown")
    Mission.Lose(0)
  end
end

function OnTheAir()
  if state.over then return end
  state.over = true
  Objective.Fail("hunt")
  Media.MessageKey("l9.lost.clock")
  Mission.Lose(0)
end

-- no base: the sim will not end the mission when the raid party dies (EverHadBase), so the script does
function ColumnLost()
  if state.over then return end
  state.over = true
  Objective.Fail("hunt")
  Media.MessageKey("l9.lost.column")
  Mission.Lose(0)
end
