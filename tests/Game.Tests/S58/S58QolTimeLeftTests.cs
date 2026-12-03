// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Ui.Sidebar;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the time left on the cameo that is being built.</summary>
public sealed class S58QolTimeLeftTests
{
    [Fact]
    public void The_seconds_left_round_up_and_reach_zero_when_done()
    {
        int total = 10 * SimConstants.TicksPerSecond;
        Assert.Equal(10, TimeLeft.Seconds(0, total));
        Assert.Equal(5, TimeLeft.Seconds(500, total));
        Assert.Equal(1, TimeLeft.Seconds(999, total));   // a part second counts as a whole one
        Assert.Equal(0, TimeLeft.Seconds(1000, total));
        Assert.Equal(0, TimeLeft.Seconds(300, 0));   // an unknown build time shows nothing
        Assert.Equal(10, TimeLeft.Seconds(-50, total));
        Assert.Equal(0, TimeLeft.Seconds(2000, total));
    }

    [Fact]
    public void The_text_is_seconds_then_minutes_and_seconds()
    {
        Assert.Equal("0s", TimeLeft.Text(0));
        Assert.Equal("12s", TimeLeft.Text(12));
        Assert.Equal("59s", TimeLeft.Text(59));
        Assert.Equal("1:00", TimeLeft.Text(60));
        Assert.Equal("1:05", TimeLeft.Text(65));
        Assert.Equal("12:30", TimeLeft.Text(750));
    }

    [Fact]
    public void The_total_is_the_figure_the_tooltip_shows()
    {
        string dir = RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");
        SimRules rules = RulesLoader.Load(dir).Sim;
        int power = SimRules.IndexOf(rules.Buildings, "auth_power", b => b.Id);
        Assert.True(power >= 0);
        int cost = rules.Buildings[power].Cost;
        int total = TimeLeft.TotalTicks(rules, ProductionCategory.Structure, power, cost);
        Assert.True(total > 0);
        int tooltipSeconds = (total + SimConstants.TicksPerSecond - 1) / SimConstants.TicksPerSecond;
        Assert.Contains("Time " + tooltipSeconds + "s", CameoTooltip.Head(rules, ProductionCategory.Structure, power, cost, null)[1]);
        Assert.Equal(0, TimeLeft.TotalTicks(rules, ProductionCategory.Structure, 9999, 100));
    }

    [Fact]
    public void The_setting_defaults_on_because_it_only_adds_information_and_round_trips()
    {
        Assert.True(Settings.Default.ShowTimeLeft);
        Assert.False(Settings.Parse((Settings.Default with { ShowTimeLeft = false }).ToToml()).ShowTimeLeft);
        Assert.True(Settings.Parse("version = 2\n").ShowTimeLeft);
    }
}
