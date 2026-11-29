-- Expedition 11: The Recall (schema 2, S49 C-12 wave B, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) and Fleet Admiral Aldersey (leader_exp_aldersey).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Flow: four tankers load in the anchorage (visible timer) while Directorate dirigibles raid it in waves -> the timer ends and the tankers sail for the open sea -> at least three must get there.
-- Strand has had a telex from home and does not forward it: the radio only hints (never states) what it says. The Directorate has no ground party; Player.KeepAlive keeps it in the game, so only this script ends the mission.
-- Enemy pressure is unit count only (D-061). Phases: loading, sailing, done.

local SPEAKER = "leader_exp_strand"
local ALDERSEY = "leader_exp_aldersey"
local AIR_EDGE = { x = 88, y = 0 }
local AIR_EDGE_2 = { x = 72, y = 0 }
local SAIL_TO = { x = 91, y = 92 }
local SAIL_TICKS = 7200

function OnInit()
  Player.KeepAlive(1, true)
  state.phase = "loading"
  state.waves = 0
  state.waveTags = {}

  Objective.Add("hold", "e11.obj.hold", true)
  Objective.Add("sail", "e11.obj.sail", true)
  Objective.AddHidden("full", "e11.obj.full", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("hold", "anchorage")
  Objective.SetTarget("sail", "open_sea")
  Objective.SetTarget("full", "anchorage")
  Media.MessageKey("e11.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.start")
  Camera.Focus("anchorage", 120)

  Mission.Timer("sail", SAIL_TICKS, TankersSail, "e11.timer.sail")
  Trigger.AfterDelay(600, AldersleyHint)
  Trigger.AfterDelay(2400, RaidOne)
  Trigger.AfterDelay(3800, RaidTwo)
  Trigger.AfterDelay(5200, RaidThree)
  if Mission.Difficulty() >= 4 then Trigger.AfterDelay(6200, RaidFour) end
  Trigger.Every(20, Poll)
end

-- One poll covers every lose check, the objective checks and the win check.
function Poll()
  if state.phase == "done" then return end
  if Actor.Count(0, "exp_landing_depot") == 0 then
    Fail("e11.lost.depot")
    return
  end
  local tankers = Actor.Count(0, "exp_supply_tender")
  if tankers < 3 then
    Fail("e11.lost.tankers")
    return
  end
  if state.phase == "sailing" then
    CheckSailed(tankers)
  end
end

function Fail(key)
  state.phase = "done"
  Mission.TimerCancel("sail")
  Objective.Fail("hold")
  Media.MessageKey(key)
  Mission.Lose(0)
end

-- Aldersey on the radio: the first of the hints about the telex tray (never what is in it).
function AldersleyHint()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11.hint")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11.radio.aldersey")
end

-- Wave strength follows the difficulty tier (1..5); tier 3 is the baseline. Never cash or vision (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The dirigible raid: Great Dirigibles (radiation bombs) down the east coast from the north, sent at the anchorage; from tier 3 a Dirigible leads the first waves.
function Raid(size, lead, edge)
  local types = {}
  for i = 1, lead do types[#types + 1] = "dir_dirigible" end
  for i = 1, size do types[#types + 1] = "dir_great_dirigible" end
  local tags = Reinforce.Edge(1, types, edge, Map.Center("anchorage"))
  for i, tag in pairs(tags) do
    state.waveTags[#state.waveTags + 1] = tag
  end
  state.waves = state.waves + 1
end

function RaidOne()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11.raid1")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.raid1")
  Camera.Focus("anchorage", 120)
  Raid(Pick({ 2, 3, 4, 4, 5 }), Pick({ 0, 0, 1, 1, 1 }), AIR_EDGE)
end

function RaidTwo()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11.raid2")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11.radio.raid2")
  Raid(Pick({ 2, 3, 5, 5, 6 }), Pick({ 0, 0, 1, 1, 2 }), AIR_EDGE_2)
end

function RaidThree()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11.raid3")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.raid3")
  Raid(Pick({ 3, 4, 6, 6, 7 }), Pick({ 0, 0, 1, 2, 2 }), AIR_EDGE)
end

-- Tiers 4-5: one more flight in the last minutes before the tankers sail.
function RaidFour()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11.raid4")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.raid4")
  Raid(Pick({ 0, 0, 0, 3, 14 }), 0, AIR_EDGE_2)
end

-- The timer ends: the loading stops and the tankers sail for the open sea off the south-east corner.
function TankersSail()
  if state.phase ~= "loading" then return end
  state.phase = "sailing"
  Objective.Complete("hold")
  Media.MessageKey("e11.sail")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.sail")
  Camera.Focus("anchorage", 120)
  for i = 1, 4 do
    local tag = "tanker" .. i
    if Actor.Alive(tag) then Actor.Order(tag, "move", SAIL_TO) end
  end
end

-- Done when every tanker still afloat (at least three) lies in the open sea.
function CheckSailed(tankers)
  if Actor.CountInZone("open_sea", 0, "exp_supply_tender") < tankers then return end
  Objective.Complete("sail")
  if tankers >= 4 then
    Objective.Reveal("full")
    Objective.Complete("full")
  end
  CheckWin()
end

function CheckWin()
  if not Mission.AllPrimaryDone() then return end
  state.phase = "done"
  Media.MessageKey("e11.win")
  Dialogue.Say(SPEAKER, SPEAKER, "e11.radio.win")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11.radio.win2")
  Mission.Win(0)
end
