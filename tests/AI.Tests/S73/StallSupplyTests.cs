// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.AI.Recruit;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;
using Xunit;

namespace AI.Tests.S73;

/// <summary>S73 (M23-03b): a side over its supply cap with no harvester builds supply first, then the harvester.</summary>
public sealed class StallSupplyTests
{
    private static readonly SimRules Rules = TestWorld.Rules.Sim;

    private sealed class Log : ICommandSink
    {
        public readonly List<(ProductionCategory Category, int Type)> Built = new();
        public void Issue(CommandKind kind, EntityId subject, ActorKind subjectKind, CellCoord cell = default, ActorRef target = default, int arg2 = 0) { }
        public void Build(ProductionCategory category, int typeIndex) => Built.Add((category, typeIndex));
        public void Place(int buildingType, CellCoord topLeft) { }
        public void Rally(EntityId factory, CellCoord cell) { }
    }

    private static int Building(string id) => SimRules.IndexOf(Rules.Buildings, id, b => b.Id);

    [Theory]
    [InlineData(Faction.Authority)]
    [InlineData(Faction.Directorate)]
    [InlineData(Faction.LeftBehind)]
    [InlineData(Faction.Expedition)]
    public void SupplyIsBuiltThroughTheRescueHoldAndThenTheHarvester(Faction side)
    {
        var faction = RecruitFaction.For(side);
        int harvester = SimRules.IndexOf(Rules.Vehicles, faction.HarvesterId, v => v.Id);
        int refinery = Building(faction.RefineryId), yard = Building(faction.YardId), power = Building(faction.PowerId);
        int supply = -1;
        for (int t = 0; t < Rules.Buildings.Count; t++)
        {
            BuildingType b = Rules.Buildings[t];
            if (b.SupplyProvided <= 0 || t == yard || b.Category != ProductionCategory.Structure || !b.Id.StartsWith(faction.YardId[..3], StringComparison.Ordinal)) continue;
            if (supply < 0 || b.Cost < Rules.Buildings[supply].Cost) supply = t;
        }
        Assert.True(supply >= 0, "no supply structure for " + side);

        var sim = TestWorld.FlatSim();
        var k = new RecruitKnowledge { View = sim.ViewFor(0), Rules = Rules, BuildingCount = new int[Rules.Buildings.Count], HaveYard = true, Yard = new CellCoord(5, 5) };
        foreach (int t in new[] { yard, refinery, power }) k.BuildingCount[t] = 1;
        var queues = Enum.GetValues<ProductionCategory>().Select(c => new QueueView(c, Array.Empty<QueueItemView>(), -1)).ToArray();
        // as the sim builds it: a unit over the cap is left out of the buildable list and its option says why
        void Hud(int used, int cap, int cash = 20000)
        {
            bool fits = used < cap;
            (ProductionCategory, int)[] buildable = [(ProductionCategory.Structure, supply), (ProductionCategory.Structure, power)];
            if (fits) buildable = [(ProductionCategory.Vehicle, harvester), .. buildable];
            var option = new BuildOption(ProductionCategory.Vehicle, harvester, true, fits ? QueueBlockReason.None : QueueBlockReason.SupplyCap, Rules.Vehicles[harvester].Cost);
            k.Hud = new PlayerHud(cash, 0, 30000, 1000, 0, queues, buildable, false, [option]) { Supply = new SupplyView(used, cap, 200) };
        }

        var rescue = new EconomyRescue();
        var build = new BuildOrderManager([faction.PowerId], faction.PowerId, faction.YardId) { SupplyMargin = 8 };
        var log = new Log();
        // what RecruitAi does with the rescue's answer
        void Think()
        {
            rescue.Think(k, log, faction);
            build.HoldExcept = rescue.Saving ? rescue.RefineryType : rescue.Broke ? -1 : int.MinValue;
            build.Think(k, log);
        }

        // it had a harvester once, then lost it and sits over the cap with money in hand
        Hud(30, 80);
        k.Harvesters.Add(new ViewActor(new EntityId(7, 1), ActorKind.Vehicle, 0, Relation.Self, harvester, new CellCoord(9, 9), new LeptonCoord(9 * 256, 9 * 256),
            100, 100, MissionKind.Harvest, false, EntityId.None, false, 1, 1));
        Think();
        k.Harvesters.Clear();
        log.Built.Clear();
        for (int i = 0; i < EconomyRescue.StalledIncomeTicks + 100; i++) sim.Step(Array.Empty<Command>());
        Hud(56, 40);
        Think();
        Assert.Contains((ProductionCategory.Structure, supply), log.Built);
        Assert.False(rescue.Saving);

        // short of the price too: the rescue saves, and the supply structure still goes through its hold
        Hud(56, 40, Rules.Buildings[supply].Cost);
        log.Built.Clear();
        Think();
        Assert.Contains((ProductionCategory.Structure, supply), log.Built);

        // with room again the harvester is the thing saved for and the only thing bought
        Hud(56, 80);
        k.BuildingCount[supply] = 3;
        log.Built.Clear();
        Think();
        Assert.True(rescue.Saving);
        Assert.Empty(log.Built);
        var production = new ProductionManager(faction, null, new TierPlanner(TestWorld.Tiers[4], faction)) { Hold = true };
        production.Start(new AiRandom(1, 0));
        production.Think(k, log, 0);
        Assert.Equal((ProductionCategory.Vehicle, harvester), Assert.Single(log.Built));
    }
}
