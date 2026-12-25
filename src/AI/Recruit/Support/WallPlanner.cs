// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S74 (D-457): walls, gates and the Directorate's Bunker Walls. Each defence gets a short screen on the side the enemy comes from: a straight line of up to five pieces, one
/// free cell in front of the gun, with a gate in the middle where the faction has one; when that side is taken, one of the other sides. A piece goes up only on open ground
/// (no structure, no ore and no rough terrain next to it) and clear of factory exits, refinery docks and the way to the ore, so walls can never shut in the side's own units:
/// there is always a free cell all round every screen.
/// With money to spare power plants, silos and tech structures get one too. Bought out of surplus, one piece at a time, when the build order has nothing else to do. The Expedition has no wall pieces.
/// </summary>
internal sealed class WallPlanner
{
    internal const int MinArmyValue = 4000, Spare = 500, MaxScreens = 6, MinPieces = 3, RetryTicks = 1800, Plenty = 1500;   // (tune) s74
    /// <summary>Cells kept free around a factory exit or refinery dock, and either side of the straight line from a refinery to its ore.</summary>
    private const int ClearOfDoors = 3, ClearOfRoute = 1, OreSearch = 24;   // (tune) s74

    private readonly List<(CellCoord Cell, bool Gate)> _left = new();
    private readonly List<CellCoord> _done = new();   // cells of the defences that have a screen
    private int _screens, _placed, _retry;
    private int _wall = -2, _gate = -1;

    /// <summary>Wall and gate pieces placed.</summary>
    public int Placed => _placed;

    private void Resolve(SimRules r, Faction f)
    {
        _wall = -1;
        for (int t = 0; t < r.Buildings.Count; t++)
        {
            BuildingType b = r.Buildings[t];
            if (b.Faction != f) continue;
            if (b.Wall && !b.Gate && _wall < 0) _wall = t;   // a gate counts as a wall piece in the rules
            if (b.Gate && _gate < 0) _gate = t;
        }
    }

    /// <summary>The wall piece to buy next, or -1.</summary>
    public int Next(RecruitKnowledge k, SupportContext c, Faction f)
    {
        if (_wall == -2) Resolve(k.Rules, f);
        if (_wall < 0 || !k.HaveYard || c.Planner.OwnArmyValue < MinArmyValue || c.Planner.CommandBehind || k.Hud.Cash + k.Hud.Stored < Spare) return -1;
        Drop(k);
        if (_left.Count == 0 && !Plan(k, c)) return -1;
        int type = TypeOf(_left[0].Gate);
        return k.Buildable(k.Rules.Buildings[type].Category, type) ? type : -1;
    }

    /// <summary>Where a finished piece goes: the first planned cell of its kind that is still free.</summary>
    public bool Place(RecruitKnowledge k, Faction f, int type, out CellCoord cell)
    {
        if (_wall == -2) Resolve(k.Rules, f);   // a loaded game may start with a finished piece
        for (int i = 0; i < _left.Count; i++)
        {
            if (TypeOf(_left[i].Gate) != type || !k.View.CanPlace(type, _left[i].Cell)) continue;
            cell = _left[i].Cell;
            _left.RemoveAt(i);
            _placed++;
            return true;
        }
        cell = default;
        return false;
    }

    private int TypeOf(bool gate) => gate && _gate >= 0 ? _gate : _wall;

    // A piece whose cell has been taken by a structure since it was planned is forgotten (a unit standing there only delays it).
    private void Drop(RecruitKnowledge k)
    {
        for (int i = _left.Count - 1; i >= 0; i--)
            if (Built(k, _left[i].Cell)) _left.RemoveAt(i);
    }

    private static bool Built(RecruitKnowledge k, CellCoord c)
    {
        foreach (ViewActor b in k.Buildings) if (Distance(b, c) == 0) return true;
        return false;
    }

    private bool Plan(RecruitKnowledge k, SupportContext c)
    {
        if (_screens >= MaxScreens || k.View.Tick < _retry) return false;
        bool plenty = k.Hud.Cash + k.Hud.Stored >= Plenty;
        for (int pass = 0; pass < (plenty ? 2 : 1); pass++)   // the guns first; with money to spare also what stands beside them (power, silos, tech)
            foreach (ViewActor d in k.Buildings)
            {
                BuildingType t = k.Rules.Buildings[d.TypeIndex];
                if (t.IsFieldGun || t.Wall || t.Gate || t.Produces != null || t.Refinery || (SiegePlan.IsDefence(k.Rules, t) != (pass == 0)) || _done.Contains(d.Cell) || !Screen(k, c, d)) continue;
                _done.Add(d.Cell);
                _screens++;
                return true;
            }
        _retry = k.View.Tick + RetryTicks;   // the base changes: look again later
        return false;
    }

