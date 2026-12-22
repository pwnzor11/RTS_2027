// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace Rts.Sim.Tests.S68;

/// <summary>S68 (D-432, D-433): unit numbers that were left at placeholders, or that said something else than the unit's role.</summary>
public sealed class UnitRoleDataTests
{
    private static readonly SimRules R = RulesLoader.Load(RulesLocator.FindRulesDir(AppContext.BaseDirectory)!).Sim;
    private static VehicleType V(string id) => R.Vehicles[SimRules.IndexOf(R.Vehicles, id, x => x.Id)];
    private static InfantryType I(string id) => R.Infantry[SimRules.IndexOf(R.Infantry, id, x => x.Id)];
    private static WeaponType W(string id) => R.Weapons[SimRules.IndexOf(R.Weapons, id, x => x.Id)];

    [Theory]
    [InlineData("dir_dirigible")]
    [InlineData("dir_great_dirigible")]
    [InlineData("lb_rotor")]
    [InlineData("exp_gunship")]
    [InlineData("exp_gyro")]
    public void The_Interceptor_can_catch_what_it_hunts(string prey) => Assert.True(V("auth_interceptor").Speed > V(prey).Speed);

    [Fact]
    public void No_aircraft_is_slower_than_the_soldiers_below_it_but_the_Great_Dirigible()
    {
        int rifleman = I("auth_rifleman").Speed;
        Assert.All(R.Vehicles.Where(v => v.Locomotion == Locomotion.Air && v.Id != "dir_great_dirigible"), v => Assert.True(v.Speed > rifleman, v.Id));
    }

    [Fact]
    public void Anti_air_defences_reach_as_far_as_the_Jet()
    {
        int jet = W("exp_jet_missile").Range;
        foreach (string gun in new[] { "auth_flak_gun", "lb_flak_gun", "dir_rocket_nest_gun", "exp_sam_missile" }) Assert.True(W(gun).Range >= jet, gun);
    }

    [Fact]
    public void The_powered_suit_is_heavy_armour() => Assert.Equal(ArmorClass.Heavy, I("exp_ironbound").Armor);

    [Fact]
    public void The_Agitprop_Crawler_and_the_Commissar_help_the_same_infantry() =>
        Assert.Equal(I("dir_commissar").AuraTargets.OrderBy(x => x), V("dir_agitprop").AuraTargets.OrderBy(x => x));

    [Fact]
    public void The_installer_removes_old_game_data_before_an_update()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "RTS_2027.slnx"))) d = d.Parent;
        string iss = File.ReadAllText(Path.Combine(d!.FullName, "installer", "rts_2027.iss")).Replace("\r", "");
        Assert.Contains("[InstallDelete]\nType: filesandordirs; Name: \"{app}\\data\"\n", iss);
    }
}
