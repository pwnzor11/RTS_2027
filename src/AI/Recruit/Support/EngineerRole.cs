// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): engineers (Engineer, Assessor, Pioneer; the Left Behind lends its Tinkers). Two jobs. Repair: one engineer makes a badly damaged own structure whole at
/// once, for less than the repair would cost. Capture: with a wave at the enemy base an engineer follows it and takes a structure that is below half health and whose
/// surroundings are ours; a captured structure is sold the next moment for its refund, unless it shoots, so the enemy loses it for good.
/// </summary>
internal sealed class EngineerRole : ISupportRole
{
    /// <summary>Army units before an engineer goes out with a wave.</summary>
    internal const int ArmyBeforeCapture = 10;   // (tune) s73
    /// <summary>Health percent below which a structure is worth an engineer, and the least it must cost.</summary>
    internal const int RepairBelowPct = 45, RepairMinCost = 600;   // (tune) s73
    private const int CaptureBelowPct = 47, CaptureMinCost = 200;   // the rule is "below half": a little slack for repairs while it walks
    private const int FollowCells = 3, WorkCells = 16, SafeCells = 5, OrderTicks = 200, KeepCrew = 2;

    private Faction _faction;
    private int _type = -1;
    private bool _lends;   // the Left Behind: its engineer is an army unit (it salvages and mends rigs), so none is bought here
    private readonly Dictionary<ulong, (ulong Building, int Tick)> _orders = new();
    private readonly HashSet<ulong> _taken = new();
    private readonly List<ulong> _done = new();

