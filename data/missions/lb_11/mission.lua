-- Left Behind 11: The Ones Who Flew (schema 2, S49 C-12, design 22 section 3.3). Play position 10 (act 4), Glass Coast north shore. C-03 main path: take them back.
-- Hero on the radio: Jessup Calloway-Ross, war-captain. Cameo: Air Marshal Perpetua Kell (leader_exp_kell) on the Expedition net.
-- In summer an Expedition flight lifted people off a stranded rig. Calloway-Ross calls it theft (the story is told here only as rumour). Build-and-destroy:
-- 1. free the pen (the beacon's outer guard holds the taken), 2. bring four of them home, 3. break the Landing Beacon and the Flight Deck.
-- The Flight Deck sends gunship sorties at the camp until it is broken; the script grants the first rotors, kites and flak nets once the gunships are seen coming.
-- Hidden bonus: bring all six of the taken home.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Text: radio and messages come from locale.toml. Objective and timer labels are locale keys.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count and AI tier only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local KELL = "leader_exp_kell"
local GRANT_AT = 900         -- ticks until the Tinkers' plans for the air kit reach the camp
local LIFT = 14400           -- ticks until the flight lifts the taken off again (the visible clock)
local NEED_HOME = 4          -- the taken that must reach the camp
local TAKEN = 6              -- the taken in all (the hidden bonus is all six)
-- S73 [M23-05]: the walk home. Once in the camp a person is safe and walks on to a spot below the Mother Rig.
local CAMP_SPOTS = { { x = 26, y = 20 }, { x = 27, y = 20 }, { x = 28, y = 20 }, { x = 29, y = 20 }, { x = 30, y = 20 }, { x = 31, y = 20 } }
local REPORT_GAP = 100       -- ticks between two "n of six home" messages at the least
local WAIT_REMIND = 1200     -- ticks until one reminder if none of the freed has moved

function OnInit()
  state.freed = false
  state.takenTags = {}
  state.safe = {}
  state.lost = {}
  state.startCells = {}
  state.moving = false
  state.marker = ""
  state.reported = 0
  state.reportTick = 0
  state.homeAll = false
  state.beacon = false
  state.sorties = 0
  state.granted = false
  state.seenBase = false
  state.done = false
  state.rigGone = 0

  Objective.Add("pen", "l11.obj.pen", true)
  Objective.Add("home", "l11.obj.home", true)
  Objective.Add("beacon", "l11.obj.beacon", true)
  Objective.AddHidden("all", "l11.obj.all", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("pen", "pen")
  Objective.SetTarget("home", "home")
  Objective.SetTarget("beacon", "beacon")
  Objective.SetTarget("all", "home")
  Media.MessageKey("l11.start")
  Media.MessageKey("l11.supply")   -- S67 W3 (#54): the start force is already past the supply cap (Mother Rig only): say how to make room
  Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.start")

  Actor.CreateGroup(StartForce(), 0, { x = 36, y = 17 }, { formation = "box" })
  Camera.Focus("home", 160)

  -- the beacon is played by the built-in AI: it stays home to defend; the gunship sorties below are the pressure it sends (counts follow the tier)
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "base")
  Actor.CreateGroup(Marines(Pick({ 2, 3, 4, 6, 7 })), 1, { x = 52, y = 13 }, { formation = "box" })
  Actor.CreateGroup(Marines(Pick({ 3, 4, 5, 7, 9 })), 1, { x = 62, y = 13 }, { formation = "box" })
  if Pick({ 0, 0, 1, 1, 2 }) > 0 then Actor.CreateGroup(Gunships(Pick({ 0, 0, 1, 1, 2 })), 1, { x = 62, y = 21 }, { formation = "line" }) end

  Mission.Timer("lift", LIFT, FlightLifts, "l11.timer.lift")
  Trigger.AfterDelay(GRANT_AT, GrantAirKit)
  Trigger.AfterDelay(Pick({ 2400, 2400, 1800, 1500, 1200 }), Sortie)
  Trigger.AfterDelay(1800, HintRadio)
  Trigger.Every(20, CheckMission)
  Trigger.OnSeen("beacon", 0, BeaconSeen)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- The war band and the first Rolling Forts, as at the Platform. Cash is fixed by the mission, not the tier.
function StartForce()
  return { "lb_rolling_fort", "lb_rolling_fort", "lb_harpoon_wagon", "lb_harpoon_wagon", "lb_drifter_brute", "lb_drifter_brute",
           "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger", "lb_slinger",
           "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger", "lb_scavenger",
           "lb_hook_runner", "lb_hook_runner", "lb_hook_runner", "lb_tinker", "lb_buggy", "lb_buggy" }
end

function Marines(n)
  local types = {}
  for i = 1, n do types[#types + 1] = "exp_marine" end
  return types
end

function Gunships(n)
  local types = {}
  for i = 1, n do types[#types + 1] = "exp_gunship" end
  return types
end

-- Ticks between gunship sorties, by tier; and how many gunships a sortie has.
function SortieGap()
  local gaps = { 2800, 2500, 2100, 1900, 1500 }
  return gaps[Mission.Difficulty()]
end

function SortieSize()
  local sizes = { 1, 1, 2, 2, 3 }
  return sizes[Mission.Difficulty()]
end

function HintRadio()
  if state.done then return end
  if not state.freed then Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.hint") end
end

-- The first rotors, kites and flak nets: the Tinkers have the plans and the Rotor Pad is down (the reward of the mission, granted early).
function GrantAirKit()
  if state.done or state.granted then return end
  state.granted = true
  Tech.GrantMany(0, { "lb_rotor", "lb_kite", "lb_flak_net" })
  Media.MessageKey("l11.kit")
  Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.kit")
end

function BeaconSeen()
  if state.done or state.seenBase then return end
  state.seenBase = true
  Dialogue.Say(KELL, KELL, "l11.radio.kell")
end

-- A gunship sortie leaves the Flight Deck for the camp; the Flight Deck sends them until it is broken.
function Sortie()
  if state.done or not Actor.Alive("deck") then return end
  state.sorties = state.sorties + 1
  local tags = Actor.CreateGroup(Gunships(SortieSize()), 1, { x = 62, y = 21 }, { formation = "line", tagPrefix = "sortie" .. state.sorties .. "_" })
  for i, tag in pairs(tags) do Actor.Order(tag, "attackmove", Map.Center("home")) end
  if state.sorties == 1 then
    Media.MessageKey("l11.sortie")
    Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.sortie")
  end
  Trigger.AfterDelay(SortieGap(), Sortie)
end

-- The pen is ours when a unit stands in it and its guard is gone; the taken gather just outside it and wait for the word.
function PenFreed()
  state.freed = true
  Objective.Complete("pen")
  Mission.TimerCancel("lift")
  -- S67 W3 (#32): the freed wait until the player sends them (they used to walk home by themselves, so "home" and "all six" came free)
  -- S73: in one tidy group on the camp side of the pen, so one drag takes them all
  state.takenTags = Actor.CreateGroup(TakenTypes(), 0, Map.Center("gather"), { formation = "box", tagPrefix = "taken" })
  for i, tag in ipairs(state.takenTags) do state.startCells[i] = Actor.Cell(tag) end
  Camera.Focus("gather", 120)
  Media.MessageKey("l11.pen.free")
  Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.pen")
  Dialogue.Say(KELL, KELL, "l11.radio.kellpen")
  MarkTaken()
  Trigger.AfterDelay(WAIT_REMIND, WalkReminder)
end

function TakenTypes()
  local types = {}
  for i = 1, TAKEN do types[#types + 1] = "lb_scavenger" end
  return types
end

function InZone(cell, name)
  local z = Map.Zone(name)
  return cell.x >= z.x0 and cell.x <= z.x1 and cell.y >= z.y0 and cell.y <= z.y1
end

-- Who has reached the camp and who has died since the last look. Home is kept for good, per person.
function TrackTaken()
  for i, tag in ipairs(state.takenTags) do
    if not state.safe[i] and not state.lost[i] then
      local c = Actor.Cell(tag)
      if not Actor.Alive(tag) then
        state.lost[i] = true
        local alive = TakenCount()
        if alive >= 1 then Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.down" .. alive) end
      elseif c ~= nil then
        if InZone(c, "home") then
          state.safe[i] = true
          state.moving = true
          Actor.Order(tag, "move", CAMP_SPOTS[i])
        elseif Apart(c, state.startCells[i]) >= 2 then
          state.moving = true
        end
      end
    end
  end
end

function Apart(a, b)
  local dx, dy = a.x - b.x, a.y - b.y
  if dx < 0 then dx = -dx end
  if dy < 0 then dy = -dy end
  if dx > dy then return dx end
  return dy
end

-- How many of the taken are still counted (not lost), and how many of those are home.
function TakenCount()
  local alive, home = 0, 0
  for i, tag in ipairs(state.takenTags) do
    if not state.lost[i] then alive = alive + 1 end
    if state.safe[i] then home = home + 1 end
  end
  return alive, home
end

-- The "home" marker is on one of the freed until they set off, then on the camp.
function MarkTaken()
  local want = "home"
  if not state.moving then
    for i, tag in ipairs(state.takenTags) do
      if Actor.Alive(tag) then
        want = tag
        break
      end
    end
  end
  if want ~= state.marker then
    state.marker = want
    Objective.SetTarget("home", want)
  end
end

-- "n of six home", at most one message in REPORT_GAP ticks. The sixth has its own line.
function ReportHome(home)
  if home <= state.reported or home >= TAKEN or Mission.Tick() - state.reportTick < REPORT_GAP then return end
  state.reported = home
  state.reportTick = Mission.Tick()
  Media.MessageKey("l11.count" .. home)
end

function WalkReminder()
  if state.done or state.moving then return end
  Media.MessageKey("l11.wait")
end

function BeaconBroken()
  state.beacon = true
  Objective.Complete("beacon")
  Media.MessageKey("l11.beacon.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.beacon")
end

function CheckMission()
  if state.done then return end
  if Actor.Count(0, "lb_mother_rig") + Actor.CountPacked(0, "lb_mother_rig") == 0 then
    state.rigGone = state.rigGone + 1
    if state.rigGone >= 2 then return LoseMission("l11.lost.rig") end
  else
    state.rigGone = 0
  end
  if not state.freed and Actor.CountInZone("pen", 0) >= 1 and Actor.CountInZone("pen", 1) == 0
     and not Actor.Alive("pen_pb1") and not Actor.Alive("pen_pb2") then
    PenFreed()
  end
  if state.freed then
    TrackTaken()
    MarkTaken()
    local alive, home = TakenCount()
    if Objective.Status("home") == "active" then
      if home >= NEED_HOME then
        Objective.Complete("home")
        state.reportTick = Mission.Tick()   -- the count follows a little after this message
        Media.MessageKey("l11.home")
        Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.home")
      elseif alive < NEED_HOME then
        return LoseMission("l11.lost.taken")
      end
    end
    if not state.homeAll and home >= TAKEN then
      state.homeAll = true
      Objective.Reveal("all")
      Objective.Complete("all")
      Player.AddCash(0, 500)
      Media.MessageKey("l11.all")
      Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.all")
    end
    ReportHome(home)
  end
  if not state.beacon and not Actor.Alive("beacon") and not Actor.Alive("deck") then BeaconBroken() end
  if Mission.AllPrimaryDone() then WinMission() end
end

-- The flight lifts the taken off again before the pen is free: they are gone for good.
function FlightLifts()
  if state.done then return end
  LoseMission("l11.lost.time")
end

function LoseMission(key)
  state.done = true
  if Objective.Status("pen") == "active" then Objective.Fail("pen")
  elseif Objective.Status("home") == "active" then Objective.Fail("home")
  else Objective.Fail("beacon") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WinMission()
  state.done = true
  Media.MessageKey("l11.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l11.radio.win")
  Dialogue.Say(KELL, KELL, "l11.radio.kellwin")
  Camera.Focus("home", 120)
  Mission.Win(0)
end
