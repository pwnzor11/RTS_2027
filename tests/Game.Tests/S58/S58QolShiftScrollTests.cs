// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13 (cnc#41, feel): how much faster Shift makes the view scroll.</summary>
public sealed class S58QolShiftScrollTests
{
    [Fact]
    public void The_default_is_todays_double_speed_and_the_setting_round_trips()
    {
        Assert.Equal(2, Settings.Default.ShiftScrollMultiplier);
        Assert.Equal(CameraScroll.ShiftMultiplier, Settings.Default.ShiftScrollMultiplier);
        Assert.Equal(4, Settings.Parse((Settings.Default with { ShiftScrollMultiplier = 4 }).ToToml()).ShiftScrollMultiplier);
        Assert.Equal(2, Settings.Parse("version = 2\n").ShiftScrollMultiplier);
        Assert.Equal(3, Settings.Parse("version = 2\nshift_scroll_multiplier = 3\n").ShiftScrollMultiplier);
        Assert.Equal(4, Settings.Parse("version = 2\nshift_scroll_multiplier = 9\n").ShiftScrollMultiplier);   // snaps to the nearest choice
    }

    [Fact]
    public void The_speed_follows_the_multiplier_only_while_Shift_is_held()
    {
        Assert.Equal(1800f, CameraScroll.Speed(900, true));   // unchanged call: x2
        Assert.Equal(900f, CameraScroll.Speed(900, true, 1));
        Assert.Equal(2700f, CameraScroll.Speed(900, true, 3));
        Assert.Equal(900f, CameraScroll.Speed(900, false, 4));
        Assert.Equal(900f, CameraScroll.Speed(900, true, 0));   // never slower than the plain speed
        Assert.Equal(new Microsoft.Xna.Framework.Vector2(0f, 360f), CameraScroll.FrameDelta(new Microsoft.Xna.Framework.Vector2(0f, 1f), 900, true, 0.1f, 4));
    }

    [Fact]
    public void Stepping_wraps_and_the_texts_name_the_choices()
    {
        Assert.Equal(3, PlayChoices.Step(PlayChoices.ShiftScrolls, 2, 1));
        Assert.Equal(1, PlayChoices.Step(PlayChoices.ShiftScrolls, 4, 1));
        Assert.Equal("x2 (normal)", PlayChoices.ShiftScrollText(2));
        Assert.Equal("Off (x1)", PlayChoices.ShiftScrollText(1));
    }
}
