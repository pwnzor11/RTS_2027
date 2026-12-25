// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01, D-451): the AI's support crews. The combat roster (<c>roster_mix</c>) never bought a unit without a real gun, so 17 types were never built by any AI. Each
/// <see cref="ISupportRole"/> asks for its unit only while it has work for one, and all of them together may spend at most <c>support_crews</c> percent of the unit credits,
/// so the army stays the army. Off (0) by default, in campaign missions and on hand-made maps: then nothing here runs and old games and saves keep their bytes.
/// </summary>
internal sealed class SupportManager
{
    private readonly RecruitFaction _faction;
    private readonly TierPlanner _planner;
    private readonly ISupportRole[] _roles;
    private readonly HashSet<(ActorKind, int)> _crew = new();
    private readonly HashSet<ulong> _claimed = new();
    private readonly List<ulong> _gone = new();
    private readonly SituationalStructures _structures = new();   // M23-02
    private readonly WallPlanner _walls = new();   // S74 (D-457)
    private bool _resolved;
    private long _spent, _all;

    public SupportManager(RecruitFaction faction, TierPlanner planner, IReadOnlyList<CellCoord> starts)
    {
        _faction = faction; _planner = planner;
        Context = new SupportContext(_claimed, planner, starts);
        _roles = [new EngineerRole(), new ReconRole(), new CleanupRole(), new TowRole(), new TransportRole(), new DiverRole()];
    }

    public SupportContext Context { get; }

    public IReadOnlyList<ISupportRole> Roles => _roles;

    private int Pct => _planner.Profile.SupportPct;

    /// <summary>True while support crews are switched on for this side.</summary>
    public bool On => Pct > 0;

    /// <summary>Credits spent on support crews.</summary>
    public long Spent => _spent;

    private bool Allowed(ISupportRole role) => _planner.Profile.FactionKeys.TuningOf((int)_faction.Faction).SupportRoles is not { } list || list.Contains(role.Id);

    /// <summary>Hands the crew types and the borrowed units to the knowledge, before it sorts the side's units.</summary>
    public void Prepare(RecruitKnowledge k, SimRules rules)
    {
        if (!On) { k.CrewTypes = null; k.Claimed = null; return; }
        if (!_resolved)
        {
            _resolved = true;
            foreach (ISupportRole r in _roles) if (Allowed(r)) r.Resolve(rules, _faction.Faction, _crew);
        }
        k.CrewTypes = _crew; k.Claimed = _claimed;
    }

    /// <summary>Per decision, once the units are sorted: forgets borrowed units that died and notes what the roles may know.</summary>
    public void Observe(RecruitKnowledge k, List<ViewActor> known, CellCoord? wave, CellCoord rally)
    {
        if (!On) return;
        Context.Known.Clear(); Context.Known.AddRange(known);
        Context.Wave = wave; Context.Rally = rally;
        _structures.Observe(k, Context);
        if (_claimed.Count == 0) return;
        _gone.Clear();
        foreach (ulong key in _claimed)   // order is irrelevant: the set only answers membership
        {
            bool alive = false;
            foreach (ViewActor a in k.Crew) if (RecruitKnowledge.KeyOf(a) == key) { alive = true; break; }
            if (!alive) _gone.Add(key);
        }
        foreach (ulong key in _gone) _claimed.Remove(key);
    }

    /// <summary>S74 (D-457): wall and gate pieces placed so far.</summary>
    public int WallPieces => _walls.Placed;

    /// <summary>S74: hands the wall planner to the build order (it buys a piece only while the order has nothing else to start).</summary>
    public void Attach(BuildOrderManager build)
    {
        build.WallWanted = k => On ? _walls.Next(k, Context, _faction.Faction) : -1;
        build.WallPlacer = (k, type) => (_walls.Place(k, _faction.Faction, type, out CellCoord cell), cell);
    }

    /// <summary>S73 (M23-02): the structures the situation calls for go into the build order.</summary>
    public void ExtendBuild(RecruitKnowledge k, BuildOrderManager build) { if (On) _structures.ExtendBuild(k, Context, _faction.Faction, build); }

    /// <summary>S73 (M23-02): true while an own garrison structure stands, so it is manned even by a tier that does not answer attacks otherwise.</summary>
    public bool Garrisons(RecruitKnowledge k)
    {
        if (!On) return false;
        foreach (ViewActor b in k.Buildings) if (k.Rules.Buildings[b.TypeIndex].Garrison > 0) return true;
        return false;
    }

    /// <summary>Notes every unit purchase (support or not): the share is one of all unit credits.</summary>
    public void Bought(int cost, bool support) { if (!On) return; _all += cost; if (support) _spent += cost; }

    /// <summary>The support unit a lane should build now, or -1: the first role with work whose price fits the share.</summary>
    public int Wanted(RecruitKnowledge k, ProductionCategory lane)
    {
        if (!On || _planner.CommandBehind) return -1;   // behind: every credit goes to the army
        foreach (ISupportRole r in _roles)
        {
            if (!Allowed(r)) continue;
            int t = r.Wanted(k, Context, lane);
            if (t < 0 || !k.Buildable(lane, t)) continue;
            int cost = lane == ProductionCategory.Infantry ? k.Rules.Infantry[t].Cost : k.Rules.Vehicles[t].Cost;
            if ((_spent + cost) * 100 <= (_all + cost) * Pct) return t;
        }
        return -1;
    }

    public void Think(RecruitKnowledge k, ICommandSink sink)
    {
        if (!On) return;
        foreach (ISupportRole r in _roles) if (Allowed(r)) r.Think(k, sink, Context);
    }

    /// <summary>True when there is something to save; other saves keep their old layout.</summary>
    internal bool Dirty => _resolved && On;

    internal void Snapshot(BinaryWriter w)
    {
        w.Write(_spent); w.Write(_all);
        AiSnapshot.WriteKeys(w, _claimed);
        _structures.Snapshot(w);
        _walls.Snapshot(w);
        w.Write(_roles.Length);
        foreach (ISupportRole r in _roles) { w.Write(r.Id); r.Snapshot(w); }
    }

    internal void Restore(BinaryReader r)
    {
        _spent = r.ReadInt64(); _all = r.ReadInt64();
        AiSnapshot.ReadKeys(r, _claimed);
        _structures.Restore(r);
        _walls.Restore(r);
        int n = AiSnapshot.Count(r);
        if (n != _roles.Length) throw new InvalidDataException("support roles of another build");
        foreach (ISupportRole role in _roles)
        {
            if (r.ReadString() != role.Id) throw new InvalidDataException("support roles of another build");
            role.Restore(r);
        }
    }
}
