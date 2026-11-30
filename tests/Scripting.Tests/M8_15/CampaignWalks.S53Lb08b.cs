// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the lb_08b walk (all four columns are broken by about tick 8500; there is no clock loss).</summary>
    private const int Lb08bLimit = 12000;

    /// <summary>
    /// S53 C-03 (lb_08b "Hold the Flat", the alternative of lb_08): the rigs stay; two Spike Nests go up on the camp's west side, Scavengers and Hook Runners are trained, and the whole war band attack-moves to the nests and holds there
    /// (new units are sent too), so each column breaks on it. It never visits the old Kettle's yard, so the hidden bonus is not collected.
    /// </summary>
    private static void Lb08b(MissionBot bot)
    {
        const int limit = 12000;
        bot.Idle(5);
        var ford = new CellCoord(29, 46);   // the war band falls back to the camp's west side, where the nests are
        var nestSpots = new CellCoord[] { new(32, 46), new(32, 44), new(32, 48), new(33, 42), new(33, 50), new(34, 52), new(36, 42), new(34, 47) };
        Need(bot.BuildAndPlace("lb_spike_nest", nestSpots, 1500), bot, "first nest");
        Need(bot.BuildAndPlace("lb_spike_nest", nestSpots, 1500), bot, "second nest");
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            if (t % 400 == 0 && bot.Cash >= 300) bot.Train(t % 800 == 0 ? "lb_scavenger" : "lb_hook_runner");
            Simulation s = bot.Sim;
            CellCoord goal = NearestFoe(s, new CellCoord(35, 46), p => p == 1, 40) ?? ford;   // go for whatever is on the Flat, else wait at the nests
            var cmds = new List<Command>();
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
                    cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, goal, (int)ActorKind.Vehicle));
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                    cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), default, goal, (int)ActorKind.Infantry));

            bot.Step(cmds);
            bot.Idle(99);
        }
    }
}