    public string Id => "engineer";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        _faction = faction;
        for (int i = 0; i < rules.Infantry.Count; i++)
            if (rules.Infantry[i].Engineer && rules.Infantry[i].Faction == faction && rules.Infantry[i].Cost > 0) { _type = i; break; }
        _lends = faction == Faction.LeftBehind;
        if (_type >= 0 && !_lends) crew.Add((ActorKind.Infantry, _type));
    }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        if (lane != ProductionCategory.Infantry || _type < 0 || _lends) return -1;
        int have = SupportContext.Count(k, lane, _type);
        if (have == 0 && Damaged(k, default, false) is not null) return _type;
        return have < KeepCrew && k.Army.Count >= ArmyBeforeCapture && c.Wave is not null && c.Known.Count > 0 && c.Planner.Ahead ? _type : -1;
    }

    /// <summary>The dearest own structure that needs an engineer and is not under attack; one an engineer is already walking to does not count.</summary>
    private ViewActor? Damaged(RecruitKnowledge k, CellCoord from, bool near)
    {
        ViewActor? pick = null; int best = 0;
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (t.Wall || t.Gate || t.Entrance != TunnelSize.None || t.Cost < RepairMinCost || t.Faction != _faction) continue;   // Enter on an own tunnel entrance is a journey, not a repair
            if ((long)b.Health * 100 >= (long)b.MaxHealth * RepairBelowPct || near && SupportContext.Cheb(b.Cell, from) > WorkCells) continue;
            if (Assigned(RecruitKnowledge.KeyOf(b), k.View.Tick) || SupportContext.ArmedEnemies(k, b.Cell, SafeCells + 2) > 0) continue;
            int gain = (int)((long)t.Cost * (b.MaxHealth - b.Health) / Math.Max(1, b.MaxHealth));
            if (gain > best) { best = gain; pick = b; }
        }
        return pick;
    }

    private bool Assigned(ulong building, int tick)
    {
        foreach (var o in _orders.Values) if (o.Building == building && tick - o.Tick < OrderTicks) return true;
        return false;
    }

    /// <summary>The dearest enemy structure near a place that can be taken now.</summary>
    private ViewActor? Takeable(RecruitKnowledge k, CellCoord from)
    {
        ViewActor? pick = null; int best = 0;
        foreach (ViewActor b in k.Visible)
        {
            if (b.Kind != ActorKind.Building || b.Relation != Relation.Enemy || b.Ghost) continue;
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (t.Wall || t.Gate || t.Cost < CaptureMinCost || (long)b.Health * 100 >= (long)b.MaxHealth * CaptureBelowPct) continue;
            if (SupportContext.Cheb(b.Cell, from) > WorkCells || Assigned(RecruitKnowledge.KeyOf(b), k.View.Tick)) continue;
            if (SupportContext.ArmedEnemies(k, b.Cell, SafeCells) > SupportContext.Friends(k, b.Cell, SafeCells) / 2) continue;
            if (t.Cost > best) { best = t.Cost; pick = b; }
        }
        return pick;
    }

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        int tick = k.View.Tick;
        CountRepairs(k);
        SellTaken(k, sink);
        if (_type < 0) return;
        if (_lends)
        {
            foreach (ViewActor a in k.Army)
                if (a.Kind == ActorKind.Infantry && a.TypeIndex == _type && a.Mission != MissionKind.Capture && !a.Underground && Takeable(k, a.Cell) is ViewActor b) { Enter(sink, a, b, tick); return; }
            return;
        }
        foreach (ViewActor a in k.Crew)
        {
            if (a.Kind != ActorKind.Infantry || a.TypeIndex != _type || a.Underground || a.Mission == MissionKind.Capture) continue;
            if (Takeable(k, a.Cell) is ViewActor take) { Enter(sink, a, take, tick); continue; }
            if (Damaged(k, a.Cell, c.Wave is not null) is ViewActor fix) { Enter(sink, a, fix, tick); continue; }
            CellCoord to = c.Wave is CellCoord w && k.Army.Count >= ArmyBeforeCapture / 2 ? w : c.Rally;
            if (a.Idle && SupportContext.Cheb(a.Cell, to) > FollowCells) sink.Issue(CommandKind.Move, a.Id, a.Kind, to);
        }
    }

    private void Enter(ICommandSink sink, ViewActor a, ViewActor b, int tick)
    {
        _orders[RecruitKnowledge.KeyOf(a)] = (RecruitKnowledge.KeyOf(b), tick);
        sink.Issue(CommandKind.Enter, a.Id, a.Kind, default, b.Ref);
    }

    /// <summary>An engineer that is gone while its own structure stands whole did its job (a capture is counted when the structure is seen in our hands).</summary>
    private void CountRepairs(RecruitKnowledge k)
    {
        if (_orders.Count == 0) return;
        _done.Clear();
        foreach (var o in _orders)
        {
            bool alive = false;
            foreach (ViewActor a in _lends ? k.Army : k.Crew) if (RecruitKnowledge.KeyOf(a) == o.Key) { alive = true; break; }
            if (alive) continue;
            _done.Add(o.Key);
            foreach (ViewActor b in k.Buildings)
                if (RecruitKnowledge.KeyOf(b) == o.Value.Building && b.Health >= b.MaxHealth && k.Rules.Buildings[b.TypeIndex].Faction == _faction) { Jobs++; break; }
        }
        foreach (ulong key in _done) _orders.Remove(key);
    }

    /// <summary>A structure of another faction in our hands was taken: sell it, unless it is armed (then it fights for us where it stands).</summary>
    private void SellTaken(RecruitKnowledge k, ICommandSink sink)
    {
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (t.Faction == _faction || t.Cost <= 0 || !_taken.Add(RecruitKnowledge.KeyOf(b))) continue;
            Jobs++;
            if (t.PrimaryWeapon < 0 && !k.IsHeld(b)) sink.Issue(CommandKind.Sell, b.Id, ActorKind.Building);
        }
    }

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs);
        AiSnapshot.WriteKeys(w, _taken);
        AiSnapshot.WriteMap(w, _orders, (bw, v) => { bw.Write(v.Building); bw.Write(v.Tick); });
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32();
        AiSnapshot.ReadKeys(r, _taken);
        AiSnapshot.ReadMap(r, _orders, br => (br.ReadUInt64(), br.ReadInt32()));
    }
}
