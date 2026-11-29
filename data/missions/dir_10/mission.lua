-- Directorate 10: Strangers on the Dunes (schema 2, S49 C-12 wave A, design 22 section 3.2). Hero on the radio: the Voice (Odette Larkin).
-- Cameos: Dr. Perpetua Lund and Commissar Thrall. Build and destroy: break the Left Behind band camped on the Tern Point railhead siding, then
-- recover the three loudspeaker crawlers lying in the station yard (a citizen standing on each site). First dirigibles over the dunes.
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.
-- The sea wraps the map: all arrivals use Reinforce.Zone (land zones). Text: radio and messages come from locale.toml. Voice lines are text only.

local SPEAKER = "leader_dir_larkin"
local LUND = "leader_dir_lund"
local THRALL = "leader_dir_thrall"

function OnInit()
  state.camp = false
  state.speakers = 0
  state.s1 = false
  state.s2 = false
  state.s3 = false
  state.done = false
  state.crest = false

  -- The caravans stay alive whatever happens to the camp (Player.KeepAlive, S47); every pressure on the shift is scripted (unit count by tier, D-061).
  Player.KeepAlive(1, true)
  PlaceCamp()
  PlaceLookout()

  Objective.Add("camp", "d10.obj.camp", true)
  Objective.Add("speakers", "d10.obj.speakers", true)
  Objective.AddHidden("crest", "d10.obj.crest", false)
  -- Objective targets (M11-05): where the HUD points.
  Objective.SetTarget("camp", "railhead")
  Objective.SetTarget("speakers", "station")
  Objective.SetTarget("crest", "lookout")
  Media.MessageKey("d10.start")
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.start")
  Camera.Focus("camp", 120)

  Trigger.OnDestroyed("shaft", ShaftLost)
  Trigger.OnDestroyed("lookout", CrestDown)
  Trigger.OnSeen("lookout", 0, CrestSeen)
  Trigger.Every(40, CheckCamp)
  Trigger.AfterDelay(300, DirigibleRadio)
  Trigger.AfterDelay(900, LundRadio)
  Trigger.AfterDelay(1500, Picket)
  Trigger.AfterDelay(3000, ThrallRadio)
  Trigger.AfterDelay(3600, Relief)
  Trigger.Every(4800, Wave)
  -- the visible clock: the caravan strike leaves the dunes for the shaft
  Mission.Timer("hunt", 5400, Hunt, "d10.timer.hunt")
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Band(scavs, runners, slingers)
  local types = {}
  for i = 1, scavs do types[#types + 1] = "lb_scavenger" end
  for i = 1, runners do types[#types + 1] = "lb_hook_runner" end
  for i = 1, slingers do types[#types + 1] = "lb_slinger" end
  return types
end

-- The garrison, nests and post of the railhead siding (the generator, muster rig, garage rig and still rig are in mission.toml).
function PlaceCamp()
  Actor.CreateGroup(Band(Pick({ 2, 2, 2, 4, 7 }), Pick({ 0, 0, 0, 1, 2 }), Pick({ 0, 0, 0, 0, 2 })), 1, { x = 78, y = 29 })
  local nests = { { x = 72, y = 29 }, { x = 76, y = 28 }, { x = 82, y = 29 }, { x = 86, y = 33 } }
  for i = 1, Pick({ 0, 0, 0, 1, 2 }) do
    Actor.Create("lb_spike_nest", 1, nests[i])
  end
  if Pick({ 0, 0, 0, 1, 1 }) > 0 then Actor.Create("lb_harpoon_post", 1, { x = 75, y = 33 }) end
  if Pick({ 0, 0, 0, 0, 2 }) > 1 then Actor.Create("lb_harpoon_post", 1, { x = 85, y = 31 }) end
end

-- The hidden bonus: a lone lookout on the dune crest and a scavenger or two.
function PlaceLookout()
  Actor.Create("lb_lookout", 1, { x = 58, y = 33 }, "lookout")
  local n = Pick({ 0, 1, 1, 2, 3 })
  if n > 0 then Actor.CreateGroup(Band(n, 0, 0), 1, { x = 59, y = 35 }) end
end

function DirigibleRadio()
  if state.done then return end
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.dirigible")
end

function LundRadio()
  if state.done then return end
  Dialogue.Say(LUND, LUND, "d10.radio.lund")
end

function ThrallRadio()
  if state.done then return end
  Dialogue.Say(THRALL, THRALL, "d10.radio.thrall")
end

function ShaftLost()
  if state.done then return end
  state.done = true
  Media.MessageKey("d10.lost")
  Mission.Lose(0)
end

-- The band falls when its generator, muster rig and garage rig are down and nobody of the caravans is left standing at the railhead.
function CheckCamp()
  if state.done or state.camp then return end
  for _, tag in ipairs({ "camp_power", "camp_muster" }) do
    if Actor.Alive(tag) then return end
  end
  if Actor.CountInZone("railhead", 1) > 0 then return end
  state.camp = true
  Objective.Complete("camp")
  Objective.SetTarget("speakers", "station")
  Media.MessageKey("d10.camp")
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.camp")
  Trigger.OnHold("speaker1", 0, 200, Speaker1)
  Trigger.OnHold("speaker2", 0, 200, Speaker2)
  Trigger.OnHold("speaker3", 0, 200, Speaker3)
  CheckWin()
end

-- A speaker site is recovered once a citizen has stood on it for 200 ticks, after the band is broken; the crawler comes up running.
function SpeakerHeld(site, flag)
  if state.done or state[flag] then return end
  state[flag] = true
  state.speakers = state.speakers + 1
  Actor.Create("dir_agitprop", 0, Map.Center(site))
  if state.speakers >= 3 then
    Objective.Complete("speakers")
    Media.MessageKey("d10.speakers")
    Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.speakers")
    CheckWin()
  else
    Media.MessageKey("d10.speaker")
    Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.speaker")
  end
end

function Speaker1() SpeakerHeld("speaker1", "s1") end
function Speaker2() SpeakerHeld("speaker2", "s2") end
function Speaker3() SpeakerHeld("speaker3", "s3") end

function CrestSeen()
  if state.done then return end
  if Objective.Status("crest") == "active" then
    Objective.Reveal("crest")
    Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.crest")
  end
end

function CrestDown()
  if state.crest then return end
  state.crest = true
  if Objective.Status("crest") == "active" then
    Objective.Reveal("crest")
    Objective.Complete("crest")
  end
  Media.MessageKey("d10.crest.down")
end

-- A picket out of the south-west dunes looks for the shaft.
function Picket()
  if state.done then return end
  Media.MessageKey("d10.picket")
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.picket")
  Reinforce.Zone(1, Band(Pick({ 2, 3, 4, 5, 7 }), Pick({ 0, 0, 1, 2, 3 }), 0), "lb_spawn", Map.Center("shaft_zone"))
end

-- After the strike the caravans keep coming: a band out of the south-west dunes every 4800 ticks from tick 12000, a little larger each time (capped).
function Wave()
  if state.done or Mission.Tick() < 12000 then return end
  state.waves = (state.waves or 0) + 1
  local extra = math.min(state.waves, 2)
  Reinforce.Zone(1, Band(Pick({ 1, 1, 1, 2, 6 }) + extra, Pick({ 0, 0, 0, 1, 3 }), Pick({ 0, 0, 0, 0, 2 })), "lb_spawn", Map.Center("shaft_zone"))
end

-- A rig brings more of the band up to the siding (tier 2 and up).
function Relief()
  if state.done or state.camp then return end
  local types = Band(Pick({ 0, 1, 1, 3, 6 }), Pick({ 0, 0, 0, 0, 2 }), 0)
  if #types == 0 then return end   -- tier 1 has no relief
  Media.MessageKey("d10.relief")
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.relief")
  Reinforce.Zone(1, types, "lb_relief", Map.Center("railhead"))
end

-- The caravan strike: the clock the player watches. Riders come out of the dunes for the shaft.
function Hunt()
  if state.done then return end
  Media.MessageKey("d10.hunt")
  Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.hunt")
  Reinforce.Zone(1, Band(Pick({ 3, 4, 6, 8, 10 }), Pick({ 1, 2, 3, 4, 6 }), Pick({ 0, 0, 1, 2, 3 })), "lb_spawn", Map.Center("shaft_zone"))
  Camera.Focus("camp", 120)
end

function CheckWin()
  if not state.done and Mission.AllPrimaryDone() then
    state.done = true
    if Objective.Status("crest") == "active" then Objective.Reveal("crest") end
    Media.MessageKey("d10.win")
    Dialogue.Say(SPEAKER, SPEAKER, "d10.radio.win")
    Mission.Win(0)
  end
end
