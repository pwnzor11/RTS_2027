// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Map;
using static Rts.Sim.Tests.Production.ProductionFixture;

namespace Rts.Sim.Tests.S74;

/// <summary>S74 (D-456): the Surrender command.</summary>
public class SurrenderTests
{
    private static Simulation Bases(int players, bool skirmish = true, byte[]? teams = null)
    {
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(48, 48), players, Loaded.Sim, Loaded.RulesHash) { Teams = teams, NoRebuildDefeat = skirmish });
        for (byte p = 0; p < players; p++)
        {
            Assert.False(sim.PlaceBuilding(p, Bld("test_hq"), new CellCoord(4 + 10 * p, 4)).IsNone);
            Assert.False(sim.PlaceBuilding(p, Bld("test_barracks"), new CellCoord(4 + 10 * p, 12)).IsNone);
            sim.SpawnVehicle(p, 0, new CellCoord(4 + 10 * p, 20));
            sim.SpawnInfantry(p, 0, new CellCoord(4 + 10 * p, 24), 0);
        }
        SyncPower(sim);
        sim.Step(None);
        return sim;
    }

    private static Command GiveUp(Simulation sim, byte player) => new(sim.Tick, player, 1, CommandKind.Surrender, default, default, default, 0);

    private static int Owned(Simulation sim, byte player)
    {
        int n = 0;
        for (int i = 1; i < sim.Buildings.Capacity; i++) if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == player) n++;
        for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == player) n++;
        for (int i = 1; i < sim.Infantry.Capacity; i++) if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == player) n++;
        return n;
    }

    [Fact]
    public void ASideThatGivesUp_IsDefeated_LosesEverything_AndTheOtherWins()
    {
        Simulation sim = Bases(2);
        Assert.Equal(4, Owned(sim, 1));
        sim.Step(new[] { GiveUp(sim, 1) });
        Assert.True(sim.Players.Defeated[1]);
        Assert.True(sim.HasSurrendered(1));
        Assert.True(sim.GameOver);
        Assert.Equal(sim.Setup.TeamOf(0), sim.WinningTeam);
        sim.Step(None);
        Assert.Equal(0, Owned(sim, 1));
        Assert.Equal(4, Owned(sim, 0));
        Assert.False(sim.HasSurrendered(0));
    }

    [Fact]
    public void WithThreePlayers_TheOthersPlayOn()
    {
        Simulation sim = Bases(3);
        sim.Step(new[] { GiveUp(sim, 1) });
        for (int i = 0; i < 5; i++) sim.Step(None);
        Assert.True(sim.Players.Defeated[1]);
        Assert.False(sim.GameOver);
        Assert.Equal(0, Owned(sim, 1));
        Assert.Equal(4, Owned(sim, 2));
    }

    [Fact]
    public void AMission_IgnoresIt()
    {
        Simulation sim = Bases(2, skirmish: false);
        sim.Step(new[] { GiveUp(sim, 1) });
        sim.Step(None);
        Assert.False(sim.Players.Defeated[1]);
        Assert.Equal(4, Owned(sim, 1));
    }

    [Fact]
    public void TheView_AllowsIt_OnlyWithoutAnAllyStillInTheGame()
    {
        Simulation sim = Bases(3, teams: [0, 1, 1]);
        Assert.True(sim.ViewFor(0).MaySurrender);
        Assert.False(sim.ViewFor(1).MaySurrender);
        sim.Players.Defeated[2] = true;
        Assert.True(sim.ViewFor(1).MaySurrender);
        Assert.False(Bases(2, skirmish: false).ViewFor(1).MaySurrender);
    }

    [Fact]
    public void ItSurvivesSaveAndLoad()
    {
        Simulation sim = Bases(3);
        sim.Step(new[] { GiveUp(sim, 1) });
        var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        Simulation loaded = Simulation.Load(ms, sim.Setup);
        Assert.True(loaded.HasSurrendered(1));
        Assert.Equal(sim.ComputeStateHash(), loaded.ComputeStateHash());
    }
}
