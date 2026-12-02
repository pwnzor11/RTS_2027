// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13: reverse wheel zoom.</summary>
public sealed class S56QolWheelZoomTests
{
    [Theory]
    [InlineData(120, false, 1)]
    [InlineData(-120, false, -1)]
    [InlineData(120, true, -1)]
    [InlineData(-120, true, 1)]
    [InlineData(0, true, 0)]
    public void The_wheel_zooms_in_or_out_by_the_setting(int delta, bool reverse, int expected) =>
        Assert.Equal(expected, WheelZoom.Steps(delta, reverse));

    [Fact]
    public void It_is_off_by_default_and_round_trips()
    {
        Assert.False(Settings.Default.ReverseWheelZoom);
        Assert.True(Settings.Parse((Settings.Default with { ReverseWheelZoom = true }).ToToml()).ReverseWheelZoom);
    }
}
