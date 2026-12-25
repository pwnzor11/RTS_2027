// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): the Left Behind's Tow Truck. Its aura makes a packed rig or siege gun within 2 cells keep pace with it, so it drives just ahead of whatever is
/// travelling (the Mother Rig first). It never leads into fire, steps back when the siege gun unpacks at the front, and otherwise waits at the rally point.
/// </summary>
internal sealed class TowRole : ISupportRole
{
    /// <summary>Army units from which a side with a siege gun buys a Tow even for a short way.</summary>
    internal const int ArmyForSling = 10;   // (tune) s73
    /// <summary>A way longer than this is worth a Tow; ticks to wait after one was lost.</summary>
    internal const int FarCells = 20, RetryTicks = 2400;   // (tune) s73
    /// <summary>Ticks of towing that make a journey count as a job.</summary>
    internal const int JobTicks = 200;   // (tune) s73
    private const int TravelTicks = 100, JourneyGapTicks = 300;   // the slowest rig needs about 26 ticks a cell; a short stop does not end a journey
    private const int DangerCells = 7, BackCells = 8, WaitCells = 3, ReorderTicks = 100;
    private const long TowRadius = 2 * 256;

    private int _type = -1, _mother = -1, _gunBuilding = -1;
    private readonly Dictionary<ulong, (CellCoord Cell, int Dx, int Dy, int Moved)> _tracks = new();
    private readonly List<ulong> _gone = new();
    private bool _alive, _counted;
    private int _lostTick = -RetryTicks, _towed, _travelTick = -JourneyGapTicks, _lastTick, _orderTick;
    private CellCoord _goal;

