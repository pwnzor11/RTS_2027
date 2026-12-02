// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (QOL-06 follow-up): hover info delay setting.</summary>
public sealed class S56QolHoverDelayTests
{
    [Fact]
    public void The_default_is_todays_dwell_and_it_round_trips()
    {
        Assert.Equal(HoverInfo.DwellMs, Settings.Default.HoverDelayMs);
        Assert.Equal(1000, Settings.Parse((Settings.Default with { HoverDelayMs = 1000 }).ToToml()).HoverDelayMs);
        Assert.Equal(0, Settings.Parse("version = 2\nhover_delay_ms = 0\n").HoverDelayMs);
        Assert.Equal(250, Settings.Parse("version = 2\nhover_delay_ms = 300\n").HoverDelayMs);
    }

    [Fact]
    public void Stepping_goes_off_fast_normal_slow_and_wraps()
    {
        Assert.Equal(1000, PlayChoices.Step(PlayChoices.HoverDelays, 500, 1));
        Assert.Equal(0, PlayChoices.Step(PlayChoices.HoverDelays, 1000, 1));
        Assert.Equal(1000, PlayChoices.Step(PlayChoices.HoverDelays, 0, -1));
        Assert.Equal("Off", PlayChoices.HoverDelayText(0));
        Assert.Equal("Normal (0.5 s)", PlayChoices.HoverDelayText(500));
    }
}
