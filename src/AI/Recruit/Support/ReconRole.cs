// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): unarmed scouts (Informant, Survey Hover, Gyro). While no enemy structure is known they visit the places a base can be. Once one is known the
/// Informant stands hidden beside it, the Hover and the Gyro circle it out of gun reach, and with a wave out one of the two flyers runs ahead of it to spot.
/// The flyers and the Hover step back from anything that can hurt them; the Informant stops and vanishes instead.
/// </summary>
internal sealed class ReconRole : ISupportRole
{
    private const int Informant = 0, Hover = 1, Gyro = 2, Types = 3;
    private const int PerType = 1, MaxAlive = 2;                            // (tune) s73
    private const int HoverFromTick = 1200, HoverArmy = 6, OtherArmy = 10;  // (tune) s73
    private const int LossPause = 3600;                                     // (tune) s73
    private const int PostCells = 6, SideTicks = 1500;                      // (tune) s73: 6 so the Informant's sight of 5 reaches the structure
    private const int Standoff = 12, MinRing = 8, MaxRing = 30, RingTicks = 600, ScoutTicks = 1500, LeadCells = 6;   // (tune) s73
    private const int FleeCells = 5, FleeStep = 8, FleeTicks = 200, ArriveCells = 3, ReorderTicks = 100, StandSearch = 6;

