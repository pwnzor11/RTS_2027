// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Controls;

/// <summary>
/// S56 U-13 (cnc#43): the classic mouse scheme of the old C&amp;C games, off by default. With it on, a plain left click on the ground or on an
/// enemy gives the selected units the usual right-click order (move, attack, enter), and a right click deselects. A left click on your own
/// unit or building still selects it. Pure rules; the game screen does the clicking.
/// </summary>
public static class ClassicMouse
{
    /// <summary>True when a plain left click should order the selection instead of changing it.</summary>
    /// <param name="enabled">The setting.</param>
    /// <param name="unitsSelected">At least one unit is selected.</param>
    /// <param name="hitOwnUnit">The click is on one of your own units.</param>
    /// <param name="ownBuildingThere">The click is on one of your own buildings.</param>
    /// <param name="shiftOrCtrl">Shift or Ctrl is held (those keep their selection meanings).</param>
    public static bool LeftClickOrders(bool enabled, bool unitsSelected, bool hitOwnUnit, bool ownBuildingThere, bool shiftOrCtrl) =>
        enabled && unitsSelected && !hitOwnUnit && !ownBuildingThere && !shiftOrCtrl;

    /// <summary>True when a right click should clear the selection (units selected, no order armed, no building selected).</summary>
    public static bool RightDeselects(bool enabled, bool unitsSelected, bool orderArmed, bool buildingSelected) =>
        enabled && unitsSelected && !orderArmed && !buildingSelected;
}
