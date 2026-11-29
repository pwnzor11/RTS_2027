-- Authority 10: Tern Point (schema 2, S49 C-12, design 22 section 3.1). Hero on the radio: Brigadier Wrenfield (she goes in person); Pell by teletype.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: the beach base is up; break the three Left Behind camps on the sidings and the Directorate salvage post on the platform before the visible
-- salvage-barge clock runs out. Hidden bonus: the platform ledger (the names list) in the platform office at the south end.
-- Pressure is unit counts and the AI tier only (D-061): guards at every target, two raids on the yard, a sortie when the first camp falls.

local SPEAKER = "leader_auth_wrenfield"
local PELL = "leader_auth_pell"

function OnInit()
  state.over = false
  state.camps = 3
  state.posts = 2
  state.sortie = false
  state.hint = false
  state.ledger = false
  state.airfield = false
  state.howitzer = false

  Objective.Add("camps", "a10.obj.camps", true)
  Objective.Add("post", "a10.obj.post", true)
  Objective.Add("yard", "a10.obj.yard", true)
  Objective.AddHidden("ledger", "a10.obj.ledger", false)
  Objective.SetTarget("camps", "camp_c")
  Objective.SetTarget("ledger", "ledger")
  Objective.SetTarget("post", "salv_a")
  Objective.SetTarget("yard", "yard")
  Media.MessageKey("a10.start")
  Dialogue.Say(PELL, PELL, "a10.radio.pell")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.start")
  Camera.Focus("yard", 120)

  -- both enemy teams stay in the game whatever happens to their buildings; only this script ends the mission (Player.KeepAlive, S47 C-06)
  Player.KeepAlive(1, true)
  Player.KeepAlive(2, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "platform")
  Guards()

  Mission.Timer("barge", 16000, BargeLeaves, "a10.timer.barge")
  Trigger.AfterDelay(Pick({ 5400, 5400, 4800, 3800, 2500 }), RaidNorth)
  Trigger.AfterDelay(Pick({ 10200, 9600, 8600, 7000, 4800 }), RaidEast)
  if Mission.Difficulty() >= 4 then
    Trigger.AfterDelay(Pick({ 0, 0, 0, 8600, 4000 }), RaidLast)
  end
  Trigger.Every(40, CheckBuild)
  Trigger.OnEnter("ledger", 0, LedgerFound)
  Trigger.OnDestroyed("yard", YardLost)
  Trigger.OnDestroyed("camp_a", CampDown)
  Trigger.OnDestroyed("camp_b", CampDown)
  Trigger.OnDestroyed("camp_c", CampDown)
  Trigger.OnDestroyed("salv_a", PostDown)
  Trigger.OnDestroyed("salv_b", PostDown)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function DirSquad(conscripts, ashthrowers, sappers)
  local types = {}
  for i = 1, conscripts do types[#types + 1] = "dir_conscript" end
  for i = 1, ashthrowers do types[#types + 1] = "dir_ashthrower" end
  for i = 1, sappers do types[#types + 1] = "dir_sapper" end
  return types
end

function LbSquad(scavengers, runners, slingers)
  local types = {}
  for i = 1, scavengers do types[#types + 1] = "lb_scavenger" end
  for i = 1, runners do types[#types + 1] = "lb_hook_runner" end
  for i = 1, slingers do types[#types + 1] = "lb_slinger" end
  return types
end

-- the garrison: a band and spike nests at each camp, a squad on each salvage building and pillboxes on the platform (fewer at low tiers)
function Guards()
  local camps = { "camp_a", "camp_b", "camp_c" }
  for i, tag in ipairs(camps) do
    Actor.CreateGroup(LbSquad(Pick({ 2, 2, 3, 6, 14 }), Pick({ 0, 1, 1, 4, 9 }), Pick({ 0, 0, 1, 3, 9 })), 2, Actor.Cell(tag))
  end
  local nests = {
    { { x = 57, y = 35 }, { x = 55, y = 35 }, { x = 59, y = 36 } },
    { { x = 61, y = 41 }, { x = 57, y = 42 }, { x = 55, y = 41 } },
    { { x = 51, y = 45 }, { x = 54, y = 45 }, { x = 53, y = 46 } },
  }
  for i = 1, 3 do
    for j = 1, Pick({ 1, 1, 2, 2, 3 }) do
      Actor.Create("lb_spike_nest", 2, nests[i][j])
    end
  end
  for i, tag in ipairs({ "salv_a", "salv_b" }) do
    Actor.CreateGroup(DirSquad(Pick({ 2, 3, 4, 7, 23 }), Pick({ 0, 0, 1, 4, 9 }), 0), 1, Actor.Cell(tag))
  end
  local spots = { { x = 51, y = 55 }, { x = 54, y = 51 }, { x = 54, y = 57 } }
  for i = 1, Pick({ 0, 1, 1, 2, 3 }) do
    Actor.Create("dir_pillbox", 1, spots[i])
  end
end

-- the raiders come down the coast road from the north and go for the yard while the army is at the railhead
function RaidNorth()
  if state.over then return end
  Media.MessageKey("a10.raid1")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.raid1")
  Reinforce.Zone(2, LbSquad(Pick({ 3, 4, 5, 9, 16 }), Pick({ 2, 2, 3, 6, 10 }), Pick({ 0, 0, 1, 3, 6 })), "spawn_n", Map.Center("home"))
end

function RaidEast()
  if state.over then return end
  Media.MessageKey("a10.raid2")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.raid2")
  Reinforce.Zone(1, DirSquad(Pick({ 4, 5, 7, 12, 18 }), Pick({ 0, 1, 2, 3, 6 }), Pick({ 0, 0, 1, 2, 4 })), "spawn_e", Map.Center("home"))
end

-- tiers 4 and 5 only: a last band comes down the coast road behind the first (anti-armour heavy)
function RaidLast()
  if state.over then return end
  Media.MessageKey("a10.raid3")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.raid3")
  Reinforce.Zone(2, LbSquad(Pick({ 0, 0, 0, 8, 12 }), Pick({ 0, 0, 0, 5, 8 }), Pick({ 0, 0, 0, 5, 9 })), "spawn_n", Map.Center("home"))
end

-- when the first camp falls the bands call up a column from the east edge onto the railhead
function Sortie()
  if state.over or state.sortie then return end
  state.sortie = true
  Media.MessageKey("a10.sortie")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.sortie")
  Reinforce.Zone(2, LbSquad(Pick({ 3, 4, 6, 10, 14 }), Pick({ 1, 2, 2, 4, 6 }), Pick({ 0, 0, 1, 3, 5 })), "spawn_e", Map.Center("railhead"))
end

-- the build beats: the first howitzer and the airfield
function CheckBuild()
  if state.over then return end
  if not state.howitzer and Actor.Count(0, "auth_howitzer") >= 1 then
    state.howitzer = true
    Media.MessageKey("a10.howitzer")
    Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.howitzer")
  end
  if not state.airfield and Actor.Count(0, "auth_airfield") >= 1 then
    state.airfield = true
    Media.MessageKey("a10.airfield")
    Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.airfield")
  end
end

-- the HUD marker follows the first camp or post building still standing
function Retarget()
  for i, tag in ipairs({ "camp_c", "camp_b", "camp_a" }) do
    if Actor.Alive(tag) then Objective.SetTarget("camps", tag) break end
  end
  for i, tag in ipairs({ "salv_a", "salv_b" }) do
    if Actor.Alive(tag) then Objective.SetTarget("post", tag) break end
  end
end

function CampDown()
  if state.over then return end
  state.camps = state.camps - 1
  Media.MessageKey("a10.camp")
  if state.camps == 2 then
    Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.camp1")
    Trigger.AfterDelay(Pick({ 600, 600, 500, 400, 300 }), Sortie)
  end
  if state.camps <= 0 then Objective.Complete("camps") end
  Retarget()
  CheckWin()
end

function PostDown()
  if state.over then return end
  state.posts = state.posts - 1
  Media.MessageKey("a10.post")
  if not state.hint then
    state.hint = true
    Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.office")
  end
  if state.posts <= 0 then Objective.Complete("post") end
  Retarget()
  CheckWin()
end

-- the platform office at the south end: any Authority unit that gets in finds the ledger
function LedgerFound()
  if state.over or state.ledger then return end
  state.ledger = true
  Objective.Reveal("ledger")
  Objective.Complete("ledger")
  Player.AddCash(0, 500)
  Media.MessageKey("a10.ledger")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.ledger")
  Dialogue.Say(PELL, PELL, "a10.radio.pell.ledger")
end

function CheckWin()
  if state.camps > 0 or state.posts > 0 then return end
  state.over = true
  Mission.TimerCancel("barge")
  Objective.Complete("yard")
  Media.MessageKey("a10.win")
  Dialogue.Say(SPEAKER, SPEAKER, "a10.radio.win")
  Camera.Focus("platform", 120)
  Mission.Win(0)
end

function YardLost()
  if state.over then return end
  state.over = true
  Objective.Fail("yard")
  Media.MessageKey("a10.lost.yard")
  Mission.Lose(0)
end

function BargeLeaves()
  if state.over then return end
  state.over = true
  Media.MessageKey("a10.lost.barge")
  Mission.Lose(0)
end
