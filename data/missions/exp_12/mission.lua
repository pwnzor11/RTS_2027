-- Expedition 12: The River Mouth (schema 2, S49 C-12 wave B, design 22 section 3.4). Voice on the radio: Commissioner Strand (leader_exp_strand).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Flow: the cruisers shell the three cliff guns on the ridge (they fire only at what the team sees, and their own sight is 8: they must close to the edge of deep water) -> H-hour: two landing craft bring the Ironbound and marines
-- to the beach -> clear the garrison off the beach -> deploy the Command Ship -> raise a Pile House and a Billet under fire -> hold the beachhead until the timer runs out.
-- Player.KeepAlive keeps the Directorate team in the game, so only this script ends the mission. Pressure scales by unit count only (D-061).

local SPEAKER = "leader_exp_strand"
local SEA_EDGE = { x = 48, y = 95 }
local SHORE = { x = 48, y = 87 }
local HOLD = { x = 48, y = 82 }
-- S73 [M23-04b]: once the beach is clear the ship cannot wait at sea for ever. When the landing window closes it lands by itself.
local LANDING_CELL = { x = 49, y = 89 }
local LANDING_TICKS = 3600      -- 3:00
local LANDING_REMIND = 1200     -- 1:00 gone
local LANDING_LAST = 2700       -- 2:15 gone
local FLEET_WAITING = 6000      -- 5:00 from the start with the beach still held: one line, nothing more

function OnInit()
  state.phase = "sea"
  state.hhour = false
  state.hold = false
  state.waves = 0
  state.lowSent = false
  state.blockedSaid = -1

  Objective.Add("guns", "e12.obj.guns", true)
  Objective.Add("garrison", "e12.obj.garrison", true)
  Objective.Add("beachhead", "e12.obj.beachhead", true)
  Objective.Add("hold", "e12.obj.hold", true)
  Objective.AddHidden("quarter", "e12.obj.quarter", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("guns", "ridge")
  Objective.SetTarget("garrison", "landing")
  Objective.SetTarget("beachhead", "beachhead")
  Objective.SetTarget("hold", "beachhead")
  Objective.SetTarget("quarter", "old_quarter")
  -- S54 C-03 (D-359): the second destroyer and the second marine shipment sail with the fleet unless "The Homeward Half" (exp_11b) was the choice.
  -- Both cruisers stay: one alone cannot silence the three cliff guns (the guns sink it first), and the guns objective is the mission's gate.
  if Mission.Chose("exp_11b") then
    state.half = true
    Media.MessageKey("e12.half")
  else
    state.half = false
    Actor.Create("exp_destroyer", 0, { x = 52, y = 93 }, "destroyer2")
  end
  Media.MessageKey("e12.start")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.start")
  Camera.Focus("ridge", 120)

  -- the garrison stays home; the columns come from the script (unit count by tier, D-061)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "landing")
  Player.KeepAlive(1, true)
  GarrisonExtras()
  Mission.Timer("col1", Pick({ 4600, 4400, 4200, 3800, 3000 }), WaveOne, "e12.timer.col1")
  Trigger.OnEnter("old_quarter", 0, QuarterReached)
  Trigger.AfterDelay(FLEET_WAITING, FleetWaiting)
  Trigger.Every(20, Poll)
end

function FleetWaiting()
  if state.phase ~= "sea" or Objective.Status("garrison") ~= "active" then return end
  Media.MessageKey("e12.waiting")
end

function StartLandingWindow()
  Mission.Timer("landing", LANDING_TICKS, LandingDue, "e12.timer.landing")
  Trigger.AfterDelay(LANDING_REMIND, LandingReminder)
  Trigger.AfterDelay(LANDING_LAST, LandingLastCall)
end

function LandingReminder()
  if state.phase ~= "sea" then return end
  Media.MessageKey("e12.landing.remind")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.remind")
end

function LandingLastCall()
  if state.phase ~= "sea" then return end
  Media.MessageKey("e12.landing.last")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.last")
end

function LandingDue()
  if state.phase ~= "sea" then return end
  Media.MessageKey("e12.landing.auto")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.auto")
  Camera.Focus("flagship", 120)
  Trigger.Every(10, ForceLanding)
  ForceLanding()
end

-- From here the script holds the ship until it is ashore. A blocked beach is said at most every half minute and tried again.
function ForceLanding()
  if state.phase ~= "sea" or not Actor.Alive("flagship") then return end
  if Actor.Order("flagship", "deploy", LANDING_CELL) then return end
  if state.blockedSaid < 0 or Mission.Tick() - state.blockedSaid >= 600 then
    state.blockedSaid = Mission.Tick()
    Media.MessageKey("e12.landing.blocked")
  end
end

-- Tiers 3-5 add riflemen of the Directorate to the beach itself. Unit count only.
function GarrisonExtras()
  local n = Pick({ 0, 0, 2, 6, 9 })
  for i = 1, n do
    Actor.Create("dir_conscript", 1, { x = 40 + i * 2, y = 86 })
  end
end

function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

-- One poll covers every lose check, the objective checks and the win check.
function Poll()
  if state.phase == "done" then return end
  local depots = Actor.Count(0, "exp_landing_depot")
  if state.phase == "sea" then
    if depots >= 1 then
      Landed()
    elseif Actor.Count(0, "exp_command_ship") == 0 then
      Fail("e12.lost.ship")
      return
    end
  elseif depots == 0 then
    Fail("e12.lost.depot")
    return
  end
  CheckGuns()
  CheckGarrison()
  CheckBeachhead()
  CheckWin()