    public string Id => "tow";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        for (int i = 0; i < rules.Vehicles.Count; i++)
            if (rules.Vehicles[i] is { TowBonusPermille: > 1000 } t && t.Faction == faction && t.Buildable) { _type = i; break; }
        if (_type < 0) return;
        crew.Add((ActorKind.Vehicle, _type));
        for (int i = 0; i < rules.Buildings.Count; i++)
        {
            BuildingType b = rules.Buildings[i];
            if (b.Faction != faction || b.PacksInto < 0) continue;
            if (b.IsFieldGun) _gunBuilding = i;
            else if (b.Id == "lb_mother_rig") _mother = i;
        }
    }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        if (lane != ProductionCategory.Vehicle || _type < 0 || k.View.Tick - _lostTick < RetryTicks || SupportContext.Count(k, lane, _type) > 0) return -1;
        if (Leader(k, k.View.Tick) is not null) return _type;
        foreach (ViewActor g in k.FieldGuns) if (SlingWorthIt(k, c, g.Cell)) return _type;
        if (_gunBuilding >= 0 && k.BuildingCount[_gunBuilding] > 0)
            foreach (ViewActor b in k.Buildings) if (b.TypeIndex == _gunBuilding && SlingWorthIt(k, c, b.Cell)) return _type;
        return -1;
    }

    /// <summary>A siege gun is worth a Tow when the army is big enough to take it along, or the nearest enemy structure is a long way off.</summary>
    private static bool SlingWorthIt(RecruitKnowledge k, SupportContext c, CellCoord gun)
    {
        if (k.Army.Count >= ArmyForSling) return true;
        int near = int.MaxValue;
        foreach (ViewActor b in c.Known) near = Math.Min(near, SupportContext.Cheb(b.Cell, gun));
        return near != int.MaxValue && near > FarCells;
    }

    private bool Travels(ViewActor a, int tick) => _tracks.TryGetValue(RecruitKnowledge.KeyOf(a), out var t) && tick - t.Moved < TravelTicks;

    /// <summary>The travelling rig to help: the Mother Rig, else the first other packed rig, else the first siege gun.</summary>
    private ViewActor? Leader(RecruitKnowledge k, int tick)
    {
        ViewActor? other = null;
        foreach (ViewActor r in k.PackedRigs)
        {
            if (!Travels(r, tick)) continue;
            if (k.View.UnpackTypeOf(r.Id) == _mother) return r;
            other ??= r;
        }
        if (other is not null) return other;
        foreach (ViewActor g in k.FieldGuns) if (Travels(g, tick)) return g;
        return null;
    }

    /// <summary>Notes where the packed rigs and siege guns are: one that changed its cell lately is travelling.</summary>
    private void Track(RecruitKnowledge k, int tick)
    {
        foreach (ViewActor r in k.PackedRigs) Track(r, tick);
        foreach (ViewActor g in k.FieldGuns) Track(g, tick);
        _gone.Clear();
        foreach (var t in _tracks)   // order is irrelevant: entries are only removed
        {
            bool there = false;
            foreach (ViewActor r in k.PackedRigs) if (RecruitKnowledge.KeyOf(r) == t.Key) { there = true; break; }
            if (!there) foreach (ViewActor g in k.FieldGuns) if (RecruitKnowledge.KeyOf(g) == t.Key) { there = true; break; }
            if (!there) _gone.Add(t.Key);
        }
        foreach (ulong key in _gone) _tracks.Remove(key);
    }

    private void Track(ViewActor a, int tick)
    {
        ulong key = RecruitKnowledge.KeyOf(a);
        if (!_tracks.TryGetValue(key, out var t)) _tracks[key] = (a.Cell, 0, 0, -TravelTicks);
        else if (t.Cell != a.Cell) _tracks[key] = (a.Cell, Math.Sign(a.Cell.X - t.Cell.X), Math.Sign(a.Cell.Y - t.Cell.Y), tick);
    }

    /// <summary>The cell up to <paramref name="cells"/> from a place toward another, on each axis.</summary>
    internal static CellCoord Toward(CellCoord from, CellCoord to, int cells) =>
        new(from.X + Math.Clamp(to.X - from.X, -cells, cells), from.Y + Math.Clamp(to.Y - from.Y, -cells, cells));

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_type < 0) return;
        int tick = k.View.Tick, passed = tick - _lastTick;
        _lastTick = tick;
        Track(k, tick);
        ViewActor? tow = null;
        foreach (ViewActor a in k.Crew) if (a.Kind == ActorKind.Vehicle && a.TypeIndex == _type) { tow = a; break; }
        if (_alive && tow is null) _lostTick = tick;
        _alive = tow is not null;
        ViewActor? leader = Leader(k, tick);
        if (leader is not null) _travelTick = tick;
        else if (tick - _travelTick > JourneyGapTicks) { _towed = 0; _counted = false; }
        if (tow is not ViewActor me || me.Underground) return;

        CellCoord goal = c.Rally;
        int slack = WaitCells;
        if (leader is ViewActor rig)
        {
            long dx = me.Position.X - rig.Position.X, dy = me.Position.Y - rig.Position.Y;
            if (dx * dx + dy * dy <= TowRadius * TowRadius) _towed += passed;
            if (_towed >= JobTicks && !_counted) { _counted = true; Jobs++; }   // job: a journey the Tow hauled along
            if (SupportContext.ArmedEnemies(k, rig.Cell, DangerCells) > 0) goal = Toward(rig.Cell, k.Yard, BackCells);
            else
            {
                var t = _tracks[RecruitKnowledge.KeyOf(rig)];
                var ahead = new CellCoord(rig.Cell.X + t.Dx, rig.Cell.Y + t.Dy);
                goal = k.View.InMap(ahead) && k.View.IsPassable(ahead, Locomotion.Wheeled) ? ahead : rig.Cell;
                slack = 0;
            }
        }
        else if (_gunBuilding >= 0 && k.BuildingCount[_gunBuilding] > 0)
        {
            foreach (ViewActor b in k.Buildings)
                if (b.TypeIndex == _gunBuilding && SupportContext.Cheb(b.Cell, c.Rally) > BackCells + WaitCells) { goal = Toward(b.Cell, k.Yard, BackCells); break; }
        }
        if (SupportContext.Cheb(me.Cell, goal) <= slack) return;
        if (goal == _goal && (!me.Idle || tick - _orderTick < ReorderTicks)) return;
        _goal = goal; _orderTick = tick;
        sink.Issue(CommandKind.Move, me.Id, ActorKind.Vehicle, goal);
    }

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs); w.Write(_alive); w.Write(_counted);
        w.Write(_lostTick); w.Write(_towed); w.Write(_travelTick); w.Write(_lastTick); w.Write(_orderTick);
        AiSnapshot.WriteCell(w, _goal);
        AiSnapshot.WriteMap(w, _tracks, (bw, v) => { AiSnapshot.WriteCell(bw, v.Cell); bw.Write(v.Dx); bw.Write(v.Dy); bw.Write(v.Moved); });
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32(); _alive = r.ReadBoolean(); _counted = r.ReadBoolean();
        _lostTick = r.ReadInt32(); _towed = r.ReadInt32(); _travelTick = r.ReadInt32(); _lastTick = r.ReadInt32(); _orderTick = r.ReadInt32();
        _goal = AiSnapshot.ReadCell(r);
        AiSnapshot.ReadMap(r, _tracks, br => (AiSnapshot.ReadCell(br), br.ReadInt32(), br.ReadInt32(), br.ReadInt32()));
    }
}
