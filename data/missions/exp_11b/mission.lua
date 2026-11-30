-- Expedition 11b: The Homeward Half (schema 2, S53 C-03 alternative B of the exp_11 slot, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) and Fleet Admiral Aldersey (leader_exp_aldersey).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Flow: six tankers in the anchorage; the three southern ones (home1..3) cast off on a timer and sail for the open sea through the raid, the three northern ones (stay1..3) stay and are held.
-- The Directorate has no ground party; Player.KeepAlive keeps it in the game, so only this script ends the mission. Enemy pressure is unit count only (D-061). Phases: loading, sailing, done.
-- PENDING Q-C03-1: the briefing and the radio never say what the telex from home says or what Strand does about it (the dilemma is posed by the choice prompt); the owner may want them to.

local SPEAKER = "leader_exp_strand"
local ALDERSEY = "leader_exp_aldersey"
local AIR_EDGE = { x = 88, y = 0 }
local AIR_EDGE_2 = { x = 72, y = 0 }
local AIR_EDGE_LANE = { x = 91, y = 95 }   -- the lane flights rise out of the south over the open sea (about 250 ticks from the lane), not over the anchorage
local SAIL_TO = { x = 91, y = 92 }
local CAST_OFF = 7200     -- ticks until the homeward half casts off
local SPENT = 10000        -- ticks until the raid is spent
local HOME = { "home1", "home2", "home3" }
local STAY = { "stay1", "stay2", "stay3" }

function OnInit()
  Player.KeepAlive(1, true)
  state.phase = "loading"
  state.waves = 0
  state.waveTags = {}
  state.spent = false
  state.homeDone = false

  Objective.Add("home", "e11b.obj.home", true)
  Objective.Add("hold", "e11b.obj.hold", true)
  Objective.AddHidden("full", "e11b.obj.full", false)
  Objective.SetTarget("home", "open_sea")
  Objective.SetTarget("hold", "anchorage")
  Objective.SetTarget("full", "open_sea")
  Media.MessageKey("e11b.start")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.start")
  Camera.Focus("anchorage", 120)

  Mission.Timer("castoff", CAST_OFF, CastOff, "e11b.timer.castoff")
  Mission.Timer("spent", SPENT, RaidSpent, "e11b.timer.spent")
  Trigger.AfterDelay(600, StrandHint)
  -- the Great Dirigibles fly about 2800 ticks from the north edge to the anchorage; the lane flights start from the south edge, 7 cells from the lane (about 250 ticks),
  -- and the homeward half needs about 200 ticks to reach the open sea after the clock: they are launched so that they reach the lane (in reach of the shore defences) a few hundred ticks before and just as the tankers sail
  Trigger.AfterDelay(2400, RaidOne)
  Trigger.AfterDelay(6600, RaidTwo)
  Trigger.AfterDelay(6900, RaidThree)
  if Mission.Difficulty() >= 4 then Trigger.AfterDelay(5400, RaidFour) end
  Trigger.Every(20, Poll)
end

function Afloat(tags)
  local n = 0
  for i, tag in ipairs(tags) do
    if Actor.Alive(tag) then n = n + 1 end
  end
  return n
end

-- One poll covers every lose check and the objective checks.
function Poll()
  if state.phase == "done" then return end
  if Actor.Count(0, "exp_landing_depot") == 0 then
    Fail("e11b.lost.depot")
    return
  end
  if not state.homeDone and Afloat(HOME) < 2 then
    Fail("e11b.lost.home")
    return
  end
  if Afloat(STAY) < 2 then
    Fail("e11b.lost.stay")
    return
  end
  if state.phase == "sailing" then
    CheckHome()
  end
  CheckWin()
end

function Fail(key)
  state.phase = "done"
  Mission.TimerCancel("castoff")
  Mission.TimerCancel("spent")
  Objective.Fail("hold")
  Media.MessageKey(key)
  Mission.Lose(0)
end

