// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui;

/// <summary>S56 U-13 (modern I1): the weapon range ring of an enemy defence while the mouse rests on it. Pure rule.</summary>
public static class HoverRange
{
    /// <summary>True when the ring should be drawn for the hovered thing.</summary>
    /// <param name="enabled">Settings > Play options > Range of hovered enemy defence.</param>
    /// <param name="isBuilding">The hovered thing is a building (not a unit).</param>
    /// <param name="lastSeenOnly">The building is only a remembered image (fog).</param>
    /// <param name="isEnemy">The building belongs to an enemy of the viewer.</param>
    public static bool Wanted(bool enabled, bool isBuilding, bool lastSeenOnly, bool isEnemy) => enabled && isBuilding && !lastSeenOnly && isEnemy;
}
