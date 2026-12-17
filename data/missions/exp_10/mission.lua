-- Expedition 10: The Sealed Depot (schema 2, S49 C-12 wave A, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand) by telex;
-- Dr. Roque speaks two lines (he asks for sound cores and does not say why). No base: the party is all there is.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Shape: cross the dunes to the launch site, blow the depot hatch (Divers), hold the hall while the stock is carried out, and be back on the south beach before the launch leaves.

local SPEAKER = "leader_exp_strand"
local ROQUE = "leader_exp_roque"

function OnInit()
  state.reached = false
  state.open = false
  state.loaded = false
  state.loading = 0
  state.over = false
  state.sealedWarned = false
  state.cores = false

  Objective.Add("reach", "e10.obj.reach", true)
  Objective.Add("breach", "e10.obj.breach", true)
  Objective.Add("stock", "e10.obj.stock", true)
  Objective.Add("out", "e10.obj.out", true)
  Objective.AddHidden("cores", "e10.obj.cores", false)
  Objective.SetTarget("reach", "depot_door")
  Objective.SetTarget("breach", "depot_door")
  Objective.SetTarget("stock", "depot_hall")
  Objective.SetTarget("out", "landing")
  Objective.SetTarget("cores", "gantry")

  Media.MessageKey("e10.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.start")
  Dialogue.Say(ROQUE, ROQUE, "e10.radio.roque")
  Camera.Focus("landing", 120)

  -- the garrison stays a team for the whole mission (Player.KeepAlive, S47), whatever happens to its units
  Player.KeepAlive(1, true)
  -- the guard on the launch site and a picket on the dunes (counts follow the tier, D-061)
  Actor.CreateGroup(Squad(Pick({ 3, 4, 6, 10, 16 }), Pick({ 0, 1, 2, 5, 9 }), Pick({ 0, 0, 0, 2, 4 })), 1, { x = 66, y = 69 })
  Actor.CreateGroup(Squad(Pick({ 2, 3, 4, 7, 11 }), Pick({ 0, 0, 1, 3, 5 }), 0), 1, { x = 61, y = 64 })
  Actor.CreateGroup(Squad(Pick({ 1, 2, 2, 3, 4 }), 0, 0), 1, { x = 54, y = 74 })

  Mission.Timer("launch", 7200, LaunchLeft, "e10.timer.launch")
  Trigger.OnEnter("launch_site", 0, SiteReached)
  Trigger.OnEnter("depot_hall", 0, HallEntered)
  Trigger.OnEnter("gantry", 0, GantryFound)
  Trigger.OnDestroyed("hatch", HatchBlown)
  -- no base: the sim will not end the mission when the party dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, PartyLost)
  Trigger.AfterDelay(2400, WatchOne)
  Trigger.Every(10, Poll)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Squad(riflemen, rocketeers, jeeps)
  local types = {}
  for i = 1, riflemen do types[#types + 1] = "auth_rifleman" end
  for i = 1, rocketeers do types[#types + 1] = "auth_rocketeer" end
  for i = 1, jeeps do types[#types + 1] = "auth_jeep" end
  return types
end

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

function SiteReached()
  if state.over or state.reached then return end
  state.reached = true
  Objective.Complete("reach")
  Media.MessageKey("e10.site")
  Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.site")
end

function HallEntered()
  if state.over or state.open or state.sealedWarned then return end
  state.sealedWarned = true
  Media.MessageKey("e10.sealed")
end

function GantryFound()
  if state.over or state.cores then return end
  state.cores = true
  Objective.Reveal("cores")
  Objective.Complete("cores")
  Media.MessageKey("e10.cores")
  Dialogue.Say(ROQUE, ROQUE, "e10.radio.cores")
end

-- The hatch is down: the hall is open, the garrison's reserve comes down from the north and the loading clock starts when the party stands in the hall.
function HatchBlown()
  if state.over then return end
  state.open = true
  if not state.reached then
    state.reached = true
    Objective.Complete("reach")
  end
  Objective.Complete("breach")
  Media.MessageKey("e10.open")
  Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.open")
  Reinforce.Zone(1, Squad(Pick({ 2, 3, 5, 9, 14 }), Pick({ 0, 1, 2, 4, 7 }), Pick({ 0, 0, 1, 2, 3 })), "reserve", Map.Center("depot_hall"))
end

function WatchOne()
  if state.over then return end
  Media.MessageKey("e10.watch")
  Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.watch")
  Reinforce.Zone(1, Squad(Pick({ 2, 3, 4, 7, 10 }), Pick({ 0, 0, 1, 3, 5 }), 0), "dunes_w", Map.Center("landing"))
end

-- Two steps share one poll: the hall is held until the stock is loaded (300 ticks with someone standing in it), then the party runs for the beach.
function Poll()
  if state.over then return end
  if state.open and not state.loaded and Actor.CountInZone("depot_hall", 0) > 0 then
    state.loading = state.loading + 10
    if state.loading >= 300 then
      state.loaded = true
      Objective.Complete("stock")
      Media.MessageKey("e10.loaded")
      Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.loaded")
      Reinforce.Zone(1, Squad(Pick({ 2, 3, 4, 8, 12 }), Pick({ 0, 1, 1, 3, 6 }), Pick({ 0, 0, 1, 2, 3 })), "dunes_w", Map.Center("landing"))
    end
  end
  -- the win needs at least three of the Ironbound that went up (seen off the beach) back on the beach (PT-23, PT-36)
  if state.loaded and IronBack() >= 3 then
    state.over = true
    Objective.Complete("out")
    Media.MessageKey("e10.win")
    Dialogue.Say(SPEAKER, SPEAKER, "e10.radio.win")
    Mission.TimerCancel("launch")
    Mission.Win(0)
  end
end

-- Ironbound Troopers (tags iron1..iron4) that went up the dunes and are now back on the south beach. A trooper is marked as soon as it
-- is seen off the beach, so the squad that never left does not count.
function IronBack()
  local back = 0
  for i = 1, 4 do
    local c = Actor.Cell("iron" .. i)
    if c ~= nil then
      if not InZone(c, "landing") then state["went" .. i] = true
      elseif state["went" .. i] then back = back + 1 end
    end
  end
  return back
end

function Fail(key)
  state.over = true
  Mission.TimerCancel("launch")
  if state.loaded then Objective.Fail("out")
  elseif state.open then Objective.Fail("stock")
  else Objective.Fail("breach") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function LaunchLeft()
  if state.over then return end
  Fail("e10.lost.launch")
end

function PartyLost()
  if state.over then return end
  Fail("e10.lost.party")
end
