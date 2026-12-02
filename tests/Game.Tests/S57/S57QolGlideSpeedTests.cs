// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (modern C3, follow-up): the camera glide speed.</summary>
public sealed class S57QolGlideSpeedTests
{
    [Fact]
    public void The_default_is_todays_rate_and_the_setting_round_trips()
    {
        Assert.Equal(100, Settings.Default.GlideSpeedPercent);
        Assert.Equal(CameraGlide.Rate, CameraGlide.RateFor(Settings.Default.GlideSpeedPercent));
        Assert.Equal(200, Settings.Parse((Settings.Default with { GlideSpeedPercent = 200 }).ToToml()).GlideSpeedPercent);
        Assert.Equal(100, Settings.Parse("version = 2\nglide_speed_percent = 120\n").GlideSpeedPercent);
    }

    [Fact]
    public void The_old_overload_is_the_normal_rate()
    {
        Vector2 a = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, out _);
        Vector2 b = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, CameraGlide.Rate, out _);
        Assert.Equal(a, b);
    }

    [Fact]
    public void A_faster_setting_covers_more_ground_in_one_frame_than_a_slower_one()
    {
        float slow = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, CameraGlide.RateFor(50), out _).X;
        float normal = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, CameraGlide.RateFor(100), out _).X;
        float fast = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, CameraGlide.RateFor(200), out _).X;
        Assert.True(slow < normal && normal < fast);
        Assert.Equal("Slow", PlayChoices.GlideSpeedText(50));
        Assert.Equal(200, PlayChoices.Step(PlayChoices.GlideSpeeds, 100, 1));
    }
}
