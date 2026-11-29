-- Expedition 08: The Hum (schema 2, S49 C-12 wave B, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) by telex; Larkin (leader_dir_larkin) is heard on the mast.
-- No base: five Glide Tanks and a Survey Hover go up the river to the Directorate broadcast mast. Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: up the river past the ford and the pond -> the R2 river gap -> the valley (Directorate picket) -> the plateau -> destroy the mast. Hidden bonus: the Survey Hover listens at the foot of the mast before it falls.
-- C-03 main path: destroy the mast. Player.KeepAlive keeps the Directorate in the game, so only this script ends the mission. Pressure scales by unit count only (D-061).

local SPEAKER = "leader_exp_strand"
local LARKIN = "leader_dir_larkin"
local VALLEY = { x = 14, y = 36 }
local PLATEAU = { x = 14, y = 24 }

function OnInit()
  state.over = false
  state.met = false
  state.heard = false
  state.listen = 0
  state.listened = false
  state.relief = 0

  Objective.Add("plateau", "e8.obj.plateau", true)
  Objective.Add("mast", "e8.obj.mast", true)
  Objective.AddHidden("listen", "e8.obj.listen", false)
  Objective.SetTarget("plateau", "mast_plateau")
  Objective.SetTarget("mast", "mast_pad")
  Objective.SetTarget("listen", "mast_pad")

  Media.MessageKey("e8.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.start")
  Camera.Focus("river_mouth", 120)

  -- the Directorate stays a team for the whole mission (Player.KeepAlive, S47), whatever happens to its units
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "mast_guard")
  -- the garrison: extra troops on the plateau and a picket in the valley (counts follow the tier, D-061)
  Actor.CreateGroup(Squad(Pick({ 1, 3, 5, 12, 17 }), Pick({ 0, 0, 2, 5, 7 }), Pick({ 0, 0, 1, 3, 4 })), 1, { x = 15, y = 18 })
  Actor.CreateGroup(Squad(Pick({ 2, 3, 5, 11, 13 }), Pick({ 0, 1, 2, 5, 6 }), Pick({ 0, 0, 0, 2, 3 })), 1, VALLEY)
  MastExtras()

  Mission.Timer("cells", Pick({ 9600, 9000, 8400, 7800, 7200 }), CellsDry, "e8.timer.cells")
  Mission.Timer("relief", Pick({ 3600, 3300, 3000, 2200, 1000 }), Relief, "e8.timer.relief")
  Trigger.OnEnter("valley", 0, ValleyMet)
  Trigger.OnEnter("mast_plateau", 0, PlateauReached)
  Trigger.OnEnter("mast_guard", 0, MastHeard)
  Trigger.OnDestroyed("mast", MastDown)
  -- no base: the sim will not end the mission when the party dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, PartyLost)
  Trigger.Every(10, Poll)
end

-- Tiers 4 and 5 add rocket nests and pillboxes on the plateau. Unit count only (D-061).
function MastExtras()
  local n = Pick({ 0, 0, 0, 3, 4 })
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
  Media.MessageKey("e8.met")
  Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.met")
end

function PlateauReached()
  if state.over or Objective.Status("plateau") ~= "active" then return end
  state.met = true
  Objective.Complete("plateau")
  Media.MessageKey("e8.plateau")
  Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.plateau")
  Camera.Focus("mast_guard", 120)
end

-- Larkin is heard on the mast: a reassuring voice, a weather report and a lullaby in the middle of the order of the day.
function MastHeard()
  if state.over or state.heard then return end
  state.heard = true
  Media.MessageKey("e8.heard")
  Dialogue.Say(LARKIN, LARKIN, "e8.radio.larkin")
  Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.heard")
end

-- The Directorate's relief column: troops from the west edge to the valley, then onward to the plateau, by tier.
function Relief()
  if state.over then return end
  state.relief = state.relief + 1
  Media.MessageKey("e8.relief")
  local target = VALLEY
  if state.relief > 1 then target = PLATEAU end
  Reinforce.Zone(1, Squad(Pick({ 3, 4, 6, 12, 14 }), Pick({ 0, 1, 2, 5, 6 }), Pick({ 0, 0, 0, 3, 3 })), "spawn_w", target)
  if state.relief == 1 then
    Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.relief")
    Mission.Timer("relief2", Pick({ 2400, 2200, 2000, 1500, 800 }), Relief, "e8.timer.relief")
  end
end

-- The Survey Hover listens at the foot of the mast (hidden bonus): ten polls on the pad while the mast stands.
function Poll()
  if state.over or state.listened then return end
  if not Actor.Alive("survey") or not Actor.Alive("mast") then return end
  local c = Actor.Cell("survey")
  if c == nil then return end
  local z = Map.Zone("mast_pad")
  if c.x >= z.x0 and c.x <= z.x1 and c.y >= z.y0 and c.y <= z.y1 then
    state.listen = state.listen + 1
    if state.listen >= 10 then
      state.listened = true
      Objective.Reveal("listen")
      Objective.Complete("listen")
      Media.MessageKey("e8.listened")
      Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.listened")
    end
  end
end

function MastDown()
  if state.over then return end
  state.over = true
  if Objective.Status("plateau") == "active" then Objective.Complete("plateau") end
  Objective.Complete("mast")
  Mission.TimerCancel("cells")
  Mission.TimerCancel("relief")
  Mission.TimerCancel("relief2")
  Media.MessageKey("e8.win")
  Dialogue.Say(LARKIN, LARKIN, "e8.radio.larkin_end")
  Dialogue.Say(SPEAKER, SPEAKER, "e8.radio.win")
  Camera.Focus("mast_pad", 120)
  Mission.Win(0)
end

function Fail(key)
  state.over = true
  Mission.TimerCancel("cells")
  Mission.TimerCancel("relief")
  Mission.TimerCancel("relief2")
  Objective.Fail("mast")
  Media.MessageKey(key)
  Mission.Lose(0)
end

function CellsDry()
  if state.over then return end
  Fail("e8.lost.cells")
end

function PartyLost()
  if state.over then return end
  Fail("e8.lost.party")
end
