// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the lb_11b walk (the tender clock is 14400 ticks).</summary>
    private const int Lb11bLimit = 14400;

    /// <summary>
    /// S53 C-03 (lb_11b "Fleet Stores"): the whole force attack-moves to the north beach dump first, then the east dump, and finally the Flight Deck;
    /// every 100 ticks it re-targets the nearest dump that still has a store or a tank standing.
    /// </summary>
    private static void Lb11b(MissionBot bot)
    {
        bot.Idle(5);
        var north = new CellCoord[] { new(58, 7), new(63, 8), new(60, 8) };
        var east = new CellCoord[] { new(73, 8), new(74, 16), new(75, 12) };
        string[] strike = { "lb_rolling_fort", "lb_harpoon_wagon", "lb_drifter_brute", "lb_slinger", "lb_hook_runner", "lb_buggy", "lb_tinker" };
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.Cell[i].Equals(c) && s.Buildings.Health[i] > 0) return true;
            return false;
        }
        for (int t = 0; t < Lb11bLimit - 100 && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord target = new CellCoord(63, 15);   // the Flight Deck once the stores are gone
            if (north.Any(Standing)) target = new CellCoord(60, 9);
            else if (east.Any(Standing)) target = new CellCoord(73, 12);
            OrderTypes(bot, strike, CommandKind.AttackMove, target);
            bot.Idle(99);
        }
    }
}
