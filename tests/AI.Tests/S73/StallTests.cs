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

/// <summary>S73 (M23-03, #58): a side with no money coming in and nothing in production always moves again. Each test drives the military
/// manager on a frozen situation: two or three soldiers at home, one known enemy building, a fixed bank and fixed queues.</summary>
public sealed class StallTests
{
    private static readonly SimRules Rules = TestWorld.Rules.Sim;

    private static int Infantry(string id) => SimRules.IndexOf(Rules.Infantry, id, i => i.Id);
    private static int Vehicle(string id) => SimRules.IndexOf(Rules.Vehicles, id, v => v.Id);

    private sealed class Log : ICommandSink
    {
        public readonly HashSet<EntityId> Attacking = new();
        public readonly List<ProductionCategory> Cancelled = new();
        public readonly List<int> Built = new();
        public readonly HashSet<EntityId> Sold = new();
        public int FirstAttack = -1, Tick;
        public void Issue(CommandKind kind, EntityId subject, ActorKind subjectKind, CellCoord cell = default, ActorRef target = default, int arg2 = 0)
        {
            if (kind == CommandKind.Sell) Sold.Add(subject);
            if (kind == CommandKind.Cancel) Cancelled.Add((ProductionCategory)(int)subjectKind);
            if (kind != CommandKind.AttackMove) return;
            Attacking.Add(subject);
            if (FirstAttack < 0) FirstAttack = Tick;
        }
        public void Build(ProductionCategory category, int typeIndex) => Built.Add(typeIndex);
        public void Place(int buildingType, CellCoord topLeft) { }
        public void Rally(EntityId factory, CellCoord cell) { }
    }

    private sealed class Frozen
    {
        public int Soldiers = 2, Guards, Cash;
        public bool Harvester, MissionBot, Rising;
        public QueueView? Queue;
        public (ProductionCategory, int)[] Buildable = [(ProductionCategory.Infantry, Infantry("auth_rifleman"))];

        public Log Run(int ticks)
        {
            var sim = TestWorld.FlatSim();
            for (int i = 0; i < Soldiers + Guards; i++) TestWorld.LateVehicle(sim, 0, Vehicle("auth_tank"), new CellCoord(8 + 2 * i, 8));
            var enemy = new ViewActor(new EntityId(900, 1), ActorKind.Building, 1, Relation.Enemy, SimRules.IndexOf(Rules.Buildings, "auth_conyard", b => b.Id),
                new CellCoord(50, 50), new LeptonCoord(50 * 256, 50 * 256), 100, 100, MissionKind.Guard, false, EntityId.None, false, 1, 1);
            var military = new MilitaryManager(8) { Options = MilitaryOptions.From(TestWorld.Tiers[0]), MissionBot = MissionBot };
            military.ShiftFirstTrigger(50);   // no ordinary wave at this army size
            var k = new RecruitKnowledge();
            var log = new Log();
            var queues = Enum.GetValues<ProductionCategory>().Where(c => c <= ProductionCategory.Upgrade)
                .Select(c => Queue is { } q && q.Category == c ? q : new QueueView(c, Array.Empty<QueueItemView>(), -1)).ToArray();
            for (int t = 0; t < ticks; t += 20)
            {
                k.Refresh(sim.ViewFor(0), "auth_conyard");
                k.Hud = new PlayerHud(Cash + (Rising ? t / 100 : 0), 0, 5000, 100, 50, queues, Buildable, false);
                for (int i = 0; i < Guards; i++) { k.Home.Add(k.Army[^1]); k.Army.RemoveAt(k.Army.Count - 1); }
                if (Harvester) k.Harvesters.Add(enemy);   // only its presence counts
                log.Tick = t;
                military.Think(k, log, new CellCoord(10, 10), [enemy]);
                for (int i = 0; i < 20; i++) sim.Step(Array.Empty<Command>());
            }
            return log;
        }
    }

    private static QueueView Stalled(ProductionCategory cat, int type, int permille) => new(cat, [new QueueItemView(type, permille, true)], -1);

    [Fact]
    public void AnUnpaidItemInTheQueueDoesNotKeepTheLastUnitsAtHome()
    {
        Log log = new Frozen { Queue = Stalled(ProductionCategory.Vehicle, Vehicle("auth_tank"), 100), Buildable = [(ProductionCategory.Vehicle, Vehicle("auth_tank"))] }.Run(3000);
        Assert.Equal(2, log.Attacking.Count);
        Assert.InRange(log.FirstAttack, MilitaryManager.StrandedTicks, 2400);
    }

