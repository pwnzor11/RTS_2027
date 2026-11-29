-- Authority 11: The Buried Warheads (schema 2, S49 C-12, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield; Lieutenant Dray (the
-- defector of auth_07) and Thrall (enemy net) each speak a line or two. No base: the column and its three engineers are all there is.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: three vaults, each with a visible "armed" timer. An engineer must stand in a vault's zone for HOLD ticks (the counter resets
-- whenever no engineer is inside, like Trigger.OnHold, but it only counts engineers) while a bore crew comes for it. Explicit loss.

local SPEAKER = "leader_auth_wrenfield"
local DRAY = "leader_auth_dray"
local THRALL = "leader_dir_thrall"

local VAULTS = { "vault_c", "vault_e", "vault_w" }
local ARMED_AT = { 4200, 7200, 10200 }          -- ticks from the start until the bore crew arms vault i
local HOLD = 400                                 -- ticks an engineer must stand on a vault to disarm it
local SPAWN = { "spawn_s", "spawn_e", "spawn_w" } -- where each vault's bore crew comes from

function OnInit()
  state.done = { false, false, false }
  state.hold = { 0, 0, 0 }
  state.crew = { false, false, false }
  state.disarmed = 0
  state.bonus = false
  state.over = false
  state.thrall = false

  Objective.Add("c", "a11.obj.c", true)
  Objective.Add("e", "a11.obj.e", true)
  Objective.Add("w", "a11.obj.w", true)
  Objective.AddHidden("cache", "a11.obj.cache", false)
  Objective.SetTarget("c", "vault_c")
  Objective.SetTarget("cache", "cache")
  Objective.SetTarget("e", "vault_e")
  Objective.SetTarget("w", "vault_w")

  Media.MessageKey("a11.start")
  Dialogue.Say(SPEAKER, SPEAKER, "a11.radio.start")
  Dialogue.Say(DRAY, DRAY, "a11.radio.dray")
  Camera.Focus("vault_c", 120)

  -- the Directorate stays alive for the whole mission (Player.KeepAlive, S47), whatever happens to its base
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "enemy_base")

  -- the guard on each vault; the bore crews that come later are the real pressure (counts follow the tier, D-061)
  for i = 1, 3 do
    Actor.CreateGroup(Squad(Pick({ 2, 3, 4, 5, 7 }), Pick({ 0, 0, 1, 1, 2 }), Pick({ 0, 0, 0, 1, 2 })), 1, Map.Center(VAULTS[i]))
  end

  Mission.Timer("armed1", ARMED_AT[1], Armed1, "a11.timer.vault_c")
  Mission.Timer("armed2", ARMED_AT[2], Armed2, "a11.timer.vault_e")
  Mission.Timer("armed3", ARMED_AT[3], Armed3, "a11.timer.vault_w")
  Trigger.OnEnter("cache", 0, CacheFound)
  Trigger.Every(10, CheckVaults)
  -- no base: the sim will not end the mission when the column dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, ColumnLost)
  Trigger.OnDestroyed("dray", DrayLost)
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

-- the bore crew that comes for vault i the moment an engineer starts the count there
function BoreCrew(i)
  if state.crew[i] then return end
  state.crew[i] = true
  Media.MessageKey("a11.crew")
  local types = Squad(Pick({ 2, 3, 5, 7, 10 }), Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 1, 1, 2 }))
  Reinforce.Zone(1, types, SPAWN[i], Map.Center(VAULTS[i]))
  if not state.thrall then
    state.thrall = true
    Dialogue.Say(THRALL, THRALL, "a11.radio.thrall")
    Dialogue.Say(SPEAKER, SPEAKER, "a11.radio.crew")
  end
end

function CheckVaults()
  if state.over then return end
  for i = 1, 3 do
    if not state.done[i] then
      if Actor.CountInZone(VAULTS[i], 0, "auth_engineer") > 0 then
        if state.hold[i] == 0 then BoreCrew(i) end
        state.hold[i] = state.hold[i] + 10
        if state.hold[i] >= HOLD then VaultDisarmed(i) end
      else
        state.hold[i] = 0
      end
    end
  end
end

function VaultDisarmed(i)
  state.done[i] = true
  state.disarmed = state.disarmed + 1
  Mission.TimerCancel("armed" .. i)
  Objective.Complete(({ "c", "e", "w" })[i])
  if state.disarmed == 1 then
    Media.MessageKey("a11.first")
    Dialogue.Say(SPEAKER, SPEAKER, "a11.radio.first")
  elseif state.disarmed == 2 then
    Media.MessageKey("a11.second")
    Dialogue.Say(DRAY, DRAY, "a11.radio.second")
  else
    state.over = true
    Media.MessageKey("a11.win")
    Dialogue.Say(DRAY, DRAY, "a11.radio.third")
    Dialogue.Say(SPEAKER, SPEAKER, "a11.radio.win")
    Mission.Win(0)
  end
end

function CacheFound()
  if state.over or state.bonus then return end
  state.bonus = true
  Objective.Reveal("cache")
  Objective.Complete("cache")
  Media.MessageKey("a11.cache")
  Dialogue.Say(DRAY, DRAY, "a11.radio.cache")
end

function Armed1() VaultArmed(1) end
function Armed2() VaultArmed(2) end
function Armed3() VaultArmed(3) end

function VaultArmed(i)
  if state.over or state.done[i] then return end
  state.over = true
  Objective.Fail(({ "c", "e", "w" })[i])
  Media.MessageKey("a11.lost.armed")
  Dialogue.Say(THRALL, THRALL, "a11.radio.armed")
  Mission.Lose(0)
end

function DrayLost()
  if state.over then return end
  state.over = true
  Media.MessageKey("a11.lost.dray")
  Mission.Lose(0)
end

function ColumnLost()
  if state.over then return end
  state.over = true
  Media.MessageKey("a11.lost.column")
  Mission.Lose(0)
end
