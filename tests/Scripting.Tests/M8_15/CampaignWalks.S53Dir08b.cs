// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the dir_08b walk (the helper sets it).</summary>
    private const int Dir08bLimit = 24000;

    /// <summary>
    /// S53 C-03 (dir_08b "The Order Carried Out"): train conscripts, ashthrowers and sappers, hold the plateau against the battalion's sortie, then march the whole shift down the long road
    /// on the yard (attack-move), and finally on the far hatch for the runners.
    /// </summary>
    private static void Dir08b(MissionBot bot)
    {
        var hold = new CellCoord(46, 25);
        var road = new CellCoord(48, 56);
        var yard = new CellCoord(82, 88);
        for (int guard = 0; guard < Dir08bLimit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 5; i++) bot.Train("dir_conscript");
                for (int i = 0; i < 2; i++) bot.Train("dir_ashthrower");
                if (guard % 400 == 0) bot.Train("dir_sapper");
            }
            if (guard % 100 == 0)
            {
                // then the yard; once the yard's soldiers are down, whoever is still on the field (the runners at the far hatch, a sortie) is the target
                CellCoord to = guard < 6500 ? hold : guard < 8000 ? road : NearestFoe(bot.Sim, yard, p => p == 1) is { } foe && !InYard(foe) ? foe : yard;
                bot.OrderAll(CommandKind.AttackMove, to);
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    private static bool InYard(CellCoord c) => c.X >= 78 && c.X <= 88 && c.Y >= 84 && c.Y <= 92;
}
