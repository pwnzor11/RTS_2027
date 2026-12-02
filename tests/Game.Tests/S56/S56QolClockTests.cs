// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13: the match clock setting, and the Play options rows.</summary>
public sealed class S56QolClockTests
{
    [Fact]
    public void The_clock_is_on_by_default_and_the_setting_round_trips()
    {
        Assert.True(Settings.Default.ShowMatchClock);
        Assert.False(Settings.Parse((Settings.Default with { ShowMatchClock = false }).ToToml()).ShowMatchClock);
        Assert.True(Settings.Parse("version = 2\n").ShowMatchClock);
    }

    [Fact]
    public void Every_new_default_keeps_the_way_the_game_always_behaved()
    {
        Settings d = Settings.Default;
        Assert.False(d.ClassicMouse);
        Assert.False(d.SmoothCamera);
        Assert.False(d.StickyShift);
        Assert.False(d.HoverEnemyRange);
        Assert.False(d.ReverseWheelZoom);
        Assert.Equal(12, d.EdgeScrollBand);
        Assert.Equal(350, d.DoubleClickMs);
        Assert.Equal(500, d.HoverDelayMs);
        Assert.Equal("Show match clock: On", PlaySettingsScreen.OnOff("Show match clock", d.ShowMatchClock));
    }
}