    [Fact]
    public void AHarvesterWithNothingLeftToEarnDoesNotKeepTheLastUnitsAtHome()
    {
        Log log = new Frozen { Harvester = true }.Run(8000);
        Assert.Equal(2, log.Attacking.Count);
        Assert.InRange(log.FirstAttack, 6000, 6600);
    }

    [Fact]
    public void MoneyThatOnlyBuysAnUnarmedUnitDoesNotCount()
    {
        Log log = new Frozen { Cash = 100, Buildable = [(ProductionCategory.Infantry, Infantry("dir_assessor"))] }.Run(3000);
        Assert.Equal(2, log.Attacking.Count);
    }

    [Fact]
    public void MoneyThatIsNeverSpentDoesNotKeepTheLastUnitsAtHome()
    {
        Log log = new Frozen { Cash = 4000 }.Run(8000);
        Assert.Equal(2, log.Attacking.Count);
    }

    [Fact]
    public void MoneyThatIsNeverSpentBuysAFighter()
    {
        Log log = new Frozen { Harvester = true, Cash = 4000 }.Run(8000);
        Assert.Contains(Infantry("auth_rifleman"), log.Built);
    }

    [Fact]
    public void ASideWithNoUnitAndNoMoneyForOneSellsADefence()
    {
        var sim = TestWorld.FlatSim();
        int turret = SimRules.IndexOf(Rules.Buildings, "auth_turret", b => b.Id);
        var k = new RecruitKnowledge { View = sim.ViewFor(0), Rules = Rules, BuildingCount = new int[Rules.Buildings.Count], HaveYard = true };
        k.Hud = new PlayerHud(10, 0, 5000, 100, 0, Enum.GetValues<ProductionCategory>().Select(c => new QueueView(c, Array.Empty<QueueItemView>(), -1)).ToArray(), [(ProductionCategory.Infantry, Infantry("auth_rifleman"))], false);
        k.Buildings.Add(new ViewActor(new EntityId(5, 1), ActorKind.Building, 0, Relation.Self, turret, new CellCoord(5, 5), new LeptonCoord(5 * 256, 5 * 256),
            100, 100, MissionKind.Guard, false, EntityId.None, false, 1, 1));
        k.Harvesters.Add(k.Buildings[0]);   // only its presence counts
        var rescue = new EconomyRescue();
        var log = new Log();
        var faction = RecruitFaction.For(Faction.Authority);
        // one unload, then none for longer than the stalled-income time
        rescue.Think(k, log, faction);
        for (int i = 0; i < EconomyRescue.StalledIncomeTicks + 400; i++) sim.Step(Array.Empty<Command>());
        rescue.Think(k, log, faction);
        Assert.Contains(new EntityId(5, 1), log.Sold);
    }

    [Fact]
    public void TheHomeGuardJoinsTheLastWave()
    {
        Log log = new Frozen { Soldiers = 1, Guards = 2 }.Run(3000);
        Assert.Equal(3, log.Attacking.Count);
    }

    [Fact]
    public void AHalfPaidItemIsGivenUpWhenItsRefundBuysAFighter()
    {
        int tank = Vehicle("auth_tank");
        Log log = new Frozen
        {
            Queue = Stalled(ProductionCategory.Vehicle, tank, 500),
            Buildable = [(ProductionCategory.Vehicle, tank), (ProductionCategory.Infantry, Infantry("auth_rifleman"))],
        }.Run(3000);
        Assert.Contains(ProductionCategory.Vehicle, log.Cancelled);
    }

    [Fact]
    public void ASideThatStillEarnsStaysHome() => Assert.Empty(new Frozen { Harvester = true, Rising = true }.Run(8000).Attacking);

    [Fact]
    public void ASideWithAnItemStillBeingBuiltStaysHome() =>
        Assert.Empty(new Frozen { Queue = new(ProductionCategory.Infantry, [new QueueItemView(0, 500, false)], -1) }.Run(8000).Attacking);

    [Fact]
    public void AMissionAiKeepsItsGuardWhileAnythingCanBeBought() => Assert.Empty(new Frozen { MissionBot = true, Cash = 4000 }.Run(8000).Attacking);
}