    private bool Screen(RecruitKnowledge k, SupportContext c, ViewActor d)
    {
        // the side the enemy comes from: his nearest known structure, else the middle of the map
        var toward = new CellCoord(k.View.MapWidth / 2, k.View.MapHeight / 2);
        int best = int.MaxValue;
        foreach (ViewActor e in c.Known)
        {
            int far = SupportContext.Cheb(e.Cell, d.Cell);
            if (far < best) { best = far; toward = e.Cell; }
        }
        int w = d.FootprintW, h = d.FootprintH, mx = d.Cell.X + w / 2, my = d.Cell.Y + h / 2;
        int dx = toward.X - mx, dy = toward.Y - my;
        bool wide = Math.Abs(dx) >= Math.Abs(dy);   // the enemy is more to the east or west than to the north or south
        for (int side = 0; side < 3; side++)   // facing him, then the nearer flank, then the other one; never the back
        {
            bool eastWest = side == 0 ? wide : !wide;
            bool plus = eastWest ? dx >= 0 : dy >= 0;
            if (side == 2) plus = !plus;
            _left.Clear();
            for (int i = -2; i <= 2; i++)
            {
                CellCoord p = eastWest ? new CellCoord(plus ? d.Cell.X + w + 1 : d.Cell.X - 2, my + i) : new CellCoord(mx + i, plus ? d.Cell.Y + h + 1 : d.Cell.Y - 2);
                if (Open(k, p)) _left.Add((p, i == 0 && _gate >= 0));
            }
            if (_left.Count >= MinPieces) return true;
        }
        _left.Clear();
        return false;
    }

    private bool Open(RecruitKnowledge k, CellCoord p)
    {
        if (!k.View.CanPlace(_wall, p)) return false;
        for (int y = p.Y - 1; y <= p.Y + 1; y++)
            for (int x = p.X - 1; x <= p.X + 1; x++)
            {
                var n = new CellCoord(x, y);
                if (!k.View.InMap(n) || !k.View.IsPassable(n, Locomotion.Tracked) || k.View.OverlayAt(n) != OverlayKind.None) return false;
            }
        foreach (ViewActor b in k.Buildings)
        {
            if (Distance(b, p) <= 1) return false;
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (t.Produces != null && NearDoor(k, b, t, t.Exit, p) || t.Refinery && NearDoor(k, b, t, t.Dock, p)) return false;
            if (t.Refinery && NearestOre(k, b.Cell) is CellCoord ore && NearLine(p, b.Cell, ore)) return false;
        }
        return true;
    }

    private static bool NearDoor(RecruitKnowledge k, ViewActor b, BuildingType t, CellCoord rel, CellCoord p)
    {
        CellCoord o = k.View.OrientedOffset(rel, t.FootprintW, t.FootprintH, b.Cell);
        return SupportContext.Cheb(new CellCoord(b.Cell.X + o.X, b.Cell.Y + o.Y), p) <= ClearOfDoors;
    }

    private static CellCoord? NearestOre(RecruitKnowledge k, CellCoord from)
    {
        CellCoord? found = null;
        int best = int.MaxValue;
        for (int y = from.Y - OreSearch; y <= from.Y + OreSearch; y++)
            for (int x = from.X - OreSearch; x <= from.X + OreSearch; x++)
            {
                var n = new CellCoord(x, y);
                if (!k.View.InMap(n) || k.View.OverlayAt(n) is not (OverlayKind.Ashfall or OverlayKind.Pitchblende)) continue;
                int d = (x - from.X) * (x - from.X) + (y - from.Y) * (y - from.Y);
                if (d < best) { best = d; found = n; }
            }
        return found;
    }

    // Within ClearOfRoute cells of the segment a-b (integer steps along the longer axis).
    private static bool NearLine(CellCoord p, CellCoord a, CellCoord b)
    {
        int dx = b.X - a.X, dy = b.Y - a.Y, n = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        for (int i = 0; i <= n; i++)
            if (Math.Max(Math.Abs(a.X + dx * i / n - p.X), Math.Abs(a.Y + dy * i / n - p.Y)) <= ClearOfRoute) return true;
        return false;
    }

    private static int Distance(ViewActor b, CellCoord c) =>
        Math.Max(Math.Max(0, Math.Max(b.Cell.X - c.X, c.X - (b.Cell.X + b.FootprintW - 1))), Math.Max(0, Math.Max(b.Cell.Y - c.Y, c.Y - (b.Cell.Y + b.FootprintH - 1))));

    internal void Snapshot(BinaryWriter w)
    {
        w.Write(_screens); w.Write(_placed); w.Write(_retry);
        w.Write(_left.Count); foreach (var (c, g) in _left) { AiSnapshot.WriteCell(w, c); w.Write(g); }
        w.Write(_done.Count); foreach (CellCoord c in _done) AiSnapshot.WriteCell(w, c);
    }

    internal void Restore(BinaryReader r)
    {
        _screens = r.ReadInt32(); _placed = r.ReadInt32(); _retry = r.ReadInt32();
        _left.Clear(); _done.Clear();
        for (int i = AiSnapshot.Count(r); i > 0; i--) { CellCoord c = AiSnapshot.ReadCell(r); _left.Add((c, r.ReadBoolean())); }
        for (int i = AiSnapshot.Count(r); i > 0; i--) _done.Add(AiSnapshot.ReadCell(r));
    }
}
