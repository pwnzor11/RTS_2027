// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (modern I1): range ring of a hovered enemy defence.</summary>
public sealed class S56QolHoverRangeTests
{
    [Fact]
    public void Only_a_visible_enemy_building_gets_a_ring_and_only_when_the_setting_is_on()
    {
        Assert.True(HoverRange.Wanted(true, true, false, true));
        Assert.False(HoverRange.Wanted(false, true, false, true));
        Assert.False(HoverRange.Wanted(true, false, false, true));   // a unit
        Assert.False(HoverRange.Wanted(true, true, true, true));     // a remembered image
        Assert.False(HoverRange.Wanted(true, true, false, false));   // your own or an ally's
    }

    [Fact]
    public void The_setting_is_off_by_default_and_round_trips()
    {
        Assert.False(Settings.Default.HoverEnemyRange);
        Assert.True(Settings.Parse((Settings.Default with { HoverEnemyRange = true }).ToToml()).HoverEnemyRange);
    }
}
