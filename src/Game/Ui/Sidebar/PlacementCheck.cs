// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Game.Ui.Sidebar;

/// <summary>Why one footprint cell cannot take a building (M11-10f). Ordered by how permanent the problem is.</summary>
public enum CellProblem
{
    /// <summary>The cell is fine.</summary>
    None,
    /// <summary>A land building over water.</summary>
    Water,
    /// <summary>A water building over land.</summary>
    NeedsWater,
    /// <summary>Cliff, rock or other ground nothing can be built on.</summary>
    Terrain,
    /// <summary>Another building or an overlay (wall, pitchblende) is there.</summary>
    Building,
    /// <summary>A unit stands there.</summary>
    Unit,
}

/// <summary>
/// The words and per-cell causes for the placement ghost (audit P1, P2). The verdict itself always comes from the sim
/// (<c>Simulation.CanPlace</c> plus the build radius); this only explains it, so the ghost can never say green when the sim says no.
/// </summary>
public static class PlacementCheck
{
    /// <summary>The cause for one footprint cell, mirroring the sim's per-cell terrain test (cause only; the sim still decides).</summary>
    public static CellProblem Cell(bool wantWater, bool isWater, bool buildable, bool hasBuildingOrOverlay, bool hasUnit)
    {
        if (wantWater)
        {
            if (!isWater) return CellProblem.NeedsWater;
            if (hasBuildingOrOverlay) return CellProblem.Building;
        }
        else if (isWater) return CellProblem.Water;
        else if (!buildable) return hasBuildingOrOverlay ? CellProblem.Building : CellProblem.Terrain;
        else if (hasBuildingOrOverlay) return CellProblem.Building;
        return hasUnit ? CellProblem.Unit : CellProblem.None;
    }

    /// <summary>
    /// The cause for one footprint cell read from the map. S18 UXG-06: <c>buildable</c> is the land test alone (terrain kind), because
    /// <c>MapState.IsBuildable</c> also fails for a unit and would hide the "unit" cause behind "terrain".
    /// </summary>
    public static CellProblem CellAt(Rts.Sim.Map.MapState map, Rts.Sim.Rules.TerrainTable table, bool wantWater, CellCoord c, bool unitHere)
    {
        LandType land = map.LandAt(c);
        bool occupied = map.OverlayAt(c) != OverlayKind.None || !map.BuildingAt(c).IsNone || (wantWater && !map.VehicleAt(c).IsNone);
        return Cell(wantWater, land is LandType.Water or LandType.Shallow, table.Buildable(land), occupied, unitHere);
    }

    /// <summary>The most permanent problem of a set (the one worth naming).</summary>
    public static CellProblem Worst(IEnumerable<CellProblem> cells)
    {
        CellProblem worst = CellProblem.None;
        foreach (CellProblem c in cells)
            if (c != CellProblem.None && (worst == CellProblem.None || c < worst)) worst = c;
        return worst;
    }

    /// <summary>One line saying why the spot is refused, or null when it is fine.</summary>
    /// <param name="result">The sim's terrain and occupancy verdict.</param>
    /// <param name="inRadius">True when the sim's build radius test passes.</param>
    /// <param name="worst">The worst per-cell cause, used to name a plain Blocked.</param>
    /// <param name="needsShore">True for a floating dock (a water building with no water mask, such as the Expedition Anchorage). The sim refuses one that touches no land with a plain Blocked and no cell at fault, so that case is named here (D-205, S18 UXG-07).</param>
    public static string? Reason(PlacementResult result, bool inRadius, CellProblem worst, bool needsShore = false) => result switch
    {
        PlacementResult.Ok => inRadius ? null : "Too far from your base",
        PlacementResult.OutOfMap => "Off the map",
        PlacementResult.SealsRegion => "Would seal off an area",
        PlacementResult.OutsideBeachhead => "Outside your beachhead",
        PlacementResult.StoreFull => "Too many buildings",   // M13-07
        PlacementResult.OnDock => "Blocks a refinery dock",   // PT-6
        PlacementResult.OnExit => "Blocks a factory exit",
        PlacementResult.DockCovered => "Its dock would be blocked",
        PlacementResult.ExitCovered => "Its exit would be blocked",
        _ => worst switch
        {
            CellProblem.Water => "Not on water",
            CellProblem.NeedsWater => "Must be built on water",
            CellProblem.Terrain => "Blocked by terrain",
            CellProblem.Building => "Blocked by a building",
            CellProblem.Unit => "Blocked by a unit",
            _ => needsShore ? UiText.Get(UiText.MustTouchShore) : "Blocked",
        },
    };
}
