// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): the Expedition's Combat Divers, in pairs. They raid enemy ships and dear structures near water: gather at the shore near home, swim along the water
/// to the cell beside the target (the path finder alone would walk them across the land), then attack. A lost diver stops new ones for a while.
/// </summary>
internal sealed class DiverRole : ISupportRole
{
    /// <summary>Divers alive at most; army units and ticks before the first.</summary>
    internal const int Pair = 2, ArmyBeforeDivers = 8, NotBefore = 4000;   // (tune) s73
    /// <summary>Ticks to wait after a diver was lost.</summary>
    internal const int RetryTicks = 3600;   // (tune) s73
    /// <summary>A structure is a target when it costs at least this and water is this close to it.</summary>
    internal const int MinCost = 500, WaterCells = 3;   // (tune) s73
    private const int NextCells = 12, ArmedCells = 6, ArriveCells = 2, HitCells = 2, HomeSearch = 70;
    private const int GatherWait = 1200, LegLimit = 900, LegCells = 10, ReorderTicks = 100, ShipMemory = 600;

    private enum Phase { Gather, Swim, Attack }
    private enum Kind { None, Ship, Building }

    private int _type = -1;
    private Phase _phase;
    private Kind _kind;
    private CellCoord _cell, _from, _to;   // the target and the two way points in the water
    private int _what;                     // building: its type
    private ulong _ship;
    private int _health, _seenTick, _phaseTick, _orderTick, _alive, _lostTick = -RetryTicks;
    private readonly HashSet<ulong> _hit = new();
    private readonly List<CellCoord> _route = new();   // way points along the water, home to target
    private int _leg;
    private (CellCoord Yard, int Region, bool Found, CellCoord Shore) _shoreSeen;   // only a cache: the same answer is found again

