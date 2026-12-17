-- Expedition 07: Convoy Weather (schema 2, S49 C-12 wave A, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) by telex; one Authority net line.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- No base: four unarmed supply tenders, two destroyers and two launches. Flow: sail north along the west coast past the Directorate rocket crews on the cliffs (gate 1), round the Authority cape gun (gate 2),
-- and bring at least three tenders into the roads before the squall line arrives. Lose a second tender and the convoy is lost. Hidden bonus: silence the cape howitzers.
-- Enemy pressure is unit count only (D-061): extra rocket crews at the nests by tier, and a crew sortie when the convoy reaches the cape.

local SPEAKER = "leader_exp_strand"
local SEA_EDGE = { x = 3, y = 95 }
local ESCORT_DEST = { x = 4, y = 72 }
local SORTIE_DEST = { x = 9, y = 34 }

function OnInit()
  state.over = false
  state.cliffs = false
  state.cape = false
  state.reinforced = false
  state.sortie = false
  
  Objective.Add("cliffs", "e7.obj.cliffs", true)
  Objective.Add("cape", "e7.obj.cape", true)
  Objective.Add("harbour", "e7.obj.harbour", true)
  Objective.AddHidden("guns", "e7.obj.guns", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("cliffs", "cliffs_gate")
  Objective.SetTarget("cape", "cape_gate")
  Objective.SetTarget("harbour", "harbour")
  Objective.SetTarget("guns", "cape_battery")
  Media.MessageKey("e7.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e7.radio.start")
  Camera.Focus("convoy_start", 120)

  -- Both enemy teams stay in the game whatever happens to their units (Player.KeepAlive, S47): only this script ends the mission.
  Player.KeepAlive(1, true)
  Player.KeepAlive(2, true)
  NestExtras()

  Mission.Timer("squall", Pick({ 9000, 8400, 7800, 7200, 6600 }), Squall, "e7.timer.squall")
  Trigger.Every(20, Poll)
  -- no base: the sim will not end the mission when the squadron dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, SquadronLost)
end

function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- Tiers 2 to 5 put more rocket crews on the cliffs (south group, then mid group) and, from tier 4, more guns on the cape. Unit count only.
function NestExtras()
  local south = { 57, 61, 65, 69, 58, 62, 66, 60, 56, 64 }
  local mid = { 40, 45, 48, 41, 46, 36, 39, 44 }
  local n = Pick({ 0, 2, 4, 7, 10 })
  for i = 1, n do
    Actor.Create("dir_rocket_truck", 2, { x = 10, y = south[i] })
  end
  local m = Pick({ 0, 1, 3, 5, 8 })
  for i = 1, m do
    Actor.Create("dir_rocket_truck", 2, { x = 9, y = mid[i] })
  end
  local guns = { 23, 32, 22 }
  local g = Pick({ 0, 0, 0, 1, 2 })
  for i = 1, g do
    Actor.Create("auth_howitzer", 1, { x = 9, y = guns[i] })
  end
  local turrets = { { x = 9, y = 26 }, { x = 9, y = 30 } }
  local u = Pick({ 0, 0, 0, 1, 2 })
  for i = 1, u do
    Actor.Create("auth_turret", 1, turrets[i])
  end
end

-- One poll covers every lose check, the gates, the bonus and the win check.
function Poll()
  if state.over then return end
  local tenders = Actor.Count(0, "exp_supply_tender")
  if tenders < 3 then
    Fail("e7.lost.tenders")
    return
  end
  CheckCliffs()
  CheckCape()
  CheckGuns()
  CheckHarbour(tenders)
  CheckWin()
end

function Fail(key)
  state.over = true
  Mission.TimerCancel("squall")
  Media.MessageKey(key)
  Mission.Lose(0)
end

function SquadronLost()
  if state.over then return end
  Fail("e7.lost.squadron")
end

function Squall()
  if state.over then return end
  Fail("e7.lost.squall")
end

-- D-422 (S67): a gate only counts when a warship is abreast with the tender (the convoy needs an escort: tenders sent north alone are not cleared).
function Escorted(zone)
  return Actor.CountInZone(zone, 0, "exp_destroyer") + Actor.CountInZone(zone, 0, "exp_launch") >= 1
end

-- Gate 1: the first tender abreast of the Directorate cliffs, with a warship beside it. A second destroyer and a launch come up from the south edge to join.
function CheckCliffs()
  if state.cliffs then return end
  if Actor.CountInZone("cliffs_gate", 0, "exp_supply_tender") >= 1 and Escorted("cliffs_gate") then
    state.cliffs = true
    Objective.Complete("cliffs")
    Media.MessageKey("e7.cliffs")
    Dialogue.Say(SPEAKER, SPEAKER, "e7.radio.cliffs")
    Camera.Focus("cliffs_gate", 100)
    if not state.reinforced then
      state.reinforced = true
      Reinforce.Naval(0, { "exp_destroyer", "exp_launch" }, SEA_EDGE, ESCORT_DEST)
    end
  end
end

-- Gate 2: the first tender abreast of the cape, with a warship beside it. The Authority net answers and a rocket crew column drives down to the shore.
function CheckCape()
  if state.cape or not state.cliffs then return end
  if Actor.CountInZone("cape_gate", 0, "exp_supply_tender") >= 1 and Escorted("cape_gate") then
    state.cape = true
    Objective.Complete("cape")
    Media.MessageKey("e7.cape")
    Dialogue.Say("leader_auth_wrenfield", "leader_auth_wrenfield", "e7.radio.wrenfield")
    Camera.Focus("cape_battery", 100)
    Sortie()
  end
end

function Sortie()
  if state.sortie then return end
  state.sortie = true
  local n = Pick({ 1, 2, 2, 3, 4 })
  local types = {}
  for i = 1, n do types[i] = "dir_rocket_truck" end
  Reinforce.Zone(2, types, "nests_mid", SORTIE_DEST)
  Media.MessageKey("e7.sortie")
end

-- Hidden bonus: every cape howitzer destroyed.
function CheckGuns()
  if Objective.Status("guns") ~= "active" then return end
  if Actor.Count(1, "auth_howitzer") == 0 then
    Objective.Reveal("guns")
    Objective.Complete("guns")
    Media.MessageKey("e7.guns")
    Dialogue.Say(SPEAKER, SPEAKER, "e7.radio.guns")
  end
end

-- The harbour is made when every tender still afloat (at least three) lies inside the roads.
function CheckHarbour(tenders)
  if Objective.Status("harbour") ~= "active" or not state.cape then return end
  if Actor.CountInZone("harbour", 0, "exp_supply_tender") >= tenders and Escorted("harbour") then
    Objective.Complete("harbour")
    Media.MessageKey("e7.harbour")
  end
end

function CheckWin()
  if not Mission.AllPrimaryDone() then return end
  state.over = true
  Mission.TimerCancel("squall")
  Dialogue.Say(SPEAKER, SPEAKER, "e7.radio.win")
  Media.MessageKey("e7.win")
  Mission.Win(0)
end
