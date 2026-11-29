-- Directorate 08: A Redistribution of Effort (schema 2, S49 C-12 wave B; design 22 section 3.2, C-03 main path). Hero on the radio: the Voice (Odette Larkin); Thrall on the net.
-- No base: a battalion of twelve walks the long way to the far hatch past Authority patrols and the Commissariat's informants (slot 2, hostile, script-driven).
-- Rules of this sandbox: integers only, callbacks are TOP-LEVEL named functions, script data lives in the global `state`.

local SPEAKER = "leader_dir_larkin"
local THRALL = "leader_dir_thrall"
local MIN_ALIVE = 6
local PATROLS = { "patrol_a", "patrol_b", "patrol_c" }

function OnInit()
  state.over = false
  state.reported = false
  state.silenced = false
  state.notebook = false
  state.leg = 0
  state.groups = {}

  Objective.Add("far", "d8.obj.far", true)
  Objective.Add("alive", "d8.obj.alive", true)
  Objective.AddHidden("notebook", "d8.obj.notebook", false)
  Objective.SetTarget("far", "far_hatch")
  Objective.SetTarget("alive", "far_hatch")
  Objective.SetTarget("notebook", "informant_post")
  Media.MessageKey("d8.start")
  Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.order")
  Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.weather")
  Camera.Focus("battalion_start", 120)

  -- the Authority stays alive for the whole mission (Player.KeepAlive); its outpost stays home, the patrols and the report squad below are the pressure (tier counts, D-061)
  Player.KeepAlive(1, true)
  AI.SetTier(1, Mission.Difficulty())
  AI.Defend(1, "auth_camp")

  -- three patrol beats along the long way; each group walks between two cells of its own zone
  state.groups[1] = Actor.CreateGroup(Riflemen(Pick({ 1, 1, 2, 2, 3 })), 1, Map.Center("patrol_a"), { tagPrefix = "pa" })
  state.groups[2] = Actor.CreateGroup(Riflemen(Pick({ 1, 2, 2, 3, 3 })), 1, Map.Center("patrol_b"), { tagPrefix = "pb" })
  state.groups[3] = Actor.CreateGroup(Riflemen(Pick({ 1, 2, 2, 3, 4 })), 1, Map.Center("patrol_c"), { tagPrefix = "pc" })

  -- the Commissariat's informants lie in the ash by the hatch basin
  local cells = { { x = 29, y = 75 }, { x = 33, y = 76 }, { x = 30, y = 79 }, { x = 33, y = 79 } }
  for i = 1, Pick({ 2, 2, 3, 3, 4 }) do
    Actor.Create("dir_informant", 2, cells[i])
  end

  Mission.Timer("order", Pick({ 9600, 9000, 8400, 7800, 7200 }), OrderCarriedOut, "d8.timer.order")
  Trigger.OnEnter("patrol_b", 0, PassReached)
  Trigger.OnEnter("patrol_c", 0, BasinReached)
  Trigger.OnHold("watch", 0, 90, Reported)
  Trigger.Every(240, PatrolStep)
  Trigger.Every(20, CheckHome)
  -- no base: the sim will not end the mission when the battalion dies (EverHadBase), so the script does
  Trigger.OnAllDestroyed(0, BattalionLost)
end

-- Strength follows the difficulty tier (1..5); tier 3 is the design strength. Unit counts only (D-061).
function Pick(sizes)
  return sizes[Mission.Difficulty()]
end

function Riflemen(n)
  local types = {}
  for i = 1, n do types[#types + 1] = "auth_rifleman" end
  return types
end

-- the patrols turn between the north-west and south-east corners of their beat
function PatrolStep()
  if state.over then return end
  state.leg = state.leg + 1
  for i, name in ipairs(PATROLS) do
    local z = Map.Zone(name)
    local cell = { x = z.x0 + 1, y = z.y0 + 1 }
    if state.leg % 2 == 0 then cell = { x = z.x1 - 1, y = z.y1 - 1 } end
    for _, tag in ipairs(state.groups[i]) do
      if Actor.Alive(tag) then Actor.Order(tag, "attackmove", cell) end
    end
  end
end

function PassReached()
  if state.over then return end
  Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.pass")
end

function BasinReached()
  if state.over then return end
  Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.basin")
  if Actor.Count(2, "dir_informant") > 0 then Media.MessageKey("d8.watch") end
end

-- a battalion that lingers on the informants' ground is reported, unless the informants are already silent
function Reported()
  if state.over or state.reported or state.silenced then return end
  if Actor.Count(2, "dir_informant") == 0 then return end
  state.reported = true
  Media.MessageKey("d8.report")
  Dialogue.Say(THRALL, THRALL, "d8.radio.report")
  Reinforce.Edge(1, Riflemen(Pick({ 2, 3, 4, 5, 8 })), { x = 0, y = 50 + Random.Next(9) }, Map.Center("far_hatch"))
end

-- Home = every living soldier of the battalion stands at the far hatch, with at least MIN_ALIVE of them left.
function CheckHome()
  if state.over then return end
  if not state.silenced and not state.reported and Actor.Count(2, "dir_informant") == 0 then
    state.silenced = true
    Media.MessageKey("d8.silenced")
    Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.silenced")
  end
  -- hidden bonus: the informants' notebook lies at their post once every informant is dead
  if not state.notebook and Actor.Count(2, "dir_informant") == 0 and Actor.CountInZone("informant_post", 0) > 0 then
    state.notebook = true
    Objective.Reveal("notebook")
    Objective.Complete("notebook")
    Media.MessageKey("d8.notebook")
    Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.notebook")
  end
  local left = Actor.Count(0)
  if left == 0 then return end
  if left < MIN_ALIVE then
    state.over = true
    Objective.Fail("alive")
    Media.MessageKey("d8.broken")
    Mission.Lose(0)
    return
  end
  if Actor.CountInZone("far_hatch", 0) >= left then
    state.over = true
    Objective.Complete("far")
    Objective.Complete("alive")
    Media.MessageKey("d8.win")
    Dialogue.Say(SPEAKER, SPEAKER, "d8.radio.win")
    Mission.Win(0)
  end
end

function OrderCarriedOut()
  if state.over then return end
  state.over = true
  Objective.Fail("far")
  Media.MessageKey("d8.late")
  Mission.Lose(0)
end

function BattalionLost()
  if state.over then return end
  state.over = true
  Objective.Fail("far")
  Media.MessageKey("d8.lost")
  Mission.Lose(0)
end
