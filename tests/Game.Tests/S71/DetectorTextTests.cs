// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Render;
using Rts.Game.Ui.Sidebar;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S71;

/// <summary>s71 (M22): the tooltips of the eight types quote radii and ranges: they must follow the rules.</summary>
public class DetectorTextTests
{
    private static readonly SimRules R = RulesLoader.Load(RulesLocator.FindRulesDir(AppContext.BaseDirectory)!).Sim;
    private static BuildingType B(string id) => R.Buildings.Single(b => b.Id == id);
    private static VehicleType V(string id) => R.Vehicles.Single(v => v.Id == id);
    private static int Cells(int weapon) => R.Weapons[weapon].Range / SimConstants.LeptonsPerCell;

    [Fact]
    public void Tooltips_QuoteTheNumbersOfTheRules()
    {
        Assert.Contains($"within {B("auth_shore_battery").SonarRadius} cells", TodayText.Cameo("auth_shore_battery"));
        BuildingType g = B("dir_listening_gallery");
        Assert.Equal(g.SonarRadius, g.SeismicRadius);
        Assert.Contains($"within {g.SonarRadius} cells, stealth within {g.StealthRadius}", TodayText.Cameo("dir_listening_gallery"));
        BuildingType m = B("lb_dowser_mast");
        Assert.Equal(m.SonarRadius, m.SeismicRadius);
        Assert.Contains($"within {m.SonarRadius} cells", TodayText.Cameo("lb_dowser_mast"));
        Assert.Contains($"within {B("exp_geophone").SeismicRadius} cells", TodayText.Cameo("exp_geophone"));
        Assert.Contains($"within {V("dir_storm_dirigible").SonarRadius} cells", TodayText.Cameo("dir_storm_dirigible"));
        Assert.Contains($"{Cells(B("lb_long_sling").PrimaryWeapon)} cells", TodayText.Cameo("lb_long_sling_packed"));
        Assert.Contains($"{Cells(B("lb_long_sling").PrimaryWeapon)} cells", TodayText.Cameo("lb_long_sling"));
        Assert.Contains($"at {Cells(V("exp_breacher").PrimaryWeapon)} cells", TodayText.Cameo("exp_breacher"));
    }

    [Theory]
    [InlineData("auth_seismograph", 8)]
    [InlineData("exp_picket", 9)]
    [InlineData("dir_listening_gallery", 8)]
    [InlineData("auth_turret", 0)]
    public void DetectionCells_AreTheLargestRadius(string id, int cells) =>
        Assert.Equal(cells, RangeOverlay.DetectionCells(R, SimRules.IndexOf(R.Buildings, id, b => b.Id)));
}
