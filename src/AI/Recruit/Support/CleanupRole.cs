// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): the Authority's clean-up trucks. Decon: when radiation lies on the base, the ore fields near it or round the waiting army, one truck sprays it
/// away, nearest cell first. Foam: against a Directorate that digs, one truck keeps foam beside the yard, factory and refinery so nothing surfaces there.
/// </summary>
internal sealed class CleanupRole : ISupportRole
{
    private const int HotCells = 6, HotTicks = 200, ScanTicks = 200, KeptCells = 64;                  // (tune) s73
    private const int BaseCells = 14, ArmyCells = 8, OreCells = 5, HomeCells = 24;                     // (tune) s73
    private const int DigNearCells = 20, FoamFromTick = 9000, FoamCash = 1500, FoamLasts = 400;        // (tune) s73; FoamLasts is the warhead's foam_ticks
    private const int FireCells = 8, SafeCells = 6, LossPause = 2400, ReorderTicks = 60, GiveUpTicks = 600, PerStructure = 3;

    private int _decon = -1, _foam = -1;
    private bool _directorate, _dug;          // seen: the enemy is the Directorate; it has dug near our base
    private bool _hadDecon, _hadFoam;
    private int _lostDecon = -LossPause, _lostFoam = -LossPause, _nextScan, _hotSince = -1;
    private readonly List<CellCoord> _hot = new();
    private CellCoord _spot, _nozzle;         // the decon target and the foam target
    private int _spotAt = -1, _nozzleAt = -1; // since when (-1 = none)
    private int _spotSent, _nozzleSent, _walkSent;
    private readonly Dictionary<ulong, int> _foamed = new();

