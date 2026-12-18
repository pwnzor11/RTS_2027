-- Expedition 08b: Listen (schema 2, S53 C-03; alternative B of the exp_08 slot, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) by telex.
-- What the mast carries is never written here (PENDING Q-C03-1: the Archive records it later; the lead decides). Larkin is not heard: the receivers hear her, the player does not.
-- No base: five Glide Tanks and a Survey Hover go up the river to the Directorate broadcast mast, as in exp_08. Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions,
-- script data lives in the global `state`.
-- Shape: up the river -> the valley (Directorate picket) -> the plateau -> clear the garrison; a pair of Pioneers lands and one walks into the mast: it is SEIZED (the mast is placed neutral, so the
-- tanks leave it alone and an engineer takes it whole) -> hold the plateau against four counter-attack columns while the receivers run the listening count (it advances only while the hover
-- stands on the pad). Destroying the mast loses the mission.
-- Player.KeepAlive keeps the Directorate in the game, so only this script ends the mission. Pressure scales by unit count only (D-061).

local SPEAKER = "leader_exp_strand"
local VALLEY = { x = 14, y = 36 }
local PLATEAU = { x = 14, y = 24 }
local LANDINGS = 3          -- pairs of Pioneers the Office will land if they are lost
local LANDING = { x = 13, y = 14 }   -- on the clean pad beside the mast (the plateau south of it carries the garrison's fallout, which kills foot soldiers)
local LISTEN_TICKS = 3000     -- the listening count (150 seconds on the pad)
local UNARMED_TICKS = 600   -- ticks with nothing armed left but the hover before the raid is lost
local GARRISON = { "dir_rocket_nest", "dir_pillbox", "dir_rad_mortar", "dir_conscript", "dir_ashthrower", "dir_volunteer" }

function OnInit()
  state.over = false
  state.met = false
  state.seized = false
  state.landed = 0
  state.listen = 0
  state.quarter = 0
  state.relief = 0
  state.counter = 0
  state.unarmed = 0

  Objective.Add("plateau", "e8b.obj.plateau", true)
  Objective.Add("seize", "e8b.obj.seize", true)
  Objective.Add("listen", "e8b.obj.listen", true)
  Objective.SetTarget("plateau", "mast_plateau")
  Objective.SetTarget("seize", "mast_pad")
  Objective.SetTarget("listen", "mast_pad")

  Media.MessageKey("e8b.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.start")
  Camera.Focus("river_mouth", 120)

  -- the Directorate stays a team for the whole mission (Player.KeepAlive, S47), whatever happens to its units
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "mast_guard")
  -- the garrison: extra troops on the plateau and a picket in the valley (counts follow the tier, D-061); lighter than exp_08's at tiers 4 and 5, because here the party must clear the plateau, not just break the mast
  Actor.CreateGroup(Squad(Pick({ 1, 2, 3, 5, 8 }), Pick({ 0, 0, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 2 })), 1, { x = 15, y = 18 })
  Actor.CreateGroup(Squad(Pick({ 2, 3, 4, 6, 8 }), Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 1 })), 1, VALLEY)
  MastExtras()

  Mission.Timer("cells", Pick({ 13200, 12600, 12000, 11400, 10800 }), CellsDry, "e8b.timer.cells")
  Mission.Timer("relief", Pick({ 3600, 3300, 3000, 2800, 2600 }), Relief, "e8b.timer.relief")
  Trigger.OnEnter("valley", 0, ValleyMet)
  Trigger.OnEnter("mast_plateau", 0, PlateauReached)
  Trigger.OnDestroyed("mast", MastLost)
  -- no base: the sim will not end the mission when the party dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, PartyLost)
  Trigger.Every(10, Poll)
end

-- Tier 5 would add rocket nests and pillboxes on the plateau in exp_08; here the table is zero (the party must clear the plateau). Unit count only (D-061).
function MastExtras()
  local n = Pick({ 0, 0, 0, 0, 0 })
  local cells = { { x = 12, y = 19 }, { x = 18, y = 19 }, { x = 9, y = 17 }, { x = 21, y = 17 }, { x = 14, y = 20 }, { x = 16, y = 20 }, { x = 11, y = 12 }, { x = 18, y = 11 } }
  for i = 1, n do
    local kind = "dir_rocket_nest"
    if i % 2 == 0 then kind = "dir_pillbox" end
    Actor.Create(kind, 1, cells[i])
  end
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Squad(conscripts, ashthrowers, volunteers)
  local types = {}
  for i = 1, conscripts do types[#types + 1] = "dir_conscript" end
  for i = 1, ashthrowers do types[#types + 1] = "dir_ashthrower" end
  for i = 1, volunteers do types[#types + 1] = "dir_volunteer" end
  return types
end

-- First sight of the valley: the first Directorate the fleet has met.
function ValleyMet()
  if state.over or state.met then return end
  state.met = true
  Media.MessageKey("e8b.met")
  Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.met")
end

function PlateauReached()
  if state.over or Objective.Status("plateau") ~= "active" then return end
  state.met = true
  Objective.Complete("plateau")
  Media.MessageKey("e8b.plateau")
  Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.plateau")
  Camera.Focus("mast_guard", 120)
end

-- Armed Directorate pieces still standing inside the mast's guard zone (the mast and its vent do not count).
function GarrisonLeft()
  local n = 0
  for i = 1, #GARRISON do n = n + Actor.CountInZone("mast_guard", 1, GARRISON[i]) end
  return n
end

-- A pair of Pioneers lands on the pad beside the mast (the Office's hover lander) once the garrison is cleared, and again if both are lost before the mast is taken.
function LandPioneers()
  state.landed = state.landed + 1
  Actor.Create("exp_pioneer", 0, LANDING)
  Actor.Create("exp_pioneer", 0, { x = LANDING.x + 3, y = LANDING.y })
  Media.MessageKey("e8b.landed")
  if state.landed == 1 then Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.landed") end
end

-- The Directorate's relief column before the seizure: troops from the west edge to the valley, then onward to the plateau, by tier (as exp_08).
function Relief()
  if state.over or state.seized then return end
  state.relief = state.relief + 1
  Media.MessageKey("e8b.relief")
  local target = VALLEY
  if state.relief > 1 then target = PLATEAU end
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 5, 6, 8 }), Pick({ 0, 1, 1, 2, 3 }), Pick({ 0, 0, 0, 1, 1 })), "spawn_w", target)
  if state.relief == 1 then
    Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.relief")
    Mission.Timer("relief2", Pick({ 2400, 2200, 2000, 1900, 1800 }), Relief, "e8b.timer.relief")
  end
