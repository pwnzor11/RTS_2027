// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (modern C3): smooth camera jumps.</summary>
public sealed class S56QolCameraGlideTests
{
    [Fact]
    public void A_step_moves_part_of_the_way_and_never_overshoots()
    {
        Vector2 next = CameraGlide.Step(Vector2.Zero, new Vector2(1000f, 0f), 1f / 60f, out bool arrived);
        Assert.False(arrived);
        Assert.InRange(next.X, 1f, 999f);
    }

    [Fact]
    public void Repeated_steps_arrive_exactly_on_the_target()
    {
        Vector2 at = Vector2.Zero, target = new(640f, -320f);
        bool arrived = false;
        for (int i = 0; i < 600 && !arrived; i++) at = CameraGlide.Step(at, target, 1f / 60f, out arrived);
        Assert.True(arrived);
        Assert.Equal(target, at);
    }

    [Fact]
    public void Already_there_is_arrived_and_the_setting_is_off_by_default()
    {
        CameraGlide.Step(new Vector2(5f, 5f), new Vector2(5f, 5f), 0.016f, out bool arrived);
        Assert.True(arrived);
        Assert.False(Settings.Default.SmoothCamera);
        Assert.True(Settings.Parse((Settings.Default with { SmoothCamera = true }).ToToml()).SmoothCamera);
    }
}
