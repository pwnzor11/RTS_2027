// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): transports drop a squad behind the enemy (Sealed Carrier, Mole, Hoverlander, Skyhook; the Left Behind's Tow has another role). One raid at a time:
/// borrow a few spare riflemen at home, drive (burrow, fly) them beside a soft target, unload, let the squad work on harvesters and refinery for a while, then give
/// the men back to the army. The transport goes home and can be used again.
/// </summary>
internal sealed class TransportRole : ISupportRole
{
    /// <summary>Army units before a raid, spare riflemen that must be at home, the squad's size and the least it leaves with.</summary>
    internal const int ArmyBeforeRaid = 14, SparesNeeded = 5, SquadSize = 5, SquadLeast = 3;   // (tune) s73
    /// <summary>The Expedition's army is few and elite: with the numbers above it would never raid. Any fighting soldier counts as its spare.</summary>
    internal const int EliteArmyBeforeRaid = 9, EliteSparesNeeded = 3;   // (tune) s73
    /// <summary>Pause after a raid and after a lost transport.</summary>
    internal const int RaidPause = 3600, LossPause = 5400;   // (tune) s73
    private const int LoadTicks = 600, WaveWaitTicks = 1200, StrikeTicks = 1800, StuckTicks = 1800, DropTicks = 400, OrderTicks = 40, MoveOrderTicks = 60;
    private const int HurtPct = 60, ThreatCells = 8, JobCells = 8, HuntCells = 10, NextCells = 14, CloseCells = 6, DropNear = 4, DropFar = 6, SightingTicks = 1200;

    private enum Phase : byte { None, Load, Travel, Drop, Strike, Abort }

    private readonly List<int> _types = new();
    private readonly List<ulong> _squad = new();
    private readonly List<ViewActor> _men = new();
    private bool _elite;
    private Phase _phase;
    private ulong _transport, _prey;
    private int _since, _retryAt, _loadedAt = -1, _orderTick, _homeTick, _progressAt, _health;
    private CellCoord _target, _drop, _via, _last, _sent;
    private bool _hasVia;
    private int _lost;   // transports lost so far

    public string Id => "transport";

