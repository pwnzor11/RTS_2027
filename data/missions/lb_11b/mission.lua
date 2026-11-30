-- Left Behind 11b: Fleet Stores (schema 2, S53 C-03, design 22 section 3.3). Alternative B of the lb_11 slot, Glass Coast north shore. Raid: let them go, hit the fleet's stores.
-- Hero on the radio: Jessup Calloway-Ross, war-captain. Cameo: Air Marshal Perpetua Kell (leader_exp_kell) on the Expedition net.
-- What became of the people the flight lifted is not said here (the Left Behind do not chase it). Build-and-destroy against the beacon's stores:
-- 1. burn the four Provision Stores, 2. burn the two Tank Farms, before the fleet's tender restocks them (the visible clock).
-- The Flight Deck sends gunship sorties at the camp until the stores are gone; the script grants the first rotors, kites and flak nets on the field, as in lb_11.
-- Hidden bonus: break the Flight Deck as well.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- Pressure scales with Mission.Difficulty() (tier 1..5) by unit count and AI tier only; cash and vision never change (D-061).

local SPEAKER = "leader_lb_calloway_ross"
local KELL = "leader_exp_kell"
local GRANT_AT = 900         -- ticks until the Tinkers' plans for the air kit reach the camp
local TENDER = 14400         -- ticks until the fleet's tender restocks the stores (the visible clock)
local STORES = { "store1", "store2", "store3", "store4" }
local TANKS = { "tank1", "tank2" }

function OnInit()
  state.stores = false
  state.tanks = false
  state.deck = false
  state.burned = 0
  state.sorties = 0
  state.granted = false
  state.seenBase = false
  state.done = false
  state.rigGone = 0

  Objective.Add("stores", "l11b.obj.stores", true)
  Objective.Add("tanks", "l11b.obj.tanks", true)
  Objective.AddHidden("deck", "l11b.obj.deck", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("stores", "dump_n")
  Objective.SetTarget("tanks", "dump_e")
  Objective.SetTarget("deck", "deck")
  Media.MessageKey("l11b.start")
  Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.start")

  Actor.CreateGroup(StartForce(), 0, { x = 36, y = 17 }, { formation = "box" })
  Camera.Focus("home", 160)

  -- the beacon is played by the built-in AI: it stays home to defend; the marines and gunship sorties below are the pressure it sends (counts follow the tier)
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "base")
  Actor.CreateGroup(Marines(Pick({ 2, 3, 4, 6, 25 })), 1, { x = 62, y = 10 }, { formation = "box" })
  Actor.CreateGroup(Marines(Pick({ 2, 3, 4, 6, 25 })), 1, { x = 72, y = 12 }, { formation = "box" })
  Actor.CreateGroup(Marines(Pick({ 1, 2, 3, 5, 25 })), 1, { x = 64, y = 14 }, { formation = "box" })
  if Pick({ 0, 0, 1, 1, 7 }) > 0 then Actor.CreateGroup(Gunships(Pick({ 0, 0, 1, 1, 7 })), 1, { x = 62, y = 21 }, { formation = "line" }) end

  Mission.Timer("tender", TENDER, TenderArrives, "l11b.timer.tender")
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

-- The war band and the first Rolling Forts, as in lb_11. Cash is fixed by the mission, not the tier.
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
  local sizes = { 1, 1, 2, 2, 7 }
  return sizes[Mission.Difficulty()]
end

function HintRadio()
  if state.done then return end
  if state.burned == 0 then Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.hint") end
end

-- The first rotors, kites and flak nets: the Tinkers have the plans and the Rotor Pad is down (the reward of the mission, granted early).
function GrantAirKit()
  if state.done or state.granted then return end
  state.granted = true
  Tech.GrantMany(0, { "lb_rotor", "lb_kite", "lb_flak_net" })
  Media.MessageKey("l11b.kit")
  Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.kit")
end

function BeaconSeen()
  if state.done or state.seenBase then return end
  state.seenBase = true
  Dialogue.Say(KELL, KELL, "l11b.radio.kell")
end

-- A gunship sortie leaves the Flight Deck for the camp; the Flight Deck sends them until the stores are gone or it is broken.
function Sortie()
  if state.done or not Actor.Alive("deck") then return end
  if state.stores and state.tanks then return end
  state.sorties = state.sorties + 1
  local tags = Actor.CreateGroup(Gunships(SortieSize()), 1, { x = 62, y = 21 }, { formation = "line", tagPrefix = "sortie" .. state.sorties .. "_" })
  for i, tag in pairs(tags) do Actor.Order(tag, "attackmove", Map.Center("home")) end
  if state.sorties == 1 then
    Media.MessageKey("l11b.sortie")
    Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.sortie")
  end
  Trigger.AfterDelay(SortieGap(), Sortie)
end

-- How many of a list of tags still stand.
function Standing(tags)
  local n = 0
  for i, tag in ipairs(tags) do
    if Actor.Alive(tag) then n = n + 1 end
  end
  return n
end

function StoresBurned()
  state.stores = true
  Objective.Complete("stores")
  Media.MessageKey("l11b.stores.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.stores")
end

function TanksBurned()
  state.tanks = true
  Objective.Complete("tanks")
  Media.MessageKey("l11b.tanks.down")
  Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.tanks")
end

function CheckMission()
  if state.done then return end
  if Actor.Count(0, "lb_mother_rig") + Actor.CountPacked(0, "lb_mother_rig") == 0 then
    state.rigGone = state.rigGone + 1
    if state.rigGone >= 2 then return LoseMission("l11b.lost.rig") end
  else
    state.rigGone = 0
  end
  local left = Standing(STORES) + Standing(TANKS)
  local burned = 6 - left
  if burned > state.burned then
    state.burned = burned
    if burned == 1 then
      Media.MessageKey("l11b.first")
      Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.first")
    elseif left > 0 then
      Media.MessageKey("l11b.more")
    end
  end
  if not state.stores and Standing(STORES) == 0 then StoresBurned() end
  if not state.tanks and Standing(TANKS) == 0 then TanksBurned() end
  if not state.deck and not Actor.Alive("deck") then
    state.deck = true
    Objective.Reveal("deck")
    Objective.Complete("deck")
    Player.AddCash(0, 500)
    Media.MessageKey("l11b.deck")
    Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.deck")
  end
  if Mission.AllPrimaryDone() then WinMission() end
end

-- The tender reaches the shore with the stores and tanks still standing: the fleet is restocked and the raid is spent.
function TenderArrives()
  if state.done then return end
  LoseMission("l11b.lost.time")
end

function LoseMission(key)
  state.done = true
  if Objective.Status("stores") == "active" then Objective.Fail("stores")
  else Objective.Fail("tanks") end
  Media.MessageKey(key)
  Mission.Lose(0)
end

function WinMission()
  state.done = true
  Mission.TimerCancel("tender")
  Media.MessageKey("l11b.win")
  Dialogue.Say(SPEAKER, SPEAKER, "l11b.radio.win")
  Dialogue.Say(KELL, KELL, "l11b.radio.kellwin")
  Camera.Focus("dump_e", 120)
  Mission.Win(0)
end
