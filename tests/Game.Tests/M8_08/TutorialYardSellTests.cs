// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.Saves;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.M8_08;

/// <summary>PT-90 (playtest #90): the tutorial's Construction Yard cannot be sold. Selling it ended the game two ticks later with no defeat reason.</summary>
public sealed class TutorialYardSellTests
{
    private static EntityId OwnBuilding(Rts.Sim.Simulation sim, string typeId)
    {
        for (int i = 1; i < sim.Buildings.Capacity; i++)
        {
            if (!sim.Buildings.Slots.IsIndexAlive(i) || sim.Buildings.Player[i] != 0) continue;
            if (sim.Setup.Rules.Buildings[sim.Buildings.TypeIndex[i]].Id == typeId)
                return new EntityId((ushort)i, (ushort)sim.Buildings.Slots.GenerationOf(i));
        }

        throw new InvalidOperationException($"no own {typeId} in the mission");
    }

    [Fact]
    public void The_tutorial_yard_is_refused_when_sold_and_stays_standing()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.Create(t.RulesDir, "tut_01", 1);
        var host = new SimHost(game.Sim) { Veto = game.Permits };
        host.StepTicks(2);
        EntityId yard = OwnBuilding(game.Sim, "auth_conyard");

        Assert.False(game.Host.SellAllowed(yard));
        host.Issue(new Command(0, 0, 0, CommandKind.Sell, yard, EntityId.None, default, (int)ActorKind.Building));
        host.StepTicks(5);

        Assert.True(game.Sim.Buildings.Slots.IsAlive(yard));
        Assert.False(game.Sim.GameOver);
    }

    [Fact]
    public void Other_buildings_in_a_mission_can_still_be_sold()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.Create(t.RulesDir, "tut_01", 1);
        var host = new SimHost(game.Sim) { Veto = game.Permits };
        host.StepTicks(2);
        EntityId yard = OwnBuilding(game.Sim, "auth_conyard");
        Assert.True(game.Host.SellAllowed(new EntityId(9999, 0)));   // an untagged or unknown id is sellable
        Assert.False(game.Host.SellAllowed(yard));
    }

    /// <summary>S67 #90: a sale request names the kept building, so the game screen can say why nothing was sold.</summary>
    [Fact]
    public void Refused_sales_name_only_the_kept_building()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.Create(t.RulesDir, "tut_01", 1);
        var host = new SimHost(game.Sim) { Veto = game.Permits };
        host.StepTicks(2);
        EntityId yard = OwnBuilding(game.Sim, "auth_conyard");
        var other = new EntityId(9999, 0);

        Assert.Equal(new[] { yard }, game.RefusedSales(new[] { yard, other }));
        Assert.Empty(game.RefusedSales(new[] { other }));
    }
}
