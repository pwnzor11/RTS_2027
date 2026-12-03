// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// S58 U-13 (modern): the time left on the item being built, drawn on its cameo ("12s", "1:05"). It is the sim's own build time
/// (<see cref="SimRules.BuildTicks"/>, the figure the tooltip shows) times the part not yet done, so it is an estimate that does not count
/// a low-power slowdown or a stall. Pure.
/// </summary>
public static class TimeLeft
{
    /// <summary>The build time of a type in sim ticks, as the tooltip's "Time" line works it out (0 for an unknown type; a type without its own build time takes the cost-based time).</summary>
    public static int TotalTicks(SimRules rules, ProductionCategory category, int typeIndex, int cost)
    {
        int buildTime = category switch
        {
            ProductionCategory.Infantry when (uint)typeIndex < (uint)rules.Infantry.Count => rules.Infantry[typeIndex].BuildTime,
            ProductionCategory.Vehicle or ProductionCategory.Aircraft when (uint)typeIndex < (uint)rules.Vehicles.Count => rules.Vehicles[typeIndex].BuildTime,
            ProductionCategory.Structure or ProductionCategory.Defence when (uint)typeIndex < (uint)rules.Buildings.Count => rules.Buildings[typeIndex].BuildTime,
            _ => -1,
        };
        return buildTime < 0 ? 0 : SimRules.BuildTicks(cost, buildTime, rules.Economy);
    }

    /// <summary>Whole seconds left (rounded up) at <paramref name="progressPermille"/> (0..1000) of <paramref name="totalTicks"/>; 0 when done or unknown.</summary>
    public static int Seconds(int progressPermille, int totalTicks)
    {
        if (totalTicks <= 0) return 0;
        long left = ((long)(1000 - Math.Clamp(progressPermille, 0, 1000)) * totalTicks + 999) / 1000;   // ticks, rounded up
        return (int)((left + SimConstants.TicksPerSecond - 1) / SimConstants.TicksPerSecond);
    }

    /// <summary>"12s" under a minute, "1:05" from a minute on.</summary>
    public static string Text(int seconds) => seconds < 60
        ? string.Create(CultureInfo.InvariantCulture, $"{seconds}s")
        : string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
}
