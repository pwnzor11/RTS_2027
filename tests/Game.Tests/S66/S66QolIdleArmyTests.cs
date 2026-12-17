// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Ui;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: the idle-army button's list (idle combat units, same idle test as the harvesters) and its setting (off by default).</summary>
public sealed class S66QolIdleArmyTests
{
    private static readonly RuleSet Rules = RulesLoader.Load(RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("rules"));
    private static SimRules Sim => Rules.Sim;

    private static int HarvesterType => Enumerable.Range(0, Sim.Vehicles.Count).First(i => Sim.Vehicles[i].HarvestCapacity > 0);
    private static int TankType => Enumerable.Range(0, Sim.Vehicles.Count).First(i => Sim.Vehicles[i].PrimaryWeapon >= 0 && Sim.Vehicles[i].HarvestCapacity == 0);
    private static int GunnerType => Enumerable.Range(0, Sim.Infantry.Count).First(i => Sim.Infantry[i].PrimaryWeapon >= 0 && !Sim.Infantry[i].Engineer);
    private static int EngineerType => Enumerable.Range(0, Sim.Infantry.Count).First(i => Sim.Infantry[i].Engineer);

    private static ViewActor Unit(ActorKind kind, int slot, int type, bool idle, bool underground = false) =>
        new(new EntityId((ushort)slot, 1), kind, 0, Relation.Self, type, new CellCoord(slot, 2), new LeptonCoord(slot * 256, 512), 100, 100,
            idle ? MissionKind.Guard : MissionKind.Move, idle, EntityId.None, false, 1, 1) { Underground = underground };

    [Fact]
    public void Idle_tanks_and_gunners_are_army_and_harvesters_engineers_and_busy_units_are_not()
    {
        var own = new List<ViewActor>
        {
            Unit(ActorKind.Vehicle, 1, TankType, idle: true),
            Unit(ActorKind.Vehicle, 2, TankType, idle: false),
            Unit(ActorKind.Vehicle, 3, HarvesterType, idle: true),
            Unit(ActorKind.Infantry, 4, GunnerType, idle: true),
            Unit(ActorKind.Infantry, 5, EngineerType, idle: true),
            Unit(ActorKind.Infantry, 6, GunnerType, idle: true, underground: true),
        };
        var army = new List<ViewActor>();
        IdleFinder.Army(own, Sim, army);
        Assert.Equal(new ushort[] { 1, 4 }, army.Select(a => a.Id.Index).ToArray());
    }

    [Fact]
    public void The_army_button_is_off_by_default_and_survives_a_save_and_load()
    {
        Assert.False(Rts.Game.Settings.Default.IdleArmyButton);
        Assert.True(Rts.Game.Settings.Parse((Rts.Game.Settings.Default with { IdleArmyButton = true }).ToToml()).IdleArmyButton);
    }

    [Fact]
    public void The_army_button_caption_is_the_count_and_the_cycle_wraps_round()
    {
        Assert.Equal("IDLE ARMY 3", UiText.Format(UiText.IdleArmyButton, "count", "3"));
        var list = new List<ViewActor> { Unit(ActorKind.Vehicle, 1, TankType, true), Unit(ActorKind.Infantry, 4, GunnerType, true) };
        Assert.Equal(4, IdleFinder.Next(list, list[0].Id)!.Value.Id.Index);
        Assert.Equal(1, IdleFinder.Next(list, list[1].Id)!.Value.Id.Index);
    }
}
