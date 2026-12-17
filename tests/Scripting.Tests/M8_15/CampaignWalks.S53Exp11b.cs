// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the exp_11b walk (the homeward half casts off at 7200 and the raid is spent at 10000; the mission ends at the win).</summary>
    private const int Exp11bLimit = 11400;

    /// <summary>
    /// S53 (exp_11b "The Homeward Half", the C-03 alternative): the same build as exp_11 (six SAM Mounts along the shore, a Flight Deck, a few jets); the homeward half casts off on
    /// the clock, the walk waits for the raid to be spent.
    /// </summary>
    private static void Exp11b(MissionBot bot)
    {
        const int limit = Exp11bLimit;
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");
        // the lane lies off the south end of the beach: the SAM Mounts go up along the south-east shore first
        CellCoord[] shore = ExpeditionMissionTestKit.Spots(bot.Sim, new CellCoord(84, 83), 1, 6, c => c.X >= 78 && c.X <= 85 && c.Y >= 76 && c.Y <= 85);
        CellCoord[] spots = shore.Concat(ExpeditionMissionTestKit.Spots(bot.Sim, depot, 2, 9, c => c.X >= 74 && c.X <= 85 && c.Y >= 74 && c.Y <= 85)).ToArray();
        bot.Train("exp_flight_deck");
        // S67: the first flight comes down the coast from the north onto the stay half, so the first three SAM Mounts go up on the north shore beside it.
        CellCoord[] north = ExpeditionMissionTestKit.Spots(bot.Sim, new CellCoord(84, 75), 1, 5, c => c.X >= 79 && c.X <= 86 && c.Y >= 70 && c.Y <= 79);
        for (int k = 1; k <= 6; k++)
            Need(bot.BuildAndPlace("exp_sam", k <= 3 ? north : spots, 2000), bot, "SAM mount " + k);
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; guard++)
        {
            if (guard % 60 == 0 && bot.Count("exp_jet") < 4) bot.Train("exp_jet");
            if (guard % 3 == 0 && bot.Count("exp_flight_deck") == 0) foreach (CellCoord c in spots) if (bot.TryPlace("exp_flight_deck", c)) break;
            bot.Idle(20);
        }
    }
}