end

-- One counter-attack column after the seizure: troops from the west edge straight to the pad (they attack what they meet), by tier.
function Counter()
  if state.over then return end
  state.counter = state.counter + 1
  Media.MessageKey("e8b.counter")
  if state.counter == 1 then Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.counter") end
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 5, 5, 6 }), Pick({ 0, 1, 1, 2, 2 }), Pick({ 0, 0, 0, 1, 1 })), "spawn_w", Map.Center("mast_pad"))
end

function Poll()
  if state.over then return end
  if not Actor.Alive("survey") then Fail("e8b.lost.hover", "listen") return end
  -- S67 W3 (#42): the unarmed hover alone is not a party: with no Glide Tank and no Pioneer left (and no landing coming) the raid is over after 30 seconds
  local landing = not state.seized and Objective.Status("plateau") == "completed" and state.landed < LANDINGS and GarrisonLeft() == 0
  if Actor.Count(0, "exp_glide_tank") == 0 and Actor.Count(0, "exp_pioneer") == 0 and not landing then
    state.unarmed = state.unarmed + 10
    if state.unarmed >= UNARMED_TICKS then Fail("e8b.lost.party", "listen") return end
  else
    state.unarmed = 0
  end
  if not state.seized then
    if Actor.Count(0, "dir_mast") > 0 then Seized() return end
    if Objective.Status("plateau") == "completed" and state.landed < LANDINGS and GarrisonLeft() == 0 and Actor.Count(0, "exp_pioneer") == 0 then LandPioneers() end
    return
  end
  -- listening: the count advances only while the Survey Hover stands on the pad
  if Actor.CountInZone("mast_pad", 0, "exp_survey_hover") > 0 then
    state.listen = state.listen + 10
    local q = math.floor(state.listen * 4 / LISTEN_TICKS)
    if q > state.quarter and q < 4 then
      state.quarter = q
      Media.MessageKey("e8b.quarter")
    end
    if state.listen >= LISTEN_TICKS then Heard() end
  end
end

-- The mast is ours: the receivers start the count and the Directorate answers.
function Seized()
  if state.over or state.seized then return end
  state.seized = true
  Objective.Complete("seize")
  Mission.TimerCancel("relief")
  Mission.TimerCancel("relief2")
  Media.MessageKey("e8b.seized")
  Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.seized")
  Objective.SetTarget("listen", "mast_pad")
  Trigger.AfterDelay(Pick({ 400, 400, 300, 300, 300 }), Counter)
  Trigger.AfterDelay(Pick({ 1100, 1000, 900, 900, 800 }), Counter)
  Trigger.AfterDelay(Pick({ 1800, 1700, 1500, 1500, 1300 }), Counter)
  Trigger.AfterDelay(Pick({ 2400, 2300, 2100, 2100, 1800 }), Counter)
end

function Heard()
  if state.over then return end
  state.over = true
  Objective.Complete("listen")
  Mission.TimerCancel("cells")
  Media.MessageKey("e8b.win")
  Dialogue.Say(SPEAKER, SPEAKER, "e8b.radio.win")
  Camera.Focus("mast_pad", 120)
  Mission.Win(0)
end

function Fail(key, objective)
  state.over = true
  Mission.TimerCancel("cells")
  Mission.TimerCancel("relief")
  Mission.TimerCancel("relief2")
  Objective.Fail(objective)
  Media.MessageKey(key)
  Mission.Lose(0)
end

-- the mast fell (to either side): there is nothing left to listen to
function MastLost()
  if state.over then return end
  if state.seized then Fail("e8b.lost.mast", "listen") else Fail("e8b.lost.mast", "seize") end
end

function CellsDry()
  if state.over then return end
  Fail("e8b.lost.cells", "listen")
end

function PartyLost()
  if state.over then return end
  Fail("e8b.lost.party", "listen")
end
