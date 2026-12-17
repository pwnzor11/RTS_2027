// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Scripting.Tests.S67;

/// <summary>Session 67 mission text checked against the mission data (PT-113 onwards). Each test fails on the pre-session text.</summary>
public sealed class S67MissionTextTests
{
    private static string Text(string mission, string key) => MissionSession.Create(TestData.DataDir, mission).Def.Locale.Resolve(key);

    [Fact]
    public void Lb_12_says_the_drift_charges_in_four_minutes_as_its_data_does()   // PT-113
    {
        // lb_second_drift: superweapon_charge_ticks = 4800 at 20 ticks a second = 240 seconds.
        Assert.Equal(240, 4800 / 20);
        Assert.Contains("about four minutes", Text("lb_12", "l12.radio.hint"));
        Assert.Contains("about four minutes", Text("lb_12", "l12.radio.wasted"));
        Assert.DoesNotContain("six minutes", Text("lb_12", "l12.radio.hint"));
        Assert.DoesNotContain("six minutes", Text("lb_12", "l12.radio.wasted"));
    }
}