end

function Fail(key)
  state.phase = "done"
  Media.MessageKey(key)
  Mission.Lose(0)
end

-- The cliff guns are silent when no Rad Mortar of the Directorate stands. H-hour follows at once.
function CheckGuns()
  if Objective.Status("guns") ~= "active" then return end
  if Actor.Count(1, "dir_rad_mortar") == 0 then
    Objective.Complete("guns")
    Media.MessageKey("e12.guns")
    Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.guns")
    Camera.Focus("landing", 100)
    HHour()
  end
end

-- H-hour: the first landing craft carries the Ironbound and four marines, the second eight marines. They sail in from the south edge and beach on the landing.
function HHour()
  if state.hhour then return end
  state.hhour = true
  local first = { "exp_landing_craft" }
  for i = 1, 4 do first[#first + 1] = "exp_ironbound" end
  for i = 1, 4 do first[#first + 1] = "exp_marine" end
  Reinforce.Naval(0, first, SEA_EDGE, SHORE)
  local second = { "exp_landing_craft" }
  for i = 1, 8 do second[#second + 1] = "exp_marine" end
  Reinforce.Naval(0, second, { x = 44, y = 95 }, { x = 44, y = 87 })
  Media.MessageKey("e12.hhour")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.hhour")
end

-- The beach is cleared when nothing of the Directorate stands on the landing ground (the pillboxes count).
function CheckGarrison()
  if not state.hhour or Objective.Status("garrison") ~= "active" then return end
  if Actor.CountInZone("landing", 1) == 0 then
    Objective.Complete("garrison")
    Media.MessageKey("e12.garrison")
    Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.garrison")
    if state.phase == "sea" then StartLandingWindow() end
  end
end

-- The Command Ship has deployed: the depot stands. Shipments start and the columns are on their way.
function Landed()
  state.phase = "ashore"
  Mission.TimerCancel("landing")
  Media.MessageKey("e12.landed")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.landed")
  Camera.Focus("beachhead", 120)
  if not state.half then   -- S54 C-03 (D-359): the second marine shipment is one of the ships that sailed home
    Mission.Timer("ship2", 1200, ShipTwo, "e12.timer.ship2")
  end
  Trigger.AfterDelay(Pick({ 7000, 6800, 6400, 5600, 4200 }), WaveTwo)
end

function ShipTwo()
  if state.phase ~= "ashore" then return end
  Media.MessageKey("e12.ship2")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.ship2")
  local types = { "exp_landing_craft" }
  for i = 1, 6 do types[#types + 1] = "exp_marine" end
  Reinforce.Naval(0, types, SEA_EDGE, SHORE)
end

-- The beachhead is up when the depot, a Pile House and a Billet stand. The hold timer starts then.
function CheckBeachhead()
  if state.phase ~= "ashore" or Objective.Status("beachhead") ~= "active" then return end
  if Actor.Count(0, "exp_pile_house") >= 1 and Actor.Count(0, "exp_billet") >= 1 then
    Objective.Complete("beachhead")
    state.hold = true
    Media.MessageKey("e12.beachhead")
    Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.beachhead")
    Mission.Timer("hold", Pick({ 2400, 2600, 3000, 3600, 4600 }), HoldDone, "e12.timer.hold")
  end
end

function HoldDone()
  if state.phase ~= "ashore" or Objective.Status("hold") ~= "active" then return end
  Objective.Complete("hold")
  Media.MessageKey("e12.held")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.held")
end

function QuarterReached()
  if state.phase == "done" then return end
  if Objective.Status("quarter") == "active" then
    Objective.Reveal("quarter")
    Objective.Complete("quarter")
    Media.MessageKey("e12.quarter")
    Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.quarter")
  end
end

function CheckWin()
  if not Mission.AllPrimaryDone() then return end
  state.phase = "done"
  Media.MessageKey("e12.win")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.win")
  Mission.Win(0)
end

-- Directorate columns come down the road from the north to the beachhead.
function Wave(size)
  -- one call takes at most 32 type ids: big columns come in chunks of 20 conscripts and 10 ashthrowers
  while size > 0 do
    local n = math.min(size, 20)
    local types = {}
    for i = 1, n do types[#types + 1] = "dir_conscript" end
    for i = 1, math.floor(n / 2) do types[#types + 1] = "dir_ashthrower" end
    Reinforce.Zone(1, types, "road_n", HOLD)
    size = size - n
  end
  state.waves = state.waves + 1
end

function WaveOne()
  if state.phase == "done" then return end
  Media.MessageKey("e12.wave1")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.wave1")
  Camera.Focus("road_n", 120)
  Wave(Pick({ 4, 4, 5, 8, 12 }))
end

function WaveTwo()
  if state.phase == "done" then return end
  Media.MessageKey("e12.wave2")
  Dialogue.Say(SPEAKER, SPEAKER, "e12.radio.wave2")
  Wave(Pick({ 5, 6, 7, 11, 17 }))
  Trigger.AfterDelay(1500, WaveThree)
end

function WaveThree()
  if state.phase == "done" then return end
  Media.MessageKey("e12.wave3")
  Wave(Pick({ 4, 5, 6, 10, 15 }))
end
