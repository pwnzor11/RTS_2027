-- Authority 11b: Strike the Device (schema 2, S53 C-03; alternative B of the auth_11 slot, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield;
-- Lieutenant Dray and Thrall (enemy net) each speak a line. No base: the column and its two engineers are all there is.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: strike. Break three batteries (two rocket nests and a pillbox each) on the approach to the device before the closing clock runs out; relief squads come from
-- the west and the east. Pressure is unit counts and the AI tier only (D-061). Explicit loss (no base, so the sim will not end the mission by itself).

local SPEAKER = "leader_auth_wrenfield"
local DRAY = "leader_auth_dray"
local THRALL = "leader_dir_thrall"

local CLOSING_AT = 4800        -- ticks until the approach closes

function OnInit()
  state.over = false
  state.left = { 3, 3, 3 }     -- structures still standing in battery w, c, e
  state.done = { false, false, false }
  state.ndone = 0
  state.bonus = false
  state.third = false
  state.thrall = false

  Objective.Add("w", "a11b.obj.w", true)
  Objective.Add("c", "a11b.obj.c", true)
  Objective.Add("e", "a11b.obj.e", true)
  Objective.AddHidden("cache", "a11b.obj.cache", false)
  Objective.SetTarget("w", "w1")
  Objective.SetTarget("c", "c1")
  Objective.SetTarget("e", "e1")
  Objective.SetTarget("cache", "cache")

  Media.MessageKey("a11b.start")
  Dialogue.Say(SPEAKER, SPEAKER, "a11b.radio.start")
  Dialogue.Say(DRAY, DRAY, "a11b.radio.dray")
  Camera.Focus("approach", 120)

  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "enemy_base")

  Guards()

  Mission.Timer("closing", CLOSING_AT, Closed, "a11b.timer.closing")
  Trigger.AfterDelay(Pick({ 2400, 2200, 1800, 1500, 1200 }), RelayW)
  Trigger.AfterDelay(Pick({ 3600, 3400, 3000, 2600, 2200 }), RelayE)
  Trigger.OnEnter("cache", 0, CacheFound)
  Trigger.OnAllDestroyed(0, ColumnLost)
  Trigger.OnDestroyed("dray", DrayLost)
  Trigger.OnDestroyed("w1", Dw)
  Trigger.OnDestroyed("w2", Dw)
  Trigger.OnDestroyed("w3", Dw)
  Trigger.OnDestroyed("c1", Dc)
  Trigger.OnDestroyed("c2", Dc)
  Trigger.OnDestroyed("c3", Dc)
  Trigger.OnDestroyed("e1", De)
  Trigger.OnDestroyed("e2", De)
  Trigger.OnDestroyed("e3", De)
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

-- the infantry guarding each battery
function Guards()
  Actor.CreateGroup(Squad(Pick({ 2, 3, 5, 9, 20 }), Pick({ 0, 0, 1, 3, 8 }), Pick({ 0, 0, 0, 1, 4 })), 1, Map.Center("batt_w"))
  Actor.CreateGroup(Squad(Pick({ 2, 3, 6, 10, 20 }), Pick({ 0, 1, 2, 3, 8 }), Pick({ 0, 0, 1, 2, 4 })), 1, Map.Center("batt_c"))
  Actor.CreateGroup(Squad(Pick({ 2, 3, 5, 9, 20 }), Pick({ 0, 0, 1, 3, 8 }), Pick({ 0, 0, 0, 1, 4 })), 1, Map.Center("batt_e"))
end

-- a relief squad: surfaces at a land zone and goes for the middle of the approach
function Relief(zone, key)
  if state.over then return end
  Media.MessageKey(key)
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 8, 12, 20 }), Pick({ 0, 1, 2, 4, 8 }), Pick({ 0, 0, 1, 2, 4 })), zone, Map.Center("approach"))
  if not state.thrall then
    state.thrall = true
    Dialogue.Say(THRALL, THRALL, "a11b.radio.thrall")
  end
end

function RelayW() Relief("spawn_w", "a11b.relay.w") end
function RelayE() Relief("spawn_e", "a11b.relay.e") end

function Dw() Down(1) end
function Dc() Down(2) end
function De() Down(3) end

function Down(i)
  if state.over or state.done[i] then return end
  state.left[i] = state.left[i] - 1
  if state.left[i] > 0 then return end
  state.done[i] = true
  state.ndone = state.ndone + 1
  Objective.Complete(({ "w", "c", "e" })[i])
  if state.ndone == 1 then
    Media.MessageKey("a11b.battery")
    Dialogue.Say(SPEAKER, SPEAKER, "a11b.radio.first")
    if not state.third then
      state.third = true
      Media.MessageKey("a11b.relay.third")
      Reinforce.Zone(1, Squad(Pick({ 2, 3, 6, 10, 20 }), Pick({ 0, 0, 2, 3, 8 }), Pick({ 0, 0, 1, 2, 4 })), "spawn_w", Map.Center("approach"))
    end
  elseif state.ndone == 2 then
    Media.MessageKey("a11b.battery")
    Dialogue.Say(SPEAKER, SPEAKER, "a11b.radio.second")
  else
    state.over = true
    Media.MessageKey("a11b.win")
    Dialogue.Say(SPEAKER, SPEAKER, "a11b.radio.win")
    Mission.Win(0)
  end
end

function CacheFound()
  if state.over or state.bonus then return end
  state.bonus = true
  Objective.Reveal("cache")
  Objective.Complete("cache")
  Media.MessageKey("a11b.cache")
  Dialogue.Say(DRAY, DRAY, "a11b.radio.cache")
end

function Closed()
  if state.over then return end
  state.over = true
  Media.MessageKey("a11b.lost.clock")
  Dialogue.Say(THRALL, THRALL, "a11b.radio.closed")
  Mission.Lose(0)
end

function DrayLost()
  if state.over then return end
  state.over = true
  Media.MessageKey("a11b.lost.dray")
  Mission.Lose(0)
end

function ColumnLost()
  if state.over then return end
  state.over = true
  Media.MessageKey("a11b.lost.column")
  Mission.Lose(0)
end