    public string Id => "diver";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        for (int i = 0; i < rules.Infantry.Count; i++)
            if (rules.Infantry[i] is { Swims: true } t && t.Faction == faction && t.PrimaryWeapon >= 0 && t.Cost > 0) { _type = i; break; }
        if (_type >= 0) crew.Add((ActorKind.Infantry, _type));
    }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        int tick = k.View.Tick;
        if (lane != ProductionCategory.Infantry || _type < 0 || !k.HaveYard || tick < NotBefore || tick - _lostTick < RetryTicks) return -1;
        if (k.Army.Count < ArmyBeforeDivers || SupportContext.Count(k, lane, _type) >= Pair) return -1;
        return _kind != Kind.None || Pick(k, c, k.Yard, int.MaxValue, false) ? _type : -1;
    }

    /// <summary>Picks the best target within <paramref name="within"/> cells of a place that lies on water reachable from home; keeps it when <paramref name="take"/>.</summary>
    private bool Pick(RecruitKnowledge k, SupportContext c, CellCoord from, int within, bool take)
    {
        int best = int.MinValue;
        ViewActor pick = default; CellCoord near = default, home = default;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || e.Kind != ActorKind.Vehicle || e.Submerged) continue;
            VehicleType v = k.Rules.Vehicles[e.TypeIndex];
            if (v.Locomotion == Locomotion.Naval) Consider(e, v.Cost, false);
        }
        foreach (ViewActor b in c.Known)
        {
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (!t.Wall && !t.Gate && t.Cost >= MinCost) Consider(b, t.Cost, t.Refinery || t.WaterBuilding || t.Power > 0);
        }
        if (best == int.MinValue) return false;
        if (take)
        {
            _kind = pick.Kind == ActorKind.Building ? Kind.Building : Kind.Ship;
            _cell = pick.Cell; _what = pick.TypeIndex; _ship = RecruitKnowledge.KeyOf(pick);
            _health = pick.Health; _seenTick = k.View.Tick; _from = home; _to = near;
            Route(k.View, home, near);
            _leg = 0;
        }
        return true;

        void Consider(ViewActor t, int cost, bool prized)
        {
            int dist = SupportContext.Cheb(t.Cell, from);
            if (dist > within) return;
            int score = cost + (prized ? 600 : 0) - Armed(k, c, t.Cell) * 500 - dist * 5;
            if (score <= best || !WaterBeside(k.View, t, out CellCoord w) || !HomeShore(k, k.View.NavalRegionAt(w), out CellCoord h)) return;
            best = score; pick = t; near = w; home = h;
        }
    }

    private static int Armed(RecruitKnowledge k, SupportContext c, CellCoord at)
    {
        int n = 0;
        foreach (ViewActor b in c.Known)
        {
            int w = k.Rules.Buildings[b.TypeIndex].PrimaryWeapon;
            if (w >= 0 && k.Rules.Weapons[w].Damage > 0 && SupportContext.Cheb(b.Cell, at) <= ArmedCells) n++;
        }
        return n;
    }

    /// <summary>The water cell nearest to the target, at most <see cref="WaterCells"/> from its footprint.</summary>
    private static bool WaterBeside(PlayerView view, ViewActor t, out CellCoord water)
    {
        int w = Math.Max(1, t.FootprintW), h = Math.Max(1, t.FootprintH);
        for (int r = 0; r <= WaterCells; r++)
            for (int y = t.Cell.Y - r; y < t.Cell.Y + h + r; y++)
                for (int x = t.Cell.X - r; x < t.Cell.X + w + r; x++)
                {
                    water = new CellCoord(x, y);
                    if (view.InMap(water) && view.NavalRegionAt(water) > 0) return true;
                }
        water = default;
        return false;
    }

    /// <summary>The cell of that water nearest to the yard.</summary>
    private bool HomeShore(RecruitKnowledge k, int region, out CellCoord shore)
    {
        if (_shoreSeen.Region != region || _shoreSeen.Yard != k.Yard)
        {
            bool found = SearchShore(k, region, out CellCoord at);
            _shoreSeen = (k.Yard, region, found, at);
        }
        shore = _shoreSeen.Shore;
        return _shoreSeen.Found;
    }

    private static bool SearchShore(RecruitKnowledge k, int region, out CellCoord shore)
    {
        for (int r = 1; r <= HomeSearch; r++)
            for (int y = k.Yard.Y - r; y <= k.Yard.Y + r; y++)
                for (int x = k.Yard.X - r; x <= k.Yard.X + r; x += Math.Abs(y - k.Yard.Y) == r ? 1 : 2 * r)
                {
                    shore = new CellCoord(x, y);
                    if (k.View.InMap(shore) && k.View.NavalRegionAt(shore) == region) return true;
                }
        shore = default;
        return false;
    }

    /// <summary>Way points every <see cref="LegCells"/> steps of the shortest way through the water (terrain only), ending at <paramref name="to"/>.</summary>
    private void Route(PlayerView view, CellCoord from, CellCoord to)
    {
        _route.Clear();
        int w = view.MapWidth, h = view.MapHeight;
        var next = new int[w * h];   // the step toward the goal, plus 1; 0 = not reached
        var open = new Queue<int>();
        int goal = to.Y * w + to.X, start = from.Y * w + from.X;
        next[goal] = goal + 1;
        open.Enqueue(goal);
        while (open.Count > 0 && next[start] == 0)
        {
            int at = open.Dequeue(), x = at % w, y = at / w;
            for (int d = 0; d < 4; d++)
            {
                var n = new CellCoord(x + (d == 0 ? 1 : d == 1 ? -1 : 0), y + (d == 2 ? 1 : d == 3 ? -1 : 0));
                if (!view.InMap(n) || next[n.Y * w + n.X] != 0 || view.NavalRegionAt(n) == 0) continue;
                next[n.Y * w + n.X] = at + 1;
                open.Enqueue(n.Y * w + n.X);
            }
        }
        _route.Add(from);
        if (next[start] != 0)
            for (int at = start, steps = 1; at != goal; steps++)
            {
                at = next[at] - 1;
                if (steps % LegCells == 0 && at != goal) _route.Add(new CellCoord(at % w, at / w));
            }
        _route.Add(to);
    }

    /// <summary>The target as it is known now; false when it is gone (a ship: unseen for long).</summary>
    private bool Find(RecruitKnowledge k, SupportContext c, out ViewActor target, out bool live)
    {
        target = default; live = false;
        if (_kind == Kind.Building)
        {
            foreach (ViewActor b in c.Known)
                if (b.Cell == _cell && b.TypeIndex == _what) { target = b; live = !b.Ghost; return true; }
            return false;
        }
        foreach (ViewActor e in k.Visible)
            if (RecruitKnowledge.KeyOf(e) == _ship && !e.Submerged) { target = e; live = true; _cell = e.Cell; _seenTick = k.View.Tick; return true; }
        return k.View.Tick - _seenTick < ShipMemory && !k.View.IsVisible(_cell);
    }

    private static int Gap(CellCoord c, ViewActor t)
    {
        int w = Math.Max(1, t.FootprintW), h = Math.Max(1, t.FootprintH);
        return Math.Max(Math.Max(0, Math.Max(t.Cell.X - c.X, c.X - (t.Cell.X + w - 1))), Math.Max(0, Math.Max(t.Cell.Y - c.Y, c.Y - (t.Cell.Y + h - 1))));
    }

    private void Enter(Phase p, int tick) { _phase = p; _phaseTick = tick; _orderTick = 0; }

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_type < 0) return;
        int tick = k.View.Tick, alive = 0, atHome = 0, there = 0;
        foreach (ViewActor a in k.Crew)
        {
            if (a.Kind != ActorKind.Infantry || a.TypeIndex != _type) continue;
            alive++;
            if (SupportContext.Cheb(a.Cell, _from) <= ArriveCells) atHome++;
            if (_leg < _route.Count && SupportContext.Cheb(a.Cell, _route[_leg]) <= ArriveCells + 1) there++;
        }
        if (alive < _alive) _lostTick = tick;
        _alive = alive;
        if (alive == 0 || !k.HaveYard) { _kind = Kind.None; _phase = Phase.Gather; return; }

        ViewActor target = default; bool live = false;
        if (_kind != Kind.None)
        {
            bool found = Find(k, c, out target, out live);
            if (found && live) Count(k, target);
            if (!found)
            {   // the next one close by, else home
                CellCoord last = _cell;
                bool out_ = _phase != Phase.Gather;
                _kind = Kind.None;
                if (out_ && Pick(k, c, last, NextCells, true)) { Enter(Phase.Attack, tick); Find(k, c, out target, out live); }
                else Enter(Phase.Gather, tick);
            }
        }
        if (_kind == Kind.None)
        {
            if (!Pick(k, c, k.Yard, int.MaxValue, true)) { March(k, sink, c.Rally, tick); return; }
            Enter(Phase.Gather, tick);
            Find(k, c, out target, out live);
            return;   // the way points are new: count who is there at the next decision
        }

        if (_phase == Phase.Gather)
        {
            if (atHome >= Pair || atHome == alive && tick - _phaseTick >= GatherWait) Enter(Phase.Swim, tick);
            else { March(k, sink, _from, tick); return; }
        }
        if (_phase == Phase.Swim)
        {
            if (there == alive || tick - _phaseTick >= LegLimit)
            {
                if (++_leg < _route.Count) Enter(Phase.Swim, tick);
                else Enter(Phase.Attack, tick);
            }
            if (_phase == Phase.Swim) { March(k, sink, _route[_leg], tick); return; }
        }
        if (!live) { March(k, sink, _cell, tick); return; }
        bool ordered = false;
        foreach (ViewActor a in k.Crew)
        {
            if (a.Kind != ActorKind.Infantry || a.TypeIndex != _type || a.Underground || a.Target == target.Id) continue;
            if (tick - _orderTick < ReorderTicks) continue;
            sink.Issue(CommandKind.Attack, a.Id, a.Kind, default, target.Ref);
            ordered = true;
        }
        if (ordered) _orderTick = tick;
    }

    /// <summary>Job: a targeted ship or structure that lost health with a diver beside it, once each.</summary>
    private void Count(RecruitKnowledge k, ViewActor t)
    {
        ulong id = _kind == Kind.Ship ? _ship : (1UL << 62) | ((ulong)(uint)t.Cell.X << 24) | (uint)t.Cell.Y;
        if (t.Health < _health && !_hit.Contains(id))
            foreach (ViewActor a in k.Crew)
                if (a.Kind == ActorKind.Infantry && a.TypeIndex == _type && Gap(a.Cell, t) <= HitCells) { _hit.Add(id); Jobs++; break; }
        _health = t.Health;
    }

    /// <summary>Sends the divers that stand idle away from a place there; all of them once when the phase changes.</summary>
    private void March(RecruitKnowledge k, ICommandSink sink, CellCoord to, int tick)
    {
        bool first = _orderTick == 0;
        if (!first && tick - _orderTick < ReorderTicks) return;
        foreach (ViewActor a in k.Crew)
            if (a.Kind == ActorKind.Infantry && a.TypeIndex == _type && !a.Underground && (first || a.Idle) && SupportContext.Cheb(a.Cell, to) > ArriveCells)
            {
                sink.Issue(CommandKind.Move, a.Id, a.Kind, to);
                _orderTick = tick;
            }
    }

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs); w.Write((byte)_phase); w.Write((byte)_kind);
        AiSnapshot.WriteCell(w, _cell); AiSnapshot.WriteCell(w, _from); AiSnapshot.WriteCell(w, _to);
        w.Write(_what); w.Write(_ship); w.Write(_health); w.Write(_seenTick); w.Write(_phaseTick); w.Write(_orderTick); w.Write(_alive); w.Write(_lostTick);
        AiSnapshot.WriteKeys(w, _hit);
        w.Write(_leg); w.Write(_route.Count);
        foreach (CellCoord cell in _route) AiSnapshot.WriteCell(w, cell);
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32(); _phase = (Phase)r.ReadByte(); _kind = (Kind)r.ReadByte();
        _cell = AiSnapshot.ReadCell(r); _from = AiSnapshot.ReadCell(r); _to = AiSnapshot.ReadCell(r);
        _what = r.ReadInt32(); _ship = r.ReadUInt64(); _health = r.ReadInt32(); _seenTick = r.ReadInt32(); _phaseTick = r.ReadInt32(); _orderTick = r.ReadInt32(); _alive = r.ReadInt32(); _lostTick = r.ReadInt32();
        AiSnapshot.ReadKeys(r, _hit);
        _leg = r.ReadInt32();
        _route.Clear();
        for (int i = AiSnapshot.Count(r); i > 0; i--) _route.Add(AiSnapshot.ReadCell(r));
    }
}
