-- Authority 08b: Seal Shaft Four (schema 2, S53 C-03 pilot; alternative B of the auth_08 slot, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield;
-- Pell by teletype (a hint only). Dray's log gave the tunnel bearings; they are the reason this mission exists, never a line of text.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: defend. Seal the three tunnel heads (an engineer holds the head's zone 300 ticks, or the hatch is blown) before the breakout clock runs out; breakout
-- squads surface from the shaft ground on a schedule, scaled by the heads still open, and moles surface behind the lines. When the last head is sealed the shift
-- starves: a visible clock runs, one last surfacing comes, and the yard must still stand when it ends. Pressure is unit counts and the AI tier only (D-061).

local SPEAKER = "leader_auth_wrenfield"
local PELL = "leader_auth_pell"

local HEADS = { "shaft_head_a", "shaft_head_b", "shaft_head_c" }
local HEAD_TAGS = { "head_a", "head_b", "head_c" }
local SEAL_HOLD = 300          -- ticks an engineer must stand in a head's zone to seal it
local BREAKOUT_AT = 13000      -- the shift breaks out if a head is still open at this tick
local STARVE_TICKS = 3600      -- how long the sealed shift takes to starve
local WAVE_AT = { 3000, 5500, 8000, 10500 }

function OnInit()
  state.over = false
  state.sealed = { false, false, false }
  state.hold = { 0, 0, 0 }
  state.nsealed = 0
  state.starving = false
  state.entered = false
  state.pump = false
  state.light = false
  state.mortar = false
  state.wave = 0

  Objective.Add("seal", "a8b.obj.seal", true)
  Objective.Add("starve", "a8b.obj.starve", true)
  Objective.Add("yard", "a8b.obj.yard", true)
  Objective.AddHidden("pump", "a8b.obj.pump", false)
  Objective.SetTarget("seal", "head_c")
  Objective.SetTarget("starve", "hoist")
  Objective.SetTarget("yard", "yard")
  Media.MessageKey("a8b.start")
  Dialogue.Say(PELL, PELL, "a8b.radio.pell")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.start")
  Camera.Focus("yard", 120)

  -- the Directorate stays in the game for the whole mission, whatever happens to its heads (Player.KeepAlive, S47)
  Player.KeepAlive(1, true)
  -- the shift's own army stays in the shaft ground and defends it (AI tier follows the mission tier)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "shaft_ground")
  Guards()

  Mission.Timer("breakout", BREAKOUT_AT, Breakout, "a8b.timer.breakout")
  Trigger.AfterDelay(WAVE_AT[1], Wave1)
  Trigger.AfterDelay(WAVE_AT[2], Wave2)
  Trigger.AfterDelay(WAVE_AT[3], Wave3)
  Trigger.AfterDelay(WAVE_AT[4], Wave4)
  Trigger.AfterDelay(Pick({ 6000, 5200, 4000, 2400, 1200 }), MolesFirst)
  Trigger.AfterDelay(Pick({ 10000, 9000, 7000, 4200, 2400 }), MolesSecond)
  Trigger.Every(10, CheckSeal)
  Trigger.Every(40, CheckBuild)
  Trigger.OnEnter("shaft_ground", 0, GroundEntered)
  Trigger.OnEnter("cache", 0, PumpFound)
  Trigger.OnDestroyed("yard", YardLost)
  Trigger.OnDestroyed("head_a", HeadBlownA)
  Trigger.OnDestroyed("head_b", HeadBlownB)
  Trigger.OnDestroyed("head_c", HeadBlownC)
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

-- a breakout squad is scaled by the heads still open: all three = full strength, two = two thirds, one = one third (rounded down, integers only)
function Scaled(n, open)
  if open >= 3 then return n end
  local kept = 0
  for i = 1, n do
    if open == 2 and i % 3 ~= 0 then kept = kept + 1 end
    if open == 1 and i % 3 == 1 then kept = kept + 1 end
  end
  return kept
end

-- the shift's guards: a squad on each head and a small one on the hoist
function Guards()
  for i, tag in ipairs(HEAD_TAGS) do
    Actor.CreateGroup(Squad(Pick({ 2, 2, 4, 7, 12 }), Pick({ 0, 0, 1, 2, 4 }), Pick({ 0, 0, 0, 1, 3 })), 1, Actor.Cell(tag))
  end
  Actor.CreateGroup(Squad(Pick({ 1, 2, 3, 5, 10 }), Pick({ 0, 0, 1, 2, 4 }), Pick({ 0, 0, 0, 1, 2 })), 1, Actor.Cell("hoist"))
end

function OpenHeads()
  return 3 - state.nsealed
end

-- a breakout squad surfaces in the shaft ground and goes for the yard through the mill town; nothing comes while every head is sealed
function SendBreakout(conscripts, ashthrowers, sappers)
  local open = OpenHeads()
  if open <= 0 then return end
  local types = Squad(Scaled(conscripts, open), Scaled(ashthrowers, open), Scaled(sappers, open))
  if #types == 0 then return end
  Reinforce.Zone(1, types, "shaft_ground", Map.Center("home_sw"))
end

function WaveCall(n)
  if state.over or state.starving then return end
  state.wave = n
  if n == 1 then
    Media.MessageKey("a8b.wave1")
    Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.wave1")
  elseif n == 3 then
    Media.MessageKey("a8b.wave3")
    Dialogue.Say(PELL, PELL, "a8b.radio.pell2")
  else
    Media.MessageKey("a8b.wave")
  end
end