    /// <summary>Squads landed within 8 cells of an enemy structure or harvester.</summary>
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        if (faction == Faction.LeftBehind) return;   // the Tow is another role's
        _elite = faction == Faction.Expedition;
        for (int i = 0; i < rules.Vehicles.Count; i++)
        {
            VehicleType v = rules.Vehicles[i];
            if (v.Faction != faction || v.Passengers <= 0 || v.Cost <= 0 || !v.Buildable || v.Locomotion == Locomotion.Naval || v.UnpacksInto >= 0 || v.DeploysInto >= 0) continue;
            _types.Add(i);
            crew.Add((ActorKind.Vehicle, i));
        }
    }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        if (_types.Count == 0 || lane is not (ProductionCategory.Vehicle or ProductionCategory.Aircraft)) return -1;
        if (_phase != Phase.None || k.View.Tick < _retryAt || k.Army.Count < MinArmy || Owned(k)) return -1;
        if (!TryTarget(k, c, out _) || Spares(k, c, null) < MinSpares) return -1;
        // Ground or air by the side's start corner, and the other one after a loss, so the Expedition shows both the Hoverlander and the Skyhook.
        int ground = -1, flyer = -1;
        foreach (int t in _types)
        {
            if (k.Rules.Vehicles[t].Locomotion == Locomotion.Air) { if (flyer < 0 && k.Buildable(ProductionCategory.Aircraft, t)) flyer = t; }
            else if (ground < 0 && k.Buildable(ProductionCategory.Vehicle, t)) ground = t;
        }
        bool fly = flyer >= 0 && (ground < 0 || (k.Yard.X + k.Yard.Y + _lost) % 2 == 1);
        return lane == ProductionCategory.Aircraft ? (fly ? flyer : -1) : fly ? -1 : ground;
    }

    /// <summary>A transport is alive or on order.</summary>
    private bool Owned(RecruitKnowledge k)
    {
        foreach (ViewActor a in k.Crew) if (a.Kind == ActorKind.Vehicle && _types.Contains(a.TypeIndex)) return true;
        foreach (QueueView q in k.Hud.Queues)
        {
            if (q.Category is not (ProductionCategory.Vehicle or ProductionCategory.Aircraft)) continue;
            foreach (QueueItemView it in q.Items) if (_types.Contains(it.TypeIndex)) return true;
        }
        return false;
    }

    private int MinArmy => _elite ? EliteArmyBeforeRaid : ArmyBeforeRaid;

    private int MinSpares => _elite ? EliteSparesNeeded : SparesNeeded;

    // ---- the men -------------------------------------------------------------------------------

    /// <summary>A soldier who shoots: never an engineer, commissar, plunderer, diver or walking bomb.</summary>
    private static bool Fighter(SimRules rules, ViewActor a)
    {
        if (a.Kind != ActorKind.Infantry) return false;
        InfantryType t = rules.Infantry[a.TypeIndex];
        return !t.Engineer && !t.Raider && !t.Swims && t.AuraRadius == 0 && t.DeathWeapon < 0 && t.PrimaryWeapon >= 0 && rules.Weapons[t.PrimaryWeapon].Damage > 0;
    }

    private static bool Basic(SimRules rules, ViewActor a) => Fighter(rules, a) && rules.Infantry[a.TypeIndex] is { Tier: 1, Cost: <= 300 };

    /// <summary>Spare soldiers idle at home and not with the wave; listed in <paramref name="into"/> when given.</summary>
    private int Spares(RecruitKnowledge k, SupportContext c, List<ViewActor>? into)
    {
        int n = 0;
        foreach (ViewActor a in k.Army)
        {
            if (!a.Idle || a.Underground || !(_elite ? Fighter(k.Rules, a) : Basic(k.Rules, a))) continue;
            if (SupportContext.Cheb(a.Cell, c.Rally) > 12 && SupportContext.Cheb(a.Cell, k.Yard) > 16) continue;
            if (c.Wave is CellCoord w && SupportContext.Cheb(a.Cell, w) <= 8 && SupportContext.Cheb(a.Cell, c.Rally) > 8) continue;
            n++; into?.Add(a);
        }
        return n;
    }

    /// <summary>The squad members alive, in the order they were claimed.</summary>
    private void Muster(RecruitKnowledge k)
    {
        _men.Clear();
        for (int i = 0; i < _squad.Count; i++)
        {
            bool found = false;
            foreach (ViewActor a in k.Crew) if (RecruitKnowledge.KeyOf(a) == _squad[i]) { _men.Add(a); found = true; break; }
            if (!found) _squad.RemoveAt(i--);
        }
    }

    private static bool Aboard(ViewActor man, ViewActor transport) => man.Underground && man.Cell == transport.Cell;

    private int CountAboard(ViewActor t)
    {
        int n = 0;
        foreach (ViewActor a in _men) if (Aboard(a, t)) n++;
        return n;
    }

    private void ReleaseAll(SupportContext c)
    {
        foreach (ulong key in _squad) c.Release(key);
        _squad.Clear(); _men.Clear();
    }

    private void End(SupportContext c, int tick, int pause)
    {
        ReleaseAll(c);
        _phase = Phase.None; _loadedAt = -1; _prey = 0; _hasVia = false;
        _retryAt = Math.Max(_retryAt, tick + pause);
    }

    // ---- where ---------------------------------------------------------------------------------

    private static bool Armed(SimRules rules, int weapon) => weapon >= 0 && rules.Weapons[weapon].Damage > 0;

    private static bool Soft(SimRules rules, ViewActor b)
    {
        BuildingType t = rules.Buildings[b.TypeIndex];
        return !t.Wall && !t.Gate && !Armed(rules, t.PrimaryWeapon);
    }

    /// <summary>Known armed structures within <paramref name="cells"/> of a place; with <paramref name="air"/> only those that shoot at aircraft.</summary>
    private static int Guns(RecruitKnowledge k, SupportContext c, CellCoord at, int cells, bool air)
    {
        int n = 0;
        foreach (ViewActor b in c.Known)
        {
            int w = k.Rules.Buildings[b.TypeIndex].PrimaryWeapon;
            if (Armed(k.Rules, w) && (!air || k.Rules.Weapons[w].Targets is WeaponTargets.Air or WeaponTargets.Both) && SupportContext.Cheb(b.Cell, at) <= cells) n++;
        }
        return n;
    }

    private static CellCoord BaseCentre(SupportContext c, CellCoord fallback)
    {
        if (c.Known.Count == 0) return fallback;
        long x = 0, y = 0;
        foreach (ViewActor b in c.Known) { x += b.Cell.X; y += b.Cell.Y; }
        return new CellCoord((int)(x / c.Known.Count), (int)(y / c.Known.Count));
    }

    /// <summary>The refinery, or the soft structure off to the side with the fewest guns; else where a harvester was seen.</summary>
    private static bool TryTarget(RecruitKnowledge k, SupportContext c, out CellCoord target)
    {
        CellCoord centre = BaseCentre(c, default);
        int best = int.MaxValue;
        target = default;
        foreach (ViewActor b in c.Known)
        {
            if (!Soft(k.Rules, b)) continue;
            int score = Guns(k, c, b.Cell, ThreatCells, false) * 100 - (k.Rules.Buildings[b.TypeIndex].Refinery ? 150 : 0) - SupportContext.Cheb(b.Cell, centre) * 2;
            if (score < best) { best = score; target = b.Cell; }
        }
        return best != int.MaxValue || c.Planner.TryHarvesterTarget(k, SightingTicks, out target, out _, out _);
    }

    /// <summary>Land a soldier can stand on, 4 to 6 cells from the target: few guns, the far side of the base, near the transport.</summary>
    private static bool TryDropCell(RecruitKnowledge k, SupportContext c, CellCoord target, CellCoord from, Locomotion loco, out CellCoord drop)
    {
        CellCoord centre = BaseCentre(c, target);
        int best = int.MaxValue;
        drop = default;
        for (int dy = -DropFar; dy <= DropFar; dy++)
            for (int dx = -DropFar; dx <= DropFar; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < DropNear) continue;
                var at = new CellCoord(target.X + dx, target.Y + dy);
                if (!k.View.IsPassable(at, Locomotion.Foot) || loco != Locomotion.Air && !k.View.IsPassable(at, loco)) continue;
                bool built = false;
                foreach (ViewActor b in c.Known) if (SupportContext.Cheb(b.Cell, at) <= 2) { built = true; break; }
                if (built) continue;
                int score = Guns(k, c, at, ThreatCells - 1, false) * 1000 - SupportContext.Cheb(at, centre) * 10 + SupportContext.Cheb(at, from);
                if (score < best) { best = score; drop = at; }
            }
        return best != int.MaxValue;
    }

    /// <summary>Known guns that the straight legs from <paramref name="a"/> over <paramref name="via"/> to <paramref name="b"/> pass close to (those at the goal cannot be avoided).</summary>
    private static int Exposure(RecruitKnowledge k, SupportContext c, CellCoord a, CellCoord via, CellCoord b, bool air)
    {
        int n = 0;
        foreach (ViewActor g in c.Known)
        {
            int w = k.Rules.Buildings[g.TypeIndex].PrimaryWeapon;
            if (!Armed(k.Rules, w) || air && k.Rules.Weapons[w].Targets is not (WeaponTargets.Air or WeaponTargets.Both) || SupportContext.Cheb(g.Cell, b) <= ThreatCells) continue;
            if (Passes(a, via, g.Cell) || Passes(via, b, g.Cell)) n++;
        }
        return n;
    }

    private static bool Passes(CellCoord a, CellCoord b, CellCoord gun)
    {
        int steps = Math.Max(1, SupportContext.Cheb(a, b) / 4);
        for (int i = 0; i <= steps; i++)
            if (SupportContext.Cheb(new CellCoord(a.X + (b.X - a.X) * i / steps, a.Y + (b.Y - a.Y) * i / steps), gun) <= ThreatCells) return true;
        return false;
    }

    /// <summary>One waypoint far to the side, when the straight way runs past known defences.</summary>
    private void PlanVia(RecruitKnowledge k, SupportContext c, CellCoord from, Locomotion loco)
    {
        _hasVia = false;
        if (loco == Locomotion.Burrow) return;   // it goes under them
        bool air = loco == Locomotion.Air;
        int best = Exposure(k, c, from, _drop, _drop, air);
        if (best == 0) return;
        int dx = _drop.X - from.X, dy = _drop.Y - from.Y, len = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        foreach (int side in (ReadOnlySpan<int>)[16, -16, 28, -28])
        {
            var at = new CellCoord(Math.Clamp(from.X + dx / 2 - dy * side / len, 1, k.View.MapWidth - 2), Math.Clamp(from.Y + dy / 2 + dx * side / len, 1, k.View.MapHeight - 2));
            if (!air && !k.View.IsPassable(at, loco)) continue;
            int n = Exposure(k, c, from, at, _drop, air);
            if (n < best) { best = n; _via = at; _hasVia = true; }
        }
    }

    // ---- the raid ------------------------------------------------------------------------------

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_types.Count == 0) return;
        int tick = k.View.Tick;
        ViewActor? found = null;
        foreach (ViewActor a in k.Crew)
            if (a.Kind == ActorKind.Vehicle && _types.Contains(a.TypeIndex) && (_transport == 0 || RecruitKnowledge.KeyOf(a) == _transport)) { found = a; break; }
        if (found is not ViewActor t)
        {
            if (_transport != 0) { End(c, tick, LossPause); _transport = 0; _lost++; }
            return;
        }
        _transport = RecruitKnowledge.KeyOf(t);
        bool hurt = t.Health < _health && (long)t.Health * 100 < (long)t.MaxHealth * HurtPct;
        _health = t.Health;
        Muster(k);
        switch (_phase)
        {
            case Phase.None: Wait(k, sink, c, t, tick); break;
            case Phase.Load: Load(k, sink, c, t, tick); break;
            case Phase.Travel: Travel(k, sink, c, t, tick, hurt); break;
            case Phase.Drop: Drop(k, sink, c, t, tick); break;
            case Phase.Strike: GoHome(sink, c, t, tick); Strike(k, sink, c, tick); break;
            case Phase.Abort: Abort(k, sink, c, t, tick); break;
        }
    }

    private void GoHome(ICommandSink sink, SupportContext c, ViewActor t, int tick)
    {
        if (!t.Idle || t.Underground || SupportContext.Cheb(t.Cell, c.Rally) <= 5 || tick - _homeTick < MoveOrderTicks * 3) return;
        _homeTick = tick;
        sink.Issue(CommandKind.Move, t.Id, t.Kind, c.Rally);
    }

    private void Wait(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor t, int tick)
    {
        GoHome(sink, c, t, tick);
        if (tick < _retryAt || k.Army.Count < MinArmy || t.Underground || SupportContext.Cheb(t.Cell, c.Rally) > 8 || !TryTarget(k, c, out _)) return;
        var spare = new List<ViewActor>();
        if (Spares(k, c, spare) < MinSpares) return;
        int seats = Math.Min(SquadSize, k.Rules.Vehicles[t.TypeIndex].Passengers);
        while (_squad.Count < seats && spare.Count > 0)
        {
            int best = 0;
            for (int i = 1; i < spare.Count; i++)   // basic soldiers first, then the nearest
            {
                bool basic = Basic(k.Rules, spare[i]), bestBasic = Basic(k.Rules, spare[best]);
                if (basic && !bestBasic || basic == bestBasic && SupportContext.Cheb(spare[i].Cell, t.Cell) < SupportContext.Cheb(spare[best].Cell, t.Cell)) best = i;
            }
            c.Claim(k, spare[best]);
            _squad.Add(RecruitKnowledge.KeyOf(spare[best]));
            spare.RemoveAt(best);
        }
        _phase = Phase.Load; _since = tick; _loadedAt = -1; _orderTick = 0;
    }

    private void Load(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor t, int tick)
    {
        if (_men.Count < SquadLeast) { Fail(c, t, tick, RaidPause / 4); return; }
        int aboard = CountAboard(t);
        if (_loadedAt < 0)
        {
            bool late = tick - _since >= LoadTicks;
            if (aboard == _men.Count || late && aboard >= SquadLeast)
            {
                for (int i = 0; i < _men.Count; i++)   // whoever missed the boat stays home
                    if (!Aboard(_men[i], t)) { c.Release(RecruitKnowledge.KeyOf(_men[i])); _squad.Remove(RecruitKnowledge.KeyOf(_men[i])); }
                _loadedAt = tick;
            }
            else if (late) { Fail(c, t, tick, RaidPause / 4); return; }
            else if (tick - _orderTick >= OrderTicks)
            {
                _orderTick = tick;
                foreach (ViewActor a in _men)
                    if (!a.Underground && a.Mission != MissionKind.Capture) sink.Issue(CommandKind.Enter, a.Id, a.Kind, default, t.Ref);
                return;
            }
            else return;
        }
        if (c.Wave is null && tick - _loadedAt < WaveWaitTicks) return;   // set off with the main wave so both arrive together
        Locomotion loco = k.Rules.Vehicles[t.TypeIndex].Locomotion;
        if (!TryTarget(k, c, out _target) || !TryDropCell(k, c, _target, t.Cell, loco, out _drop)) { Fail(c, t, tick, RaidPause / 4); return; }
        PlanVia(k, c, t.Cell, loco);
        _phase = Phase.Travel; _since = tick; _progressAt = tick; _last = t.Cell; _sent = default; _orderTick = 0;
    }

    private void Travel(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor t, int tick, bool hurt)
    {
        if (t.Cell != _last) { _last = t.Cell; _progressAt = tick; }
        if (CountAboard(t) == 0) { End(c, tick, RaidPause); return; }
        bool air = k.Rules.Vehicles[t.TypeIndex].Locomotion == Locomotion.Air;
        if (!t.Underground)
        {
            int left = SupportContext.Cheb(t.Cell, _drop);
            if (left <= 2 || !_hasVia && t.Idle && left <= DropFar && _sent == _drop && tick - _orderTick >= MoveOrderTicks)
            {
                _phase = Phase.Drop; _since = tick; _orderTick = 0;
                Unload(k, sink, t, _drop, tick);
                return;
            }
            if (hurt) { _phase = Phase.Drop; _since = tick; _orderTick = 0; Unload(k, sink, t, t.Cell, tick); return; }
        }
        if (tick - _progressAt >= StuckTicks) { Fail(c, t, tick, RaidPause); return; }
        if (_hasVia && (SupportContext.Cheb(t.Cell, _via) <= 4 || t.Idle && _sent == _via && tick - _orderTick >= MoveOrderTicks)) _hasVia = false;
        CellCoord to = _hasVia ? _via : _drop;
        if ((_sent != to || t.Idle && !t.Underground) && tick - _orderTick >= MoveOrderTicks)
        {
            _sent = to; _orderTick = tick;
            sink.Issue(CommandKind.Move, t.Id, t.Kind, to);
        }
    }

    /// <summary>Deploy empties a ground transport at once; a flyer is always airborne and takes Unload with a cell to put the men on.</summary>
    private void Unload(RecruitKnowledge k, ICommandSink sink, ViewActor t, CellCoord at, int tick)
    {
        _orderTick = tick;
        if (k.Rules.Vehicles[t.TypeIndex].Locomotion != Locomotion.Air) { sink.Issue(CommandKind.Deploy, t.Id, t.Kind); return; }
        for (int r = 0; r <= 4; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    var cell = new CellCoord(at.X + dx, at.Y + dy);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || !k.View.IsPassable(cell, Locomotion.Foot)) continue;
                    sink.Issue(CommandKind.Unload, t.Id, t.Kind, cell);
                    return;
                }
    }

    private void Drop(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor t, int tick)
    {
        int aboard = CountAboard(t);
        if (aboard > 0 && tick - _since < DropTicks)
        {
            if (tick - _orderTick >= MoveOrderTicks && !t.Underground && t.Mission != MissionKind.Unload) Unload(k, sink, t, t.Cell, tick);
            return;
        }
        if (aboard == _men.Count) { Fail(c, t, tick, RaidPause); return; }
        for (int i = 0; i < _men.Count; i++)
            if (Aboard(_men[i], t)) { c.Release(RecruitKnowledge.KeyOf(_men[i])); _squad.Remove(RecruitKnowledge.KeyOf(_men[i])); }
            else if (NearEnemy(k, c, _men[i].Cell)) { Jobs++; break; }
        _phase = Phase.Strike; _since = tick; _orderTick = 0; _prey = 0; _homeTick = tick;
        sink.Issue(CommandKind.Move, t.Id, t.Kind, c.Rally);   // out of there at once: its own move order still points at the enemy
    }

    private static bool NearEnemy(RecruitKnowledge k, SupportContext c, CellCoord at)
    {
        foreach (ViewActor b in c.Known) if (SupportContext.Cheb(b.Cell, at) <= JobCells) return true;
        foreach (ViewActor e in k.Visible) if (Harvester(k, e) && SupportContext.Cheb(e.Cell, at) <= JobCells) return true;
        return false;
    }

    private static bool Harvester(RecruitKnowledge k, ViewActor e) =>
        e.Relation == Relation.Enemy && e.Kind == ActorKind.Vehicle && k.Rules.Vehicles[e.TypeIndex].HarvestCapacity > 0;

    private void Strike(RecruitKnowledge k, ICommandSink sink, SupportContext c, int tick)
    {
        if (_men.Count == 0 || tick - _since >= StrikeTicks) { End(c, tick, RaidPause); return; }
        CellCoord from = _men[0].Cell;
        ViewActor? prey = null; int near = HuntCells + 1;
        foreach (ViewActor e in k.Visible)
            if (Harvester(k, e) && !e.Underground && SupportContext.Cheb(e.Cell, from) < near) { near = SupportContext.Cheb(e.Cell, from); prey = e; }
        bool attack = prey is not null;
        if (prey is null)
        {
            near = int.MaxValue;
            foreach (ViewActor b in c.Known)
            {
                if (!Soft(k.Rules, b) || b.Cell != _target && SupportContext.Cheb(b.Cell, from) > NextCells) continue;   // dropped early: still go there
                int d = b.Cell == _target ? 0 : SupportContext.Cheb(b.Cell, from) - (k.Rules.Buildings[b.TypeIndex].Refinery ? NextCells : 0);
                if (d < near) { near = d; prey = b; }
            }
            attack = prey is ViewActor s && !s.Ghost && SupportContext.Cheb(s.Cell, from) <= CloseCells;
        }
        // no structure to hit: walk on to where the raid was aimed (a harvester's place)
        bool march = prey is null && SupportContext.Cheb(from, _target) > CloseCells;
        if (prey is null && !march) { End(c, tick, RaidPause); return; }
        ulong key = prey is ViewActor p ? RecruitKnowledge.KeyOf(p) << 1 | (attack ? 1UL : 0) : ulong.MaxValue;
        bool fresh = key != _prey;
        if (!fresh && tick - _orderTick < OrderTicks) return;
        _prey = key; _orderTick = tick;
        foreach (ViewActor a in _men)
        {
            if (!fresh && !a.Idle) continue;
            if (prey is ViewActor goal && attack) sink.Issue(CommandKind.Attack, a.Id, a.Kind, default, goal.Ref);
            else sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, prey?.Cell ?? _target);
        }
    }

    /// <summary>Calls the raid off; men still aboard are brought home and put down before they go back to the army.</summary>
    private void Fail(SupportContext c, ViewActor t, int tick, int pause)
    {
        _retryAt = Math.Max(_retryAt, tick + pause);
        if (CountAboard(t) == 0) { End(c, tick, pause); return; }
        _phase = Phase.Abort; _since = tick; _orderTick = 0;
    }

    private void Abort(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor t, int tick)
    {
        if (CountAboard(t) == 0 || tick - _since >= StuckTicks) { End(c, tick, 0); return; }
        if (tick - _orderTick < MoveOrderTicks) return;
        // near home, or after a while wherever it is: put them down
        if (!t.Underground && (SupportContext.Cheb(t.Cell, c.Rally) <= 6 || tick - _since >= StuckTicks / 2)) { Unload(k, sink, t, t.Cell, tick); return; }
        if (!t.Idle) return;
        _orderTick = tick;
        sink.Issue(CommandKind.Move, t.Id, t.Kind, c.Rally);
    }

    // ---- save ----------------------------------------------------------------------------------

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs);
        w.Write((byte)_phase); w.Write(_transport); w.Write(_prey);
        w.Write(_squad.Count);
        foreach (ulong key in _squad) w.Write(key);
        w.Write(_since); w.Write(_retryAt); w.Write(_loadedAt); w.Write(_orderTick); w.Write(_homeTick); w.Write(_progressAt); w.Write(_health);
        AiSnapshot.WriteCell(w, _target); AiSnapshot.WriteCell(w, _drop); AiSnapshot.WriteCell(w, _via); AiSnapshot.WriteCell(w, _last); AiSnapshot.WriteCell(w, _sent);
        w.Write(_hasVia); w.Write(_lost);
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32();
        _phase = (Phase)r.ReadByte(); _transport = r.ReadUInt64(); _prey = r.ReadUInt64();
        _squad.Clear();
        int n = AiSnapshot.Count(r);
        for (int i = 0; i < n; i++) _squad.Add(r.ReadUInt64());
        _since = r.ReadInt32(); _retryAt = r.ReadInt32(); _loadedAt = r.ReadInt32(); _orderTick = r.ReadInt32(); _homeTick = r.ReadInt32(); _progressAt = r.ReadInt32(); _health = r.ReadInt32();
        _target = AiSnapshot.ReadCell(r); _drop = AiSnapshot.ReadCell(r); _via = AiSnapshot.ReadCell(r); _last = AiSnapshot.ReadCell(r); _sent = AiSnapshot.ReadCell(r);
        _hasVia = r.ReadBoolean(); _lost = r.ReadInt32();
    }
}
