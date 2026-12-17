// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// Deterministic structure placement for the Recruit AI: candidates are every top-left cell within SearchRadius of the
/// yard, ordered by distance (turrets: by distance to the map centre, i.e. the front), then by distance to the map centre, then (y, x) in an order mirrored for a yard past the centre. A candidate must pass
/// <see cref="PlayerView.CanPlace"/> (terrain, occupancy, region sealing and the build radius: the AI never re-implements
/// those rules). Four tiers of extra care are tried in turn: (0) a gap of two or more cells to every other building and the lanes kept
/// free, (1) no one-cell gap (A-11: a gap of exactly one cell between two of the AI's own buildings is a 1-wide corridor where units
/// and harvesters meet head-on and jam; touching is fine) and the lanes kept free, (2) lanes only, (3) anything legal. Lanes = the cells in front of every factory/barracks exit and refinery dock
/// (3 wide, 4 deep) so units and harvesters can always get out.
/// </summary>
internal sealed class PlacementSearch
{
    internal const int SearchRadius = 12;
    internal const int WideSearchRadius = 24;
    private const int LaneHalfWidth = 1, LaneDepth = 4;
    private const int OutletWidth = 2, OutletRows = 2;   // S18-AI-NEW-3: the lane's mouth widens toward the open side (the map centre)

    private readonly record struct Rect(int X0, int Y0, int X1, int Y1)
    {
        public bool Intersects(Rect o) => X0 <= o.X1 && o.X0 <= X1 && Y0 <= o.Y1 && o.Y0 <= Y1;
        public Rect Grow(int n) => new(X0 - n, Y0 - n, X1 + n, Y1 + n);
    }

    private readonly List<Rect> _blocks = new();
    private readonly List<Rect> _lanes = new();
    private readonly List<Rect> _mouths = new();   // D-157: the single dock / exit cells themselves; no tier may build on them
    private readonly List<(long Score, long Centre, int X, int Y)> _cands = new();

    /// <summary>Finds a legal top-left for <paramref name="type"/> near the yard, or false if none exists.</summary>
    public bool Find(RecruitKnowledge k, int type, bool towardCentre, out CellCoord cell) => Find(k, type, towardCentre, null, out cell);

    /// <summary>s24 (D-241 ExpandTo): the legal site nearest <paramref name="target"/> within the wide window around the yard (the sim's build radius still decides what is legal).</summary>
    public bool FindNear(RecruitKnowledge k, int type, CellCoord target, out CellCoord cell) => Find(k, type, false, target, out cell);

    private bool Find(RecruitKnowledge k, int type, bool towardCentre, CellCoord? target, out CellCoord cell)
    {
        SimRules rules = k.Rules;
        BuildingType bt = rules.Buildings[type];
        _blocks.Clear(); _lanes.Clear(); _mouths.Clear();
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType t = rules.Buildings[b.TypeIndex];
            _blocks.Add(new Rect(b.Cell.X, b.Cell.Y, b.Cell.X + t.FootprintW - 1, b.Cell.Y + t.FootprintH - 1));
            if (HasLane(t)) AddLanes(t, b.Cell, _lanes, k.View);
            // M13-34: exits and docks as the sim turns them (south half, mirror maps), not as authored
            if (t.Produces != null) { CellCoord e = Oriented(k.View, t, t.Exit, b.Cell); _mouths.Add(new Rect(e.X, e.Y, e.X, e.Y)); }
            if (t.Refinery) { CellCoord d = Oriented(k.View, t, t.Dock, b.Cell); _mouths.Add(new Rect(d.X, d.Y, d.X, d.Y)); }
        }