    public string Id => "cleanup";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        for (int i = 0; i < rules.Vehicles.Count; i++)
        {
            string id = rules.Vehicles[i].Id;
            if (rules.Vehicles[i].Faction != faction || id != "auth_decon_truck" && id != "auth_foam_truck") continue;
            if (id == "auth_decon_truck") _decon = i; else _foam = i;
            crew.Add((ActorKind.Vehicle, i));
        }
    }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        if (lane != ProductionCategory.Vehicle) return -1;
        int tick = k.View.Tick;
        if (_decon >= 0 && !_hadDecon && tick - _lostDecon >= LossPause && _hotSince >= 0 && tick - _hotSince >= HotTicks
            && SupportContext.Count(k, lane, _decon) == 0 && k.Buildable(lane, _decon)) return _decon;
        if (_foam >= 0 && !_hadFoam && tick - _lostFoam >= LossPause && (_dug || _directorate && tick >= FoamFromTick && k.Hud.Cash > FoamCash)
            && SupportContext.Count(k, lane, _foam) == 0 && k.Buildable(lane, _foam)) return _foam;
        return -1;
    }

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_decon < 0 && _foam < 0) return;
        int tick = k.View.Tick;
        if (tick >= _nextScan)
        {
            _nextScan = tick + ScanTicks;
            if (_decon >= 0) Scan(k, c);
            if (_foam >= 0) Watch(k, c);
        }
        Decon(k, sink, c);
        Foam(k, sink, c);
    }

    private static ViewActor? Find(RecruitKnowledge k, int type)
    {
        foreach (ViewActor a in k.Crew) if (a.Kind == ActorKind.Vehicle && a.TypeIndex == type) return a;
        return null;
    }

    // ---- decontamination ------------------------------------------------------------------------

    /// <summary>The hot cells the side knows of that matter to it.</summary>
    private void Scan(RecruitKnowledge k, SupportContext c)
    {
        int level = k.Rules.Radiation.DamageThreshold;
        _hot.Clear();
        for (int y = 0; y < k.View.MapHeight && _hot.Count < KeptCells; y++)
            for (int x = 0; x < k.View.MapWidth && _hot.Count < KeptCells; x++)
            {
                var p = new CellCoord(x, y);
                if (k.View.RadiationAt(p) >= level && Matters(k, c, p)) _hot.Add(p);
            }
        if (_hot.Count < HotCells) _hotSince = -1;
        else if (_hotSince < 0) _hotSince = k.View.Tick;
    }

    private static bool Matters(RecruitKnowledge k, SupportContext c, CellCoord p)
    {
        if (c.Wave is null && k.Army.Count > 0 && SupportContext.Cheb(p, c.Rally) <= ArmyCells) return true;
        foreach (ViewActor b in k.Buildings)
            if (!k.Rules.Buildings[b.TypeIndex].Wall && SupportContext.Cheb(p, b.Cell) <= BaseCells) return true;
        foreach (ViewActor h in k.Harvesters)
            if (k.HaveYard && SupportContext.Cheb(h.Cell, k.Yard) <= HomeCells && SupportContext.Cheb(p, h.Cell) <= OreCells) return true;
        return false;
    }

    private void Decon(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_decon < 0) return;
        int tick = k.View.Tick;
        if (Find(k, _decon) is not ViewActor a)
        {
            if (_hadDecon) { _hadDecon = false; _lostDecon = tick; _spotAt = -1; }
            return;
        }
        _hadDecon = true;
        int level = k.Rules.Radiation.DamageThreshold;
        for (int i = _hot.Count - 1; i >= 0; i--)   // no longer hot; the truck gets the credit for what is beside it (the splash clears neighbors too)
            if (k.View.IsVisible(_hot[i]) && k.View.RadiationAt(_hot[i]) < level)
            {
                if (SupportContext.Cheb(_hot[i], a.Cell) <= 3) Jobs++;
                _hot.RemoveAt(i);
            }
        if (SupportContext.ArmedEnemies(k, a.Cell, SafeCells) > 0) { _spotAt = -1; Home(sink, a, c, true); return; }
        if (_spotAt >= 0 && !_hot.Contains(_spot)) _spotAt = -1;
        if (_spotAt >= 0 && tick - _spotAt > GiveUpTicks) { _hot.Remove(_spot); _spotAt = -1; }   // cannot get there
        if (_spotAt >= 0 && SupportContext.ArmedEnemies(k, _spot, FireCells) > 0) _spotAt = -1;
        if (_spotAt < 0)
        {
            int best = int.MaxValue;
            foreach (CellCoord p in _hot)
            {
                int d = SupportContext.Cheb(p, a.Cell);
                if (d >= best || SupportContext.ArmedEnemies(k, p, FireCells) > 0) continue;
                best = d; _spot = p; _spotAt = tick;
            }
        }
        if (_spotAt < 0) { Home(sink, a, c, false); return; }
        bool spraying = a.Mission == MissionKind.AttackGround;
        if (_spotAt == tick || !spraying && tick - _spotSent >= ReorderTicks)
        {
            _spotSent = tick;
            sink.Issue(CommandKind.AttackGround, a.Id, a.Kind, _spot);
        }
    }

    private static void Home(ICommandSink sink, ViewActor a, SupportContext c, bool now)
    {
        if ((now ? a.Mission != MissionKind.Move : a.Idle) && SupportContext.Cheb(a.Cell, c.Rally) > 4)
            sink.Issue(CommandKind.Move, a.Id, a.Kind, c.Rally);
    }

    // ---- foam -----------------------------------------------------------------------------------

    /// <summary>Notes what has been seen of the enemy: who it is, and whether it digs near us.</summary>
    private void Watch(RecruitKnowledge k, SupportContext c)
    {
        foreach (ViewActor e in c.Known) See(k, e);
        foreach (ViewActor e in k.Visible) if (e.Relation == Relation.Enemy) See(k, e);
    }

    private void See(RecruitKnowledge k, ViewActor e)
    {
        (Faction f, bool digs) = e.Kind switch
        {
            ActorKind.Building => (k.Rules.Buildings[e.TypeIndex].Faction, k.Rules.Buildings[e.TypeIndex].Entrance != TunnelSize.None),
            ActorKind.Vehicle => (k.Rules.Vehicles[e.TypeIndex].Faction, k.Rules.Vehicles[e.TypeIndex].Locomotion == Locomotion.Burrow),
            _ => (k.Rules.Infantry[e.TypeIndex].Faction, false),
        };
        if (f != Faction.Directorate) return;
        _directorate = true;
        if (!digs || _dug) return;
        foreach (ViewActor b in k.Buildings)
            if (SupportContext.Cheb(b.Cell, e.Cell) <= DigNearCells) { _dug = true; return; }
    }

    private void Foam(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        if (_foam < 0) return;
        int tick = k.View.Tick;
        if (Find(k, _foam) is not ViewActor a)
        {
            if (_hadFoam) { _hadFoam = false; _lostFoam = tick; _nozzleAt = -1; }
            return;
        }
        _hadFoam = true;
        if (SupportContext.ArmedEnemies(k, a.Cell, SafeCells) > 0) { _nozzleAt = -1; Home(sink, a, c, true); return; }
        bool spraying = a.Mission == MissionKind.AttackGround;
        if (_nozzleAt >= 0)
        {
            // the sim ends the order once the cell is foamed: an idle truck beside its cell has done it
            bool done = _nozzleSent >= _nozzleAt && !spraying && tick - _nozzleSent >= 20 && SupportContext.Cheb(a.Cell, _nozzle) <= 2;
            if (done) Jobs++;
            if (done || tick - _nozzleAt > GiveUpTicks) { _foamed[Key(_nozzle)] = tick; _nozzleAt = -1; }
        }
        if (_nozzleAt < 0)
        {
            foreach (CellCoord p in Ring(k, c))
            {
                if (_foamed.TryGetValue(Key(p), out int at) && tick - at < FoamLasts || SupportContext.ArmedEnemies(k, p, SafeCells) > 0) continue;
                _nozzle = p; _nozzleAt = tick; _nozzleSent = -1; _walkSent = -ReorderTicks;
                break;
            }
            if (_nozzleAt < 0) return;
        }
        // drive there first: the path round a structure is the Move order's job, the spray order only closes the last step
        if (SupportContext.Cheb(a.Cell, _nozzle) > 1)
        {
            if (tick - _walkSent < ReorderTicks || a.Mission == MissionKind.Move && _walkSent >= _nozzleAt) return;
            _walkSent = tick;
            sink.Issue(CommandKind.Move, a.Id, a.Kind, _nozzle);
        }
        else if (_nozzleSent < _nozzleAt || !spraying && tick - _nozzleSent >= ReorderTicks)
        {
            _nozzleSent = tick;
            sink.Issue(CommandKind.AttackGround, a.Id, a.Kind, _nozzle);
        }
    }

    private static ulong Key(CellCoord c) => (ulong)(uint)c.X << 32 | (uint)c.Y;

    private static readonly string[] Dear = ["auth_factory", "auth_refinery", "auth_conyard"];

    /// <summary>The short list: a few cells one step out from the factory, refinery and yard, those toward the enemy. None near a factory exit or a dock.</summary>
    private static List<CellCoord> Ring(RecruitKnowledge k, SupportContext c)
    {
        var list = new List<CellCoord>();
        CellCoord enemy = c.Known.Count > 0 ? c.Known[0].Cell : c.Starts.Count > 0 ? c.Starts[0] : new CellCoord(k.View.MapWidth / 2, k.View.MapHeight / 2);
        var side = new List<(int D, int Y, int X)>();
        foreach (string id in Dear)
            foreach (ViewActor b in k.Buildings)
            {
                if (k.Rules.Buildings[b.TypeIndex].Id != id) continue;
                side.Clear();
                for (int y = b.Cell.Y - 1; y <= b.Cell.Y + b.FootprintH; y++)
                    for (int x = b.Cell.X - 1; x <= b.Cell.X + b.FootprintW; x++)
                    {
                        bool edge = x == b.Cell.X - 1 || x == b.Cell.X + b.FootprintW || y == b.Cell.Y - 1 || y == b.Cell.Y + b.FootprintH;
                        var p = new CellCoord(x, y);
                        if (edge && k.View.InMap(p) && k.View.IsPassable(p, Locomotion.Tracked) && !Built(k, p) && !Doorway(k, p))
                            side.Add(((x - enemy.X) * (x - enemy.X) + (y - enemy.Y) * (y - enemy.Y), y, x));
                    }
                side.Sort();   // a total order
                int taken = 0;
                foreach (var (_, y, x) in side)
                {
                    var p = new CellCoord(x, y);
                    bool covered = false;
                    foreach (CellCoord q in list) covered |= SupportContext.Cheb(p, q) <= 2;   // one spray covers three cells across
                    if (covered) continue;
                    list.Add(p);
                    if (++taken >= PerStructure) break;
                }
                break;
            }
        return list;
    }

    /// <summary>True when one of our structures stands on the cell: a truck cannot drive there.</summary>
    private static bool Built(RecruitKnowledge k, CellCoord p)
    {
        foreach (ViewActor b in k.Buildings)
            if (p.X >= b.Cell.X && p.X < b.Cell.X + b.FootprintW && p.Y >= b.Cell.Y && p.Y < b.Cell.Y + b.FootprintH) return true;
        return false;
    }

    /// <summary>True when a spray here would lay foam on a factory exit or a refinery dock (it slows our own units).</summary>
    private static bool Doorway(RecruitKnowledge k, CellCoord p)
    {
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (t.Produces is null && !t.Refinery) continue;
            CellCoord rel = k.View.OrientedOffset(t.Refinery ? t.Dock : t.Exit, t.FootprintW, t.FootprintH, b.Cell);
            if (SupportContext.Cheb(p, new CellCoord(b.Cell.X + rel.X, b.Cell.Y + rel.Y)) <= 2) return true;
        }
        return false;
    }

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs);
        w.Write(_directorate); w.Write(_dug); w.Write(_hadDecon); w.Write(_hadFoam);
        w.Write(_lostDecon); w.Write(_lostFoam); w.Write(_nextScan); w.Write(_hotSince);
        w.Write(_hot.Count);
        foreach (CellCoord p in _hot) AiSnapshot.WriteCell(w, p);
        AiSnapshot.WriteCell(w, _spot); w.Write(_spotAt); w.Write(_spotSent);
        AiSnapshot.WriteCell(w, _nozzle); w.Write(_nozzleAt); w.Write(_nozzleSent); w.Write(_walkSent);
        AiSnapshot.WriteMap(w, _foamed, (bw, v) => bw.Write(v));
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32();
        _directorate = r.ReadBoolean(); _dug = r.ReadBoolean(); _hadDecon = r.ReadBoolean(); _hadFoam = r.ReadBoolean();
        _lostDecon = r.ReadInt32(); _lostFoam = r.ReadInt32(); _nextScan = r.ReadInt32(); _hotSince = r.ReadInt32();
        _hot.Clear();
        for (int i = AiSnapshot.Count(r); i > 0; i--) _hot.Add(AiSnapshot.ReadCell(r));
        _spot = AiSnapshot.ReadCell(r); _spotAt = r.ReadInt32(); _spotSent = r.ReadInt32();
        _nozzle = AiSnapshot.ReadCell(r); _nozzleAt = r.ReadInt32(); _nozzleSent = r.ReadInt32(); _walkSent = r.ReadInt32();
        AiSnapshot.ReadMap(r, _foamed, br => br.ReadInt32());
    }
}
