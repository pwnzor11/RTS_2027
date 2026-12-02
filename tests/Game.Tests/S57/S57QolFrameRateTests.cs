// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#41, feel): the frame rate limit setting.</summary>
public sealed class S57QolFrameRateTests
{
    [Fact]
    public void The_default_is_the_60_a_second_the_game_always_used_and_it_round_trips()
    {
        Assert.Equal(60, Settings.Default.FrameRateLimit);
        Assert.Equal(166_667, PlayChoices.FrameTicks(Settings.Default.FrameRateLimit));
        Assert.Equal(120, Settings.Parse((Settings.Default with { FrameRateLimit = 120 }).ToToml()).FrameRateLimit);
        Assert.Equal(60, Settings.Parse("version = 2\n").FrameRateLimit);
        Assert.Equal(30, Settings.Parse("version = 2\nframe_rate_limit = 25\n").FrameRateLimit);   // snaps to the nearest choice
        Assert.Equal(120, Settings.Parse("version = 2\nframe_rate_limit = 500\n").FrameRateLimit);
    }

    [Fact]
    public void Stepping_wraps_round_the_three_limits_and_the_frame_time_follows()
    {
        Assert.Equal(120, PlayChoices.Step(PlayChoices.FrameRates, 60, 1));
        Assert.Equal(30, PlayChoices.Step(PlayChoices.FrameRates, 120, 1));
        Assert.Equal(120, PlayChoices.Step(PlayChoices.FrameRates, 30, -1));
        Assert.Equal(333_333, PlayChoices.FrameTicks(30));
        Assert.Equal(83_333, PlayChoices.FrameTicks(120));
        Assert.Equal("30 a second", PlayChoices.FrameRateText(30));
    }
}