function Wave1()
  WaveCall(1)
  if state.over or state.starving then return end
  SendBreakout(Pick({ 3, 4, 6, 10, 16 }), Pick({ 0, 0, 1, 3, 5 }), Pick({ 0, 0, 0, 1, 3 }))
end

function Wave2()
  WaveCall(2)
  if state.over or state.starving then return end
  SendBreakout(Pick({ 4, 5, 7, 12, 18 }), Pick({ 0, 1, 1, 3, 6 }), Pick({ 0, 0, 1, 2, 4 }))
end

function Wave3()
  WaveCall(3)
  if state.over or state.starving then return end
  SendBreakout(Pick({ 4, 6, 8, 14, 20 }), Pick({ 0, 1, 2, 4, 7 }), Pick({ 0, 0, 1, 2, 4 }))
end

function Wave4()
  WaveCall(4)
  if state.over or state.starving then return end
  SendBreakout(Pick({ 5, 6, 9, 14, 20 }), Pick({ 1, 1, 2, 4, 7 }), Pick({ 0, 0, 1, 2, 5 }))
end

-- a mole squad surfaces in the open ground between the yard and the shaft ground, then goes for the yard
function Surface(zone, conscripts, ashthrowers, sappers)
  Reinforce.Zone(1, Squad(conscripts, ashthrowers, sappers), zone, Map.Center("home_sw"))
end

function MolesFirst()
  if state.over then return end
  Media.MessageKey("a8b.moles1")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.moles1")
  Surface("mole_a", Pick({ 2, 3, 5, 9, 16 }), Pick({ 0, 0, 1, 3, 5 }), Pick({ 0, 0, 1, 2, 4 }))
end

function MolesSecond()
  if state.over then return end
  Media.MessageKey("a8b.moles2")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.moles2")
  Surface("mole_b", Pick({ 3, 4, 6, 10, 16 }), Pick({ 0, 1, 1, 3, 5 }), Pick({ 0, 0, 1, 2, 4 }))
end

-- the last gasp of a starving shift: one more surfacing behind the column when the final head is sealed
function Desperate()
  if state.over then return end
  Media.MessageKey("a8b.last")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.last")
  Surface("mole_a", Pick({ 2, 3, 5, 9, 14 }), Pick({ 0, 1, 1, 3, 5 }), Pick({ 0, 0, 1, 2, 3 }))
end

-- the build beats: first searchlight, first seismic mortar
function CheckBuild()
  if state.over then return end
  if not state.light and Actor.Count(0, "auth_searchlight") >= 1 then
    state.light = true
    Media.MessageKey("a8b.light")
    Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.light")
  end
  if not state.mortar and Actor.Count(0, "auth_seismic_mortar") >= 1 then
    state.mortar = true
    Media.MessageKey("a8b.mortar")
    Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.mortar")
  end
end

function GroundEntered()
  if state.over or state.entered then return end
  state.entered = true
  Objective.Reveal("pump")
  Objective.SetTarget("pump", "cache")
  Media.MessageKey("a8b.ground")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.ground")
end

function PumpFound()
  if state.over or state.pump then return end
  state.pump = true
  if Objective.Status("pump") == "active" then
    Objective.Reveal("pump")
    Objective.Complete("pump")
  end
  Media.MessageKey("a8b.pump")
end

-- an engineer standing in a head's zone for SEAL_HOLD ticks seals it (the counter resets whenever no engineer is inside)
function CheckSeal()
  if state.over then return end
  for i = 1, 3 do
    if not state.sealed[i] then
      if Actor.CountInZone(HEADS[i], 0, "auth_engineer") > 0 then
        state.hold[i] = state.hold[i] + 10
        if state.hold[i] >= SEAL_HOLD then HeadSealed(i) end
      else
        state.hold[i] = 0
      end
    end
  end
end

function HeadBlownA() HeadSealed(1) end
function HeadBlownB() HeadSealed(2) end
function HeadBlownC() HeadSealed(3) end

function HeadSealed(i)
  if state.over or state.sealed[i] then return end
  state.sealed[i] = true
  state.nsealed = state.nsealed + 1
  Media.MessageKey("a8b.head")
  -- the HUD marker follows the first head still open
  for j = 1, 3 do
    if not state.sealed[j] then Objective.SetTarget("seal", HEAD_TAGS[j]) break end
  end
  if state.nsealed == 1 then
    Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.first")
  elseif state.nsealed == 2 then
    Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.second")
  else
    AllSealed()
  end
end

-- the third head is sealed: the breakout clock stops and the starve clock starts
function AllSealed()
  state.starving = true
  Objective.Complete("seal")
  Mission.TimerCancel("breakout")
  Mission.Timer("starve", STARVE_TICKS, Starved, "a8b.timer.starve")
  Media.MessageKey("a8b.sealed")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.sealed")
  Trigger.AfterDelay(Pick({ 600, 600, 500, 400, 300 }), Desperate)
end

-- the starve clock ran out with the yard standing
function Starved()
  if state.over then return end
  state.over = true
  Objective.Complete("starve")
  Objective.Complete("yard")
  Media.MessageKey("a8b.win")
  Dialogue.Say(SPEAKER, SPEAKER, "a8b.radio.win")
  Camera.Focus("shaft_ground", 120)
  Mission.Win(0)
end

function YardLost()
  if state.over then return end
  state.over = true
  Objective.Fail("yard")
  Media.MessageKey("a8b.lost.yard")
  Mission.Lose(0)
end

-- the breakout clock ran out with a head still open
function Breakout()
  if state.over or state.starving then return end
  state.over = true
  Objective.Fail("seal")
  Media.MessageKey("a8b.lost.breakout")
  Mission.Lose(0)
end
