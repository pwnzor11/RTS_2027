// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using Rts.Sim.Core;

namespace Rts.Game.Ui;

/// <summary>S58 U-13 (modern): the optional HUD line with your kills and losses, "Kills 12  Lost 4". Pure; the numbers come from the read-only stats of the sim.</summary>
public static class KillLine
{
    /// <summary>The line for a player's counters: enemy actors killed, and your own units and structures lost.</summary>
    public static string Format(PlayerStats stats) =>
        string.Create(CultureInfo.InvariantCulture, $"Kills {stats.Kills}  Lost {stats.UnitsLost + stats.StructuresLost}");
}
