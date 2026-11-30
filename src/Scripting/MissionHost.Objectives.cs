// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using MoonSharp.Interpreter;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting;

// M8-03 owns this file: objectives, timers, area triggers, win/lose helpers, tech helpers (docs/missions/api.md).
// State added by M8-03 lives in fields that already exist (timers, hidden objectives, trigger B / Counter) plus the difficulty tier,
// which is appended after the version-2 tail and written as part format 3 (see MissionHost.WriteState).
public sealed partial class MissionHost
{
    /// <summary>Difficulty tier a mission runs at when nothing set it (the middle skirmish tier).</summary>
    public const int DefaultDifficulty = 3;

    /// <summary>
    /// Sets the tier (1..5) <c>Mission.Difficulty()</c> returns. M8-07 (campaign start) calls this once, after constructing the host and
    /// before the first <c>Step</c> (also before <c>Simulation.Load</c>; a loaded save restores the tier it was made with). The value is
    /// part of the saved and hashed "mission" state, so a run is reproducible from (seed, tier, commands).
    /// </summary>
    public void SetDifficulty(int tier)
    {
        if (tier < 1 || tier > 5) throw new ArgumentOutOfRangeException(nameof(tier), "difficulty tier must be 1..5");
        _difficulty = tier;
    }

    /// <summary>
    /// S54 C-03 (D-359): sets the campaign's decided choices, the WON mission id of every decided slot (option A or B), which
    /// <c>Mission.Chose(id)</c> reports. The campaign start calls this once, before the first Step. Stored sorted (ordinal) and distinct, so
    /// the state bytes do not depend on the order given; an empty set writes nothing new into the mission state.
    /// </summary>
    public void SetCampaignChoices(IEnumerable<string> wonIds)
    {
        ArgumentNullException.ThrowIfNull(wonIds);
        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string id in wonIds) if (!string.IsNullOrEmpty(id)) set.Add(id);
        _choices = set.ToArray();
    }

    /// <summary>S54 C-03: the campaign choices the host knows (sorted won mission ids; empty outside a campaign).</summary>
    public IReadOnlyList<string> CampaignChoices => _choices;

    /// <summary>The tier <c>Mission.Difficulty()</c> returns (1..5, default <see cref="DefaultDifficulty"/>).</summary>
    public int DifficultyTier => _difficulty;

    private void RegisterObjectivesApi(Script s)
    {
        NewApiTable(s, "Trigger",
            ("OnLeave", a => AddTrigger(TriggerKind.Leave, PlayerArg(a, 1), ZoneName(a, 0), a, 2, 0)),
            ("OnHold", a => AddAreaTrigger(TriggerKind.Hold, PlayerArg(a, 1), ZoneName(a, 0), a, 3, Int(a, 2, 1, 1_000_000_000))),
            ("OnSeen", a => AddTrigger(TriggerKind.Seen, PlayerArg(a, 1), ZoneOrTagArg(a, 0), a, 2, 0)),
            ("OnIdle", a => AddAreaTrigger(TriggerKind.Idle, 0, KnownTag(a, 0), a, 2, Int(a, 1, 1, 1_000_000_000))),
            // S45 C-05: Trigger.OnSuperweaponFired(player, fn): fn(player, buildingTag, cell) once per accepted shot of that player's superweapon.
            ("OnSuperweaponFired", a => AddTrigger(TriggerKind.SuperweaponFired, PlayerArg(a, 0), "", a, 1, 0)));

        NewApiTable(s, "Objective",
            ("AddHidden", a =>
            {
                string id = IdArg(a, 0, "id"), text = Str(a, 1);
                bool primary = BoolArg(a, 2, "primary");
                if (_objectives.Exists(o => o.Id == id)) throw Err("objective '" + id + "' already exists");
                _objectives.Add(new MissionObjective(id, text, primary, ObjectiveStatus.Active, Hidden: true));
                return DynValue.Nil;
            }),
            ("Reveal", a =>
            {
                int i = _objectives.FindIndex(o => o.Id == KnownObjective(a, 0));
                _objectives[i] = _objectives[i] with { Hidden = false };
                return DynValue.Nil;
            }),
            ("SetTarget", ObjectiveSetTarget),
            ("ClearTarget", a =>
            {
                int i = _objectives.FindIndex(o => o.Id == KnownObjective(a, 0));
                _objectives[i] = _objectives[i] with { Target = default };
                return DynValue.Nil;
            }),
            ("Status", a =>
            {
                MissionObjective o = _objectives.Find(x => x.Id == KnownObjective(a, 0))!;
                return DynValue.NewString(o.Status switch { ObjectiveStatus.Completed => "completed", ObjectiveStatus.Failed => "failed", _ => "active" });
            }));

        NewApiTable(s, "Mission",
            ("Timer", a =>
            {
                string id = IdArg(a, 0, "id");
                int ticks = Int(a, 1, 1, 1_000_000_000);
                string fn = CallbackName(a, 2);
                string label = Absent(a, 3) ? "" : Str(a, 3);
                // The same id again restarts the timer in place (keeps its position in the HUD list).
                var timer = new MissionTimer(id, label, (int)Math.Min(int.MaxValue, (long)_sim!.Tick + ticks), fn, false);
                int at = _timers.FindIndex(t => t.Id == id);
                if (at >= 0) _timers[at] = timer; else _timers.Add(timer);
                return DynValue.Nil;
            }),
            ("TimerCancel", a => { string id = IdArg(a, 0, "id"); _timers.RemoveAll(t => t.Id == id); return DynValue.Nil; }),
            ("TimerLeft", a =>
            {
                string id = IdArg(a, 0, "id");
                int at = _timers.FindIndex(t => t.Id == id);
                if (at < 0) return DynValue.Nil;
                MissionTimer t = _timers[at];
                return Num(t.Paused ? t.EndTick : Math.Max(0, t.EndTick - _sim!.Tick));
            }),
            ("AllPrimaryDone", _ =>
            {
                bool any = false;
                foreach (MissionObjective o in _objectives)
                {
                    if (!o.Primary) continue;
                    any = true;
                    if (o.Status != ObjectiveStatus.Completed) return DynValue.False;
                }

                return DynValue.NewBoolean(any);
            }),
            ("AnyPrimaryFailed", _ => DynValue.NewBoolean(_objectives.Exists(static o => o.Primary && o.Status == ObjectiveStatus.Failed))),
            ("Difficulty", _ => Num(_difficulty)),
            ("Chose", a => DynValue.NewBoolean(Array.BinarySearch(_choices, Str(a, 0), StringComparer.Ordinal) >= 0)));   // S54 C-03 (D-359)

        NewApiTable(s, "Tech",
            ("GrantMany", a =>
            {
                int player = PlayerArg(a, 0);
                foreach (string id in StrList(a, 1, "type ids", 64, types: true)) _granted[player].Add(id);
                return DynValue.Nil;
            }),
            ("List", a =>
            {
                int player = PlayerArg(a, 0);
                var list = new Table(_script);
                int k = 0;
                foreach (string id in _granted[player]) list.Set(++k, DynValue.NewString(id));
                return DynValue.NewTable(list);
            }));
    }

    /// <summary>Objective.SetTarget(id, cell | zone | tag): gives the objective a location for the HUD (M11-05). A zone name wins over a tag.</summary>
    private DynValue ObjectiveSetTarget(CallbackArguments a)
    {
        int i = _objectives.FindIndex(o => o.Id == KnownObjective(a, 0));
        ObjectiveTarget t;
        if (a[1].Type == DataType.Table)
        {
            CellCoord c = CellArg(a, 1);
            t = new ObjectiveTarget(ObjectiveTargetKind.Cell, "", c.X, c.Y);
        }
        else
        {
            string name = ZoneOrTagArg(a, 1);
            t = Def.ZoneNamed(name) != null
                ? new ObjectiveTarget(ObjectiveTargetKind.Zone, name)
                : new ObjectiveTarget(ObjectiveTargetKind.Actor, name, ObjectiveTarget.Unknown, ObjectiveTarget.Unknown);   // cell filled in by TrackActorTargets
        }

        _objectives[i] = _objectives[i] with { Target = t };
        return DynValue.Nil;
    }

    /// <summary>
    /// The cell the HUD should point at for an objective's target: the cell itself, a zone's middle cell, or the tagged actor's cell
    /// while it is alive. False when there is no target or the actor is gone. Read-only; for the UI.
    /// </summary>
    public bool TryObjectiveCell(MissionObjective o, out CellCoord cell)
    {
        cell = default;
        ObjectiveTarget t = o.Target;
        switch (t.Kind)
        {
            case ObjectiveTargetKind.Cell:
                cell = new CellCoord(t.X, t.Y);
                return true;
            case ObjectiveTargetKind.Zone:
                if (Def.ZoneNamed(t.Name) is not { } z) return false;
                cell = new CellCoord((z.X0 + z.X1) / 2, (z.Y0 + z.Y1) / 2);
                return true;
            case ObjectiveTargetKind.Actor:
                // M11-30: the last cell the tagged actor was seen alive on (kept after it dies); unknown until it has been seen once.
                if (t.X == ObjectiveTarget.Unknown || t.Y == ObjectiveTarget.Unknown) return false;
                cell = new CellCoord(t.X, t.Y);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Stores each tag target's current cell while its actor is alive (M11-30), once per tick and before the scripts run. The stored cell
    /// is saved and hashed with the target, so a dead actor's last cell is part of the mission state and a loaded game agrees.
    /// </summary>
    private void TrackActorTargets(Simulation sim)
    {
        for (int i = 0; i < _objectives.Count; i++)
        {
            ObjectiveTarget t = _objectives[i].Target;
            if (t.Kind != ObjectiveTargetKind.Actor || !TryTag(t.Name, out ActorRef r) || !IsStanding(sim, r)) continue;
            CellCoord c = CellOfActor(sim, r);
            if (c.X == t.X && c.Y == t.Y) continue;
            _objectives[i] = _objectives[i] with { Target = t with { X = c.X, Y = c.Y } };
        }
    }

    private DynValue AddAreaTrigger(TriggerKind kind, int player, string name, CallbackArguments args, int fnIndex, int ticks)
    {
        _triggers.Add(new TriggerRecord { Kind = kind, A = player, Name = name, Fn = CallbackName(args, fnIndex), B = ticks });
        return DynValue.NewNil();
    }

    // ---- per-tick evaluation (called from MissionHost.OnTick) ----

    /// <summary>Area triggers (Leave, Hold, Seen, Idle). Counters live in the trigger record and are saved with it.</summary>
    private bool ShouldFireArea(TriggerRecord t, Simulation sim)
    {
        switch (t.Kind)
        {
            case TriggerKind.Leave:
            {
                if (Def.ZoneNamed(t.Name) is not { } z) return false;
                if (AnyMobileInZone(sim, (byte)t.A, z)) { t.Counter = 1; return false; }   // armed: the player has been inside
                return t.Counter == 1;
            }
            case TriggerKind.Hold:
            {
                if (Def.ZoneNamed(t.Name) is not { } z) return false;
                t.Counter = AnyMobileInZone(sim, (byte)t.A, z) ? t.Counter + 1 : 0;
                return t.Counter >= t.B;
            }
            case TriggerKind.Seen:
                return IsSeen(sim, t);
            case TriggerKind.Idle:
            {
                if (!TryTag(t.Name, out ActorRef r) || !sim.TryResolve(r)) { t.Done = true; return false; }   // gone: never fires
                t.Counter = IsIdle(sim, r) ? t.Counter + 1 : 0;
                return t.Counter >= t.B;
            }
            default:
                return false;
        }
    }

    /// <summary>A zone (any cell of it) or a live tagged actor (its cell) is visible to the player or a teammate. A zone name wins over a tag.</summary>
    private bool IsSeen(Simulation sim, TriggerRecord t)
    {
        if (Def.ZoneNamed(t.Name) is { } z)
        {
            for (int y = z.Y0; y <= z.Y1; y++)
                for (int x = z.X0; x <= z.X1; x++)
                    if (VisibleToTeam(sim, (byte)t.A, new CellCoord(x, y))) return true;
            return false;
        }

        if (!TryTag(t.Name, out ActorRef r) || !sim.TryResolve(r)) { t.Done = true; return false; }   // destroyed unseen: never fires
        return VisibleToTeam(sim, (byte)t.A, CellOfActor(sim, r));
    }

    private static bool VisibleToTeam(Simulation sim, byte player, CellCoord cell)
    {
        if (!sim.Setup.Map.Contains(cell)) return false;
        byte team = sim.Players.Team[player];
        for (int q = 0; q < sim.Players.Count; q++)
            if (q == player || (!sim.Players.IsNeutral((byte)q) && sim.Players.Team[q] == team))
                if (sim.Vision.IsVisible((byte)q, cell)) return true;
        return false;
    }

    /// <summary>No mission running or queued (None, Guard or Sleep). Buildings have no missions and count as idle.</summary>
    private static bool IsIdle(Simulation sim, ActorRef r)
    {
        Rts.Sim.World.MobileStore? store = r.Kind switch { ActorKind.Vehicle => sim.Units, ActorKind.Infantry => sim.Infantry, _ => null };
        if (store == null) return true;
        int i = r.Id.Index;
        return store.NextMission[i] == Rts.Sim.Missions.MissionKind.None
            && store.Mission[i] is Rts.Sim.Missions.MissionKind.None or Rts.Sim.Missions.MissionKind.Guard or Rts.Sim.Missions.MissionKind.Sleep;
    }

    /// <summary>Runs expired timers in creation order. A timer made by a callback has at least one tick to go, so the loop ends.</summary>
    private void RunTimers(int tick)
    {
        while (!_halted)
        {
            int at = _timers.FindIndex(t => !t.Paused && t.EndTick <= tick);
            if (at < 0) return;
            MissionTimer timer = _timers[at];
            _timers.RemoveAt(at);
            Invoke(timer.Fn, _script.Globals.Get(timer.Fn));
        }
    }

    private string KnownObjective(CallbackArguments a, int i)
    {
        string id = Str(a, i);
        if (!_objectives.Exists(o => o.Id == id)) throw Err("unknown objective '" + id + "'");
        return id;
    }
}
