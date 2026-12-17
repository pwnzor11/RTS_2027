// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S67;

/// <summary>PT-8 (D-423): an unlanded Expedition Command Ship is a rebuild lifeline for the first 5 minutes only, then the no-rebuild clock runs.</summary>
public sealed class NoRebuildTests
{
    private const int GraceTicks = 6000;

    private static (S18World W, EntityId Ship) ShipAtSea()
    {
        var w = new S18World(Faction.Expedition, Faction.Authority, waterFromX: 30, noRebuild: true);   // keep-alive power plants: no production, so no lifeline but the ship
        return (w, w.Veh(0, "exp_command_ship", 45, 30));
    }

    [Fact]
    public void CommandShip_IsALifelineForFiveMinutes_ThenTheNoRebuildClockRuns_ThenTheGameIsLost()
    {
        var (w, ship) = ShipAtSea();
        Assert.Equal(GraceTicks, SimConstants.CommandShipBaseTicks);
        w.Run(GraceTicks - 20);
        Assert.Equal(0, w.Sim.NoRebuildSecondsLeft(0));
        w.Run(60);
        Assert.InRange(w.Sim.NoRebuildSecondsLeft(0), 118, 120);   // the clock started with the 5 minutes' end
        Assert.False(w.Sim.Players.Defeated[0]);
        w.Run(SimConstants.NoRebuildDefeatTicks);
        Assert.True(w.Sim.Players.Defeated[0], "an Expedition player whose ship never lands is beaten");
        Assert.True(w.VehHp(ship) > 0, "the ship itself is not killed");
    }

    [Fact]
    public void ALandFounder_IsStillALifeline_AfterTheGrace()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority, noRebuild: true);
        w.Veh(0, "dir_landtrain", 20, 30);
        w.Run(GraceTicks + 100);
        Assert.Equal(0, w.Sim.NoRebuildSecondsLeft(0));
    }
}