    private static readonly (int X, int Y)[] Dir8 = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)];

    private struct Scout
    {
        public bool Had, Counted;
        public int LostAt, Step, Since, FleeUntil, IssuedAt, Health, RunUntil;
        public CellCoord Goal;
    }

    private readonly int[] _types = [-1, -1, -1];
    private readonly Scout[] _s = new Scout[Types];

    public ReconRole()
    {
        for (int i = 0; i < Types; i++) _s[i] = new Scout { LostAt = -LossPause, Goal = None, Step = i == Gyro ? 1 : 0 };
    }

    private static CellCoord None => new(-1, -1);

    public string Id => "recon";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew)
    {
        for (int i = 0; i < rules.Infantry.Count; i++)
            if (rules.Infantry[i].Id == "dir_informant" && rules.Infantry[i].Faction == faction) { _types[Informant] = i; crew.Add((ActorKind.Infantry, i)); }
        for (int i = 0; i < rules.Vehicles.Count; i++)
        {
            int n = rules.Vehicles[i].Id == "exp_survey_hover" ? Hover : rules.Vehicles[i].Id == "exp_gyro" ? Gyro : -1;
            if (n >= 0 && rules.Vehicles[i].Faction == faction) { _types[n] = i; crew.Add((ActorKind.Vehicle, i)); }
        }
    }

    private static ProductionCategory LaneOf(int n) =>
        n == Informant ? ProductionCategory.Infantry : n == Hover ? ProductionCategory.Vehicle : ProductionCategory.Aircraft;

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane)
    {
        int alive = 0;
        for (int n = 0; n < Types; n++) if (_types[n] >= 0) alive += SupportContext.Count(k, LaneOf(n), _types[n]);
        if (alive >= MaxAlive) return -1;
        for (int n = 0; n < Types; n++)
        {
            if (_types[n] < 0 || LaneOf(n) != lane) continue;
            if (SupportContext.Count(k, lane, _types[n]) >= PerType) continue;
            if (_s[n].Had || k.View.Tick - _s[n].LostAt < LossPause) continue;   // Had with none left: lost, and Think has not stamped it yet
            if (n == Hover ? k.View.Tick < HoverFromTick || k.Army.Count < HoverArmy || !HasRefinery(k) : k.Army.Count < OtherArmy) continue;
            if (k.Buildable(lane, _types[n])) return _types[n];
        }
        return -1;
    }

    private static bool HasRefinery(RecruitKnowledge k)
    {
        foreach (ViewActor b in k.Buildings) if (k.Rules.Buildings[b.TypeIndex].Refinery) return true;
        return false;
    }

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c)
    {
        int tick = k.View.Tick;
        bool gyroOut = Find(k, Gyro) is not null;
        for (int n = 0; n < Types; n++)
        {
            if (_types[n] < 0) continue;
            ref Scout s = ref _s[n];
            if (Find(k, n) is not ViewActor a)
            {
                if (s.Had) { s.Had = false; s.LostAt = tick; s.Goal = None; s.FleeUntil = s.RunUntil = s.Health = 0; }
                continue;
            }
            s.Had = true;
            if (a.Underground) continue;
            bool hurt = a.Health < s.Health;
            s.Health = a.Health;
            ViewActor? foe = Threat(k, a, n);
            if (n == Informant)
            {
                // unseen while it stands still: an Informant only runs once something has hurt it
                if (hurt) s.RunUntil = tick + FleeTicks;
                if (foe is ViewActor near && tick < s.RunUntil) { Flee(k, sink, c, a, n, near, ref s); continue; }
                if (foe is not null) { Hide(k, sink, a, ref s); continue; }
            }
            else if (foe is ViewActor gun) { Flee(k, sink, c, a, n, gun, ref s); continue; }
            if (tick < s.FleeUntil) continue;
            bool leads = c.Wave is not null && (n == Gyro || n == Hover && !gyroOut);
            if (leads) Lead(k, sink, c, a, n, ref s);
            else if (c.Known.Count == 0) Search(k, sink, c, a, n, ref s);
            else if (n == Informant) Post(k, sink, c, a, ref s);
            else Circle(k, sink, c, a, n, ref s);
        }
    }

    private ViewActor? Find(RecruitKnowledge k, int n)
    {
        if (_types[n] < 0) return null;
        ActorKind kind = n == Informant ? ActorKind.Infantry : ActorKind.Vehicle;
        foreach (ViewActor a in k.Crew) if (a.Kind == kind && a.TypeIndex == _types[n]) return a;
        return null;
    }

    // ---- the four things a scout does -----------------------------------------------------------

    /// <summary>No base known: walk the start places and corners in turn.</summary>
    private void Search(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor a, int n, ref Scout s)
    {
        if (c.Starts.Count == 0) return;
        int tick = k.View.Tick;
        CellCoord stop = c.Starts[s.Step % c.Starts.Count];
        bool there = SupportContext.Cheb(a.Cell, stop) <= ArriveCells || k.View.IsVisible(stop);
        if (there || s.Goal != None && tick - s.Since > ScoutTicks)
        {
            if (there && InView(k, a, n)) Jobs++;
            s.Step = (s.Step + 1) % c.Starts.Count;
            s.Since = tick;
            stop = c.Starts[s.Step];
        }
        if (Stand(k, stop, n) is not CellCoord to) { s.Step++; return; }
        if (s.Goal == None) s.Since = tick;
        Order(k, sink, a, to, ref s);
    }

    /// <summary>The Informant: a few cells from the known enemy structure nearest our side, on another side of it every so often.</summary>
    private void Post(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor a, ref Scout s)
    {
        int tick = k.View.Tick;
        CellCoord at = Nearest(c.Known, c.Rally);
        if (tick - s.Since >= SideTicks) { s.Step++; s.Since = tick; }
        int side = (s.Step % 3) switch { 0 => 0, 1 => 2, _ => 6 };   // our side, then either flank
        int dir = (Octant(c.Rally.X - at.X, c.Rally.Y - at.Y) + side) & 7;
        if (Stand(k, Clamp(k, at.X + Dir8[dir].X * PostCells, at.Y + Dir8[dir].Y * PostCells), Informant) is not CellCoord to) { s.Step++; return; }
        CountArrival(k, a, Informant, ref s);
        Order(k, sink, a, to, ref s);
    }

    /// <summary>Hover and Gyro: eight points round the known base, each pushed out until no gun that matters is near.</summary>
    private void Circle(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor a, int n, ref Scout s)
    {
        int tick = k.View.Tick;
        long x = 0, y = 0;
        foreach (ViewActor b in c.Known) { CellCoord m = b.Position.ToCell(); x += m.X; y += m.Y; }
        var centre = new CellCoord((int)(x / c.Known.Count), (int)(y / c.Known.Count));
        if (s.Goal != None && (SupportContext.Cheb(a.Cell, s.Goal) <= ArriveCells || tick - s.Since > RingTicks))
        {
            CountArrival(k, a, n, ref s);
            s.Step++; s.Since = tick; s.Goal = None;
        }
        if (s.Goal != None) { Order(k, sink, a, s.Goal, ref s); return; }
        for (int tries = 0; tries < Dir8.Length; tries++, s.Step++)
        {
            (int dx, int dy) = Dir8[s.Step & 7];
            int d = MinRing;
            CellCoord p = Clamp(k, centre.X + dx * d, centre.Y + dy * d);
            while (d < MaxRing && Guarded(k, c, p, n)) { d += 2; p = Clamp(k, centre.X + dx * d, centre.Y + dy * d); }
            if (Guarded(k, c, p, n) || Stand(k, p, n) is not CellCoord to || SupportContext.Cheb(a.Cell, to) <= ArriveCells) continue;
            s.Since = tick;
            Order(k, sink, a, to, ref s);
            return;
        }
    }

    /// <summary>With the wave out: a few cells ahead of its middle, toward the enemy, so ships and guns have a spotter.</summary>
    private void Lead(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor a, int n, ref Scout s)
    {
        CellCoord wave = c.Wave!.Value;
        CellCoord enemy = c.Known.Count > 0 ? Nearest(c.Known, wave) : c.Starts.Count > 0 ? c.Starts[0] : wave;
        int far = Math.Max(1, SupportContext.Cheb(wave, enemy)), lead = Math.Min(LeadCells, far);
        CellCoord p = Clamp(k, wave.X + (enemy.X - wave.X) * lead / far, wave.Y + (enemy.Y - wave.Y) * lead / far);
        if (Stand(k, p, n) is not CellCoord to) return;
        CountArrival(k, a, n, ref s);
        if (s.Goal != None && SupportContext.Cheb(to, s.Goal) < ArriveCells) to = s.Goal;
        Order(k, sink, a, to, ref s);
    }

    /// <summary>The Informant with enemies close: stop and vanish where it is, and watch from there.</summary>
    private void Hide(RecruitKnowledge k, ICommandSink sink, ViewActor a, ref Scout s)
    {
        int tick = k.View.Tick;
        s.FleeUntil = tick + FleeTicks;
        if (!a.Idle && tick - s.IssuedAt >= ReorderTicks / 4)
        {
            s.IssuedAt = tick; s.Goal = a.Cell; s.Counted = false;
            sink.Issue(CommandKind.Stop, a.Id, a.Kind);
            return;
        }
        if (a.Idle) CountArrival(k, a, Informant, ref s);
    }

    private void Flee(RecruitKnowledge k, ICommandSink sink, SupportContext c, ViewActor a, int n, ViewActor foe, ref Scout s)
    {
        bool fleeing = k.View.Tick < s.FleeUntil;
        s.FleeUntil = k.View.Tick + FleeTicks;
        if (fleeing && s.Goal != None && SupportContext.Cheb(a.Cell, s.Goal) > 2) { Order(k, sink, a, s.Goal, ref s); return; }
        int far = SupportContext.Cheb(a.Cell, c.Rally);
        CellCoord p = far > FleeStep
            ? new CellCoord(a.Cell.X + (c.Rally.X - a.Cell.X) * FleeStep / far, a.Cell.Y + (c.Rally.Y - a.Cell.Y) * FleeStep / far)
            : Clamp(k, a.Cell.X + Math.Sign(a.Cell.X - foe.Cell.X) * FleeStep, a.Cell.Y + Math.Sign(a.Cell.Y - foe.Cell.Y) * FleeStep);
        if (Stand(k, p, n) is CellCoord to) Order(k, sink, a, to, ref s);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private void CountArrival(RecruitKnowledge k, ViewActor a, int n, ref Scout s)
    {
        if (s.Counted || s.Goal == None || SupportContext.Cheb(a.Cell, s.Goal) > ArriveCells || !InView(k, a, n)) return;
        s.Counted = true; Jobs++;
    }

    private bool InView(RecruitKnowledge k, ViewActor a, int n)
    {
        int sight = n == Informant ? k.Rules.Infantry[_types[n]].Sight : k.Rules.Vehicles[_types[n]].Sight;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || e.Ghost) continue;
            // a structure is in view when any cell of it is
            CellCoord near = e.Kind == ActorKind.Building
                ? new CellCoord(Math.Clamp(a.Cell.X, e.Cell.X, e.Cell.X + e.FootprintW - 1), Math.Clamp(a.Cell.Y, e.Cell.Y, e.Cell.Y + e.FootprintH - 1))
                : e.Cell;
            if (SupportContext.Cheb(near, a.Cell) <= sight) return true;
        }
        return false;
    }

    private static void Order(RecruitKnowledge k, ICommandSink sink, ViewActor a, CellCoord to, ref Scout s)
    {
        int tick = k.View.Tick;
        if (to == s.Goal)
        {
            if (!a.Idle || SupportContext.Cheb(a.Cell, to) <= 2 || tick - s.IssuedAt < ReorderTicks) return;
        }
        else s.Counted = false;
        s.Goal = to; s.IssuedAt = tick;
        sink.Issue(CommandKind.Move, a.Id, a.Kind, to);
    }

    private static bool Hits(RecruitKnowledge k, int weapon, bool air)
    {
        if (weapon < 0) return false;
        WeaponType w = k.Rules.Weapons[weapon];
        return w.Damage > 0 && (w.Targets == WeaponTargets.Both || w.Targets == (air ? WeaponTargets.Air : WeaponTargets.Ground));
    }

    private static bool CanHit(RecruitKnowledge k, ViewActor e, bool air)
    {
        if (e.Kind == ActorKind.Building) return Hits(k, k.Rules.Buildings[e.TypeIndex].PrimaryWeapon, air);
        if (e.Kind == ActorKind.Infantry) return Hits(k, k.Rules.Infantry[e.TypeIndex].PrimaryWeapon, air);
        VehicleType v = k.Rules.Vehicles[e.TypeIndex];
        return Hits(k, v.PrimaryWeapon, air) || Hits(k, v.SecondaryWeapon, air) || Hits(k, v.TertiaryWeapon, air);
    }

    private static ViewActor? Threat(RecruitKnowledge k, ViewActor a, int n)
    {
        ViewActor? pick = null; int best = FleeCells + 1;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || e.Ghost) continue;
            int d = SupportContext.Cheb(e.Position.ToCell(), a.Cell);
            if (d < best && CanHit(k, e, n == Gyro)) { best = d; pick = e; }
        }
        return pick;
    }

    /// <summary>A known armed structure (for the Gyro also anything in view that shoots at aircraft) within the standoff of a place.</summary>
    private static bool Guarded(RecruitKnowledge k, SupportContext c, CellCoord p, int n)
    {
        foreach (ViewActor b in c.Known)
        {
            if (SupportContext.Cheb(b.Position.ToCell(), p) >= Standoff) continue;
            if (CanHit(k, b, false) || n == Gyro && CanHit(k, b, true)) return true;
        }
        if (n == Gyro)
            foreach (ViewActor e in k.Visible)
                if (e.Relation == Relation.Enemy && SupportContext.Cheb(e.Position.ToCell(), p) < Standoff && CanHit(k, e, true)) return true;
        return false;
    }

    private static CellCoord Nearest(List<ViewActor> list, CellCoord from)
    {
        CellCoord pick = from; int best = int.MaxValue;
        foreach (ViewActor b in list)
        {
            CellCoord m = b.Position.ToCell();
            int d = SupportContext.Cheb(m, from);
            if (d < best) { best = d; pick = m; }
        }
        return pick;
    }

    private static int Octant(int dx, int dy)
    {
        int sx = 2 * Math.Abs(dx) >= Math.Abs(dy) ? Math.Sign(dx) : 0, sy = 2 * Math.Abs(dy) >= Math.Abs(dx) ? Math.Sign(dy) : 0;
        for (int i = 0; i < Dir8.Length; i++) if (Dir8[i].X == sx && Dir8[i].Y == sy) return i;
        return 0;
    }

    private static CellCoord Clamp(RecruitKnowledge k, int x, int y) =>
        new(Math.Clamp(x, 1, k.View.MapWidth - 2), Math.Clamp(y, 1, k.View.MapHeight - 2));

    /// <summary>The nearest cell to a place that the scout can stand on, or null.</summary>
    private static CellCoord? Stand(RecruitKnowledge k, CellCoord at, int n)
    {
        at = Clamp(k, at.X, at.Y);
        if (n == Gyro) return at;
        Locomotion loco = n == Informant ? Locomotion.Foot : Locomotion.Hover;
        for (int r = 0; r <= StandSearch; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    var p = new CellCoord(at.X + dx, at.Y + dy);
                    if (k.View.InMap(p) && k.View.IsPassable(p, loco)) return p;
                }
        return null;
    }

    public void Snapshot(BinaryWriter w)
    {
        w.Write(Jobs);
        foreach (Scout s in _s)
        {
            w.Write(s.Had); w.Write(s.Counted); w.Write(s.LostAt); w.Write(s.Step); w.Write(s.Since); w.Write(s.FleeUntil); w.Write(s.IssuedAt); w.Write(s.Health); w.Write(s.RunUntil);
            AiSnapshot.WriteCell(w, s.Goal);
        }
    }

    public void Restore(BinaryReader r)
    {
        Jobs = r.ReadInt32();
        for (int i = 0; i < Types; i++)
            _s[i] = new Scout
            {
                Had = r.ReadBoolean(), Counted = r.ReadBoolean(), LostAt = r.ReadInt32(), Step = r.ReadInt32(), Since = r.ReadInt32(),
                FleeUntil = r.ReadInt32(), IssuedAt = r.ReadInt32(), Health = r.ReadInt32(), RunUntil = r.ReadInt32(), Goal = AiSnapshot.ReadCell(r),
            };
    }
}
