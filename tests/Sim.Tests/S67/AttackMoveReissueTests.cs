// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Missions;
using static Rts.Sim.Tests.Combat.CombatFixture;

namespace Rts.Sim.Tests.S67;

/// <summary>
/// PT-89: re-issuing the attack-move a unit is already on (same destination) must change nothing. It used to restart the mission (drop the
/// acquired target, zero the scan and chase timers), so the drill_raid fight was won or lost by the phase of the player's repeat period.
/// </summary>
public sealed class AttackMoveReissueTests
{
    private static (Simulation Sim, EntityId Jeep, EntityId Foe) Scene()
    {
        var sim = NewSim();
        var jeep = sim.SpawnVehicle(0, Veh("test_jeep"), new CellCoord(4, 10));
        var foe = sim.SpawnInfantry(1, Inf("test_rifleman"), new CellCoord(14, 12));
        return (sim, jeep, foe);
    }

    [Fact]
    public void SameAttackMove_KeepsTheAcquiredTargetAndTheTimers()
    {
        var (sim, jeep, _) = Scene();
        Run(sim, 1, AttackMove(sim, 0, ActorKind.Vehicle, jeep, 30, 10));
        int guard = 0;
        while (sim.CombatData.At(ActorKind.Vehicle, jeep.Index).AttackTarget.Id.IsNone && guard++ < 200) Run(sim, 1);
        Assert.False(sim.CombatData.At(ActorKind.Vehicle, jeep.Index).AttackTarget.Id.IsNone);
        Run(sim, 3);   // the unit is mid-fight: target held, timers running
        var before = sim.CombatData.At(ActorKind.Vehicle, jeep.Index);
        Assert.Equal(MissionKind.AttackMove, sim.Units.Mission[jeep.Index]);

        Run(sim, 1, AttackMove(sim, 0, ActorKind.Vehicle, jeep, 30, 10));   // the same order again

        var after = sim.CombatData.At(ActorKind.Vehicle, jeep.Index);
        Assert.Equal(MissionKind.AttackMove, sim.Units.Mission[jeep.Index]);
        Assert.Equal(before.AttackTarget, after.AttackTarget);
        Assert.Equal(before.ScanTick, after.ScanTick);   // a restart re-scans at once and moves this to Tick + 5
    }

    [Fact]
    public void RepeatingTheSameAttackMove_GivesTheSameFightAsOneOrder()
    {
        ulong Hash(int period)
        {
            // both foes are in sight from the start, so the units hold a live target the whole time (a unit with none is restarted by a repeat)
            var (sim, jeep, _) = Scene();
            sim.SpawnInfantry(1, Inf("test_rifleman"), new CellCoord(6, 11));
            var inf = sim.SpawnInfantry(0, Inf("test_rifleman"), new CellCoord(4, 12));
            for (int t = 0; t < 30; t++)
            {
                var cmds = new List<Command>();
                if (t == 0 || (period > 0 && t % period == 0))
                {
                    cmds.Add(AttackMove(sim, 0, ActorKind.Vehicle, jeep, 30, 10));
                    cmds.Add(AttackMove(sim, 0, ActorKind.Infantry, inf, 30, 10));
                }
                sim.Step(cmds.ToArray());
            }
            return sim.ComputeStateHash();
        }
        ulong once = Hash(0);
        foreach (int p in new[] { 10, 15 })
            Assert.True(once == Hash(p), $"re-issuing every {p} ticks changed the fight");
    }

    [Fact]
    public void ANewDestination_StillRestartsTheMarch()
    {
        var (sim, jeep, _) = Scene();
        Run(sim, 1, AttackMove(sim, 0, ActorKind.Vehicle, jeep, 30, 10));
        Run(sim, 10);
        Run(sim, 1, AttackMove(sim, 0, ActorKind.Vehicle, jeep, 4, 20));
        Run(sim, 2);
        Assert.Equal(new CellCoord(4, 20), sim.CombatData.At(ActorKind.Vehicle, jeep.Index).GuardPoint);
    }
}