-- The Commissioner on the radio: a hint of the telex tray, never what is in it.
function StrandHint()
  if state.phase ~= "loading" then return end
  Media.MessageKey("e11b.hint")
  Dialogue.Say(SPEAKER, SPEAKER, "e11b.radio.strand")
end

-- Wave strength follows the difficulty tier (1..5); tier 3 is the baseline. Never cash or vision (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The dirigible raid: Great Dirigibles (radiation bombs) down the east coast from the north; from tier 3 a Dirigible leads. aim is a zone tag (the anchorage or the sailing lane).
function Raid(size, lead, edge, aim)
  local types = {}
  for i = 1, lead do types[#types + 1] = "dir_dirigible" end
  for i = 1, size do types[#types + 1] = "dir_great_dirigible" end
  if #types == 0 then return end
  local tags = Reinforce.Edge(1, types, edge, Map.Center(aim))
  for i, tag in pairs(tags) do
    state.waveTags[#state.waveTags + 1] = tag
  end
  state.waves = state.waves + 1
end

function RaidOne()
  if state.phase == "done" then return end
  Media.MessageKey("e11b.raid1")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.raid1")
  Camera.Focus("anchorage", 120)
  Raid(Pick({ 2, 3, 4, 4, 4 }), Pick({ 0, 0, 1, 1, 1 }), AIR_EDGE, "anchorage")
end

function RaidTwo()
  if state.phase == "done" then return end
  Media.MessageKey("e11b.raid2")
  Dialogue.Say(SPEAKER, SPEAKER, "e11b.radio.raid2")
  Raid(Pick({ 1, 1, 1, 1, 1 }), Pick({ 0, 0, 0, 0, 0 }), AIR_EDGE_LANE, "lane")
end

function RaidThree()
  if state.phase == "done" then return end
  Media.MessageKey("e11b.raid3")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.raid3")
  Raid(Pick({ 0, 1, 1, 1, 1 }), Pick({ 0, 0, 0, 1, 1 }), AIR_EDGE_LANE, "lane")
end

-- Tiers 4-5: one more flight while the homeward half is still in the lane.
function RaidFour()
  if state.phase == "done" then return end
  Media.MessageKey("e11b.raid4")
  Dialogue.Say(SPEAKER, SPEAKER, "e11b.radio.raid4")
  Raid(Pick({ 0, 0, 0, 2, 10 }), 0, AIR_EDGE_2, "anchorage")
end

-- The clock ends: the homeward half casts off and sails for the open sea off the south-east corner.
function CastOff()
  if state.phase ~= "loading" then return end
  state.phase = "sailing"
  Media.MessageKey("e11b.castoff")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.castoff")
  Camera.Focus("anchorage", 120)
  for i, tag in ipairs(HOME) do
    if Actor.Alive(tag) then Actor.Order(tag, "move", SAIL_TO) end
  end
end

-- Home is made when at least two homeward tankers lie in the open sea and every homeward tanker still afloat is there.
function CheckHome()
  local there = Actor.CountInZone("open_sea", 0, "exp_supply_tender")
  local afloat = Afloat(HOME)
  if there < 2 or there < afloat then return end
  if not state.homeDone then
    state.homeDone = true
    Objective.Complete("home")
    Media.MessageKey("e11b.home")
    Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.home")
  end
  if afloat >= 3 then
    Objective.Reveal("full")
    Objective.Complete("full")
  end
end

-- The raid is spent: the stay half was held.
function RaidSpent()
  if state.phase == "done" then return end
  state.spent = true
  Objective.Complete("hold")
  Media.MessageKey("e11b.spent")
  Dialogue.Say(SPEAKER, SPEAKER, "e11b.radio.spent")
end

function CheckWin()
  if state.phase == "done" or not state.spent then return end
  if not Mission.AllPrimaryDone() then return end
  state.phase = "done"
  Media.MessageKey("e11b.win")
  Dialogue.Say(ALDERSEY, ALDERSEY, "e11b.radio.win")
  Mission.Win(0)
end
