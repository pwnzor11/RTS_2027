// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the dir_11b walk (the helper sets it).</summary>
    private const int Dir11bLimit = 14000;

    /// <summary>
    /// S53 C-03 (dir_11b "Tanker Run"): queue conscripts, ashthrowers and sappers, march the whole shift onto the west shore (out of reach of the beachhead's garrison)
    /// and hold it there, sweeping along the shoreline as the convoys pass, until two thirds of the tankers are on the bottom.
    /// </summary>
    private static void Dir11b(MissionBot bot)
    {
        var shore = new[] { new CellCoord(14, 87), new CellCoord(20, 87), new CellCoord(26, 87), new CellCoord(30, 87) };
        for (int guard = 0; guard < 13000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 5; i++) bot.Train("dir_conscript");
                for (int i = 0; i < 2; i++) bot.Train("dir_ashthrower");
            }
            if (guard % 100 == 0) bot.OrderAll(CommandKind.AttackMove, shore[(guard / 300) % shore.Length]);
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }
}
