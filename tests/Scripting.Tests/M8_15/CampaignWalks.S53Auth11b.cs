// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the auth_11b walk (the lead sets pars later).</summary>
    private const int Auth11bLimit = 4800;

    /// <summary>S53 C-03: the bot walk of auth_11b (west, centre, then east battery).</summary>
    private static void Auth11b(MissionBot bot)
    {
        var targets = new[] { new CellCoord(43, 35), new CellCoord(53, 35), new CellCoord(60, 36) };
        var ids = new[] { "w", "c", "e" };
        int stage = 0;
        Strike(bot, targets[0]);
        for (int t = 0; t < Auth11bLimit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            while (stage < targets.Length && bot.Host.Objectives.Single(o => o.Id == ids[stage]).Status == ObjectiveStatus.Completed)
            {
                stage++;
                if (stage < targets.Length) Strike(bot, targets[stage]);
            }
            if (stage < targets.Length && t % 100 == 0) Strike(bot, targets[stage]);
            bot.Idle(20);
        }
    }

    /// <summary>Attack-moves every soldier and vehicle of the column except the engineers (Dray stays at the start, out of the fight).</summary>
    private static void Strike(MissionBot bot, CellCoord cell)
    {
        Simulation s = bot.Sim;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
                bot.Send(CommandKind.AttackMove, s.Units.Slots.IdOf(i), cell, (int)ActorKind.Vehicle);
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Setup.Rules.Infantry[s.Infantry.TypeIndex[i]].Id != "auth_engineer")
                bot.Send(CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), cell, (int)ActorKind.Infantry);
    }
}