        // M13-10: a base that has filled the window around the yard (a corner base, 30 supply structures) searches a wider window before giving up
        if (target is CellCoord to) return Search(k, type, bt, false, WideSearchRadius, out cell, to);
        return Search(k, type, bt, towardCentre, SearchRadius, out cell) || Search(k, type, bt, towardCentre, WideSearchRadius, out cell);
    }

    private bool Search(RecruitKnowledge k, int type, BuildingType bt, bool towardCentre, int radius, out CellCoord cell, CellCoord? target = null)
    {
        PlayerView view = k.View;
        int w = bt.FootprintW, h = bt.FootprintH;
        long cx2 = k.Yard.X * 2L + 3, cy2 = k.Yard.Y * 2L + 3;   // yard centre in half cells (3x3 yard)
        if (towardCentre) { cx2 = view.MapWidth; cy2 = view.MapHeight; }
        if (target is CellCoord aim) { cx2 = aim.X * 2L + 1; cy2 = aim.Y * 2L + 1; }
        // M13-10 / AI-08: ties are broken toward the map centre, then in an order that is flipped for a yard on the far side of the
        // centre (x when east of it, y when south of it), so under a mirror or half turn of the map the other start's first pick
        // is the image of this start's pick instead of a translation of it.
        int flipX = k.Yard.X * 2L + 3 > view.MapWidth ? -1 : 1, flipY = k.Yard.Y * 2L + 3 > view.MapHeight ? -1 : 1;
        _cands.Clear();
        for (int y = k.Yard.Y - radius; y <= k.Yard.Y + radius; y++)
            for (int x = k.Yard.X - radius; x <= k.Yard.X + radius; x++)
            {
                if (x < 0 || y < 0 || x + w > view.MapWidth || y + h > view.MapHeight) continue;
                long dx = x * 2L + w - cx2, dy = y * 2L + h - cy2;
                long mx = x * 2L + w - view.MapWidth, my = y * 2L + h - view.MapHeight;
                _cands.Add((dx * dx + dy * dy, mx * mx + my * my, x, y));
            }
        _cands.Sort((a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : a.Centre != b.Centre ? a.Centre.CompareTo(b.Centre)
            : a.Y != b.Y ? flipY * a.Y.CompareTo(b.Y) : flipX * a.X.CompareTo(b.X));

        // s66 A-11: the Expedition never prefers a touching site. Its second tier is the rule from before s66 (one free cell or more): with
        // touching sites preferred its base stopped at 7 buildings and it never got its Anchorage or Shipyard (ExpeditionAiTests). It
        // still tries two free cells first, like the others.
        // The Left Behind keeps the pre-s66 rule outright: with the gap-free rule it gained on every opponent (Left Behind v Expedition 59 -> 73 %
        // on Mountains, 128 and 64 games, docs/balance/s66_session.md), which pushed tier-3 rows out of the 35-65 % band.
        bool leftBehind = bt.Faction == Faction.LeftBehind, legacy = leftBehind || bt.Faction == Faction.Expedition;
        for (int tier = leftBehind ? 1 : 0; tier <= 3; tier++)
            foreach (var (_, _, x, y) in _cands)
            {
                var foot = new Rect(x, y, x + w - 1, y + h - 1);
                if (OnMouth(foot)) continue;   // D-157: a structure on a refinery dock cell or factory exit starves the economy for good
                if (tier <= 2 && !LanesOk(view, bt, foot, x, y)) continue;
                if (tier == 0 && !GapOk(foot, 2)) continue;
                if (tier == 1 && !(legacy ? GapOk(foot, 1) : NoOneWideGap(foot))) continue;
                if (!view.CanPlace(type, new CellCoord(x, y))) continue;
                cell = new CellCoord(x, y);
                return true;
            }
        cell = default;
        return false;
    }

    private bool OnMouth(Rect foot)
    {
        foreach (Rect m in _mouths)
            if (foot.Intersects(m)) return true;
        return false;
    }

    private static bool HasLane(BuildingType t) => t.Produces != null || t.Refinery;

    /// <summary>M13-34: the absolute cell of an exit or dock, oriented by the sim's own rule (<see cref="PlayerView.OrientedOffset"/>).</summary>
    private static CellCoord Oriented(PlayerView view, BuildingType t, CellCoord rel, CellCoord topLeft)
    {
        CellCoord o = view.OrientedOffset(rel, t.FootprintW, t.FootprintH, topLeft);
        return new CellCoord(topLeft.X + o.X, topLeft.Y + o.Y);
    }

    /// <summary>M13-34: true when the sim turned the building so its exit/dock faces north (lane runs toward smaller y).</summary>
    private static bool FacesNorth(PlayerView view, BuildingType t, CellCoord topLeft) =>
        t.FootprintH > 1 && view.OrientedOffset(new CellCoord(0, 0), t.FootprintW, t.FootprintH, topLeft).Y != 0;

    private static void AddLanes(BuildingType t, CellCoord topLeft, List<Rect> into, PlayerView view)
    {
        bool north = FacesNorth(view, t, topLeft);
        if (t.Produces != null) { CellCoord e = Oriented(view, t, t.Exit, topLeft); AddLane(e.X, e.Y, view.MapWidth, north, into); }
        if (t.Refinery) { CellCoord d = Oriented(view, t, t.Dock, topLeft); AddLane(d.X, d.Y, view.MapWidth, north, into); }
    }

    /// <summary>The lane straight out of an exit or dock (3 wide, 4 deep: the exit itself is fixed by the sim), plus an outlet beside its far end
    /// on the side facing the map centre, so units and harvesters can turn toward the open side. S18-AI-NEW-3: the side follows the base, so a
    /// mirrored or half-turned start keeps the image of the same outlet (an exit exactly on the centre line takes the east side).</summary>
    private static void AddLane(int x, int y, int mapWidth, bool north, List<Rect> into)
    {
        // north: the mouth is the lane's last row (y1) and the lane runs up the map; otherwise the mouth is its first row
        int y0 = north ? y - LaneDepth + 1 : y, y1 = north ? y : y + LaneDepth - 1;
        into.Add(new Rect(x - LaneHalfWidth, y0, x + LaneHalfWidth, y1));
        bool west = x * 2L + 1 < mapWidth;   // the exit is west of the centre line: the open side is east
        int oy0 = north ? y0 : y + LaneDepth - OutletRows, oy1 = north ? y0 + OutletRows - 1 : y1;   // outlet rows at the lane's far end
        into.Add(west ? new Rect(x + LaneHalfWidth + 1, oy0, x + LaneHalfWidth + OutletWidth, oy1)
                      : new Rect(x - LaneHalfWidth - OutletWidth, oy0, x - LaneHalfWidth - 1, oy1));
    }

    /// <summary>True when the footprint keeps <paramref name="cells"/> or more free cells to every other building of ours (A-11: 2 for the
    /// gap-free rule; 1 is the rule from before s66, kept for the Expedition).</summary>
    private bool GapOk(Rect foot, int cells)
    {
        Rect grown = foot.Grow(cells);
        foreach (Rect b in _blocks)
            if (grown.Intersects(b)) return false;
        return true;
    }

    /// <summary>A-11: false when the footprint would sit exactly one cell from another building of ours with the two facing each other along
    /// that axis (their extents overlap on the other axis): the cells between would be a 1-wide corridor. Integer only.</summary>
    private bool NoOneWideGap(Rect foot)
    {
        foreach (Rect b in _blocks)
        {
            bool overlapY = foot.Y0 <= b.Y1 && b.Y0 <= foot.Y1, overlapX = foot.X0 <= b.X1 && b.X0 <= foot.X1;
            if (overlapY && (b.X0 - foot.X1 == 2 || foot.X0 - b.X1 == 2)) return false;
            if (overlapX && (b.Y0 - foot.Y1 == 2 || foot.Y0 - b.Y1 == 2)) return false;
        }
        return true;
    }

    private bool LanesOk(PlayerView view, BuildingType bt, Rect foot, int x, int y)
    {
        foreach (Rect lane in _lanes)
            if (foot.Intersects(lane)) return false;
        if (!HasLane(bt)) return true;
        var mine = new List<Rect>(4);
        AddLanes(bt, new CellCoord(x, y), mine, view);
        for (int li = 0; li < mine.Count; li += 2)   // each lane is its main rectangle followed by its outlet
        {
            Rect lane = mine[li];
            int ex = (lane.X0 + lane.X1) / 2, ey = FacesNorth(view, bt, new CellCoord(x, y)) ? lane.Y1 : lane.Y0;
            if (!view.InMap(new CellCoord(ex, ey)) || !view.IsPassable(new CellCoord(ex, ey), Locomotion.Tracked)) return false;
            foreach (Rect b in _blocks)
                if (lane.Intersects(b)) return false;
        }
        return true;
    }
}
