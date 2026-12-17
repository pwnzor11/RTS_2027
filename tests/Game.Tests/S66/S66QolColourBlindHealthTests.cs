// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Render;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: the colour-blind health bar ramp, its notches, and the Settings key (off by default).</summary>
public sealed class S66QolColourBlindHealthTests
{
    [Fact]
    public void The_standard_ramp_is_the_same_green_yellow_red_as_before()
    {
        Assert.Equal(new Color(0x3C, 0xC8, 0x50), HealthBarPalette.FillFor(false, 0.9f));
        Assert.Equal(new Color(0xE8, 0xC0, 0x30), HealthBarPalette.FillFor(false, 0.4f));
        Assert.Equal(new Color(0xD0, 0x30, 0x30), HealthBarPalette.FillFor(false, 0.1f));
    }

    [Fact]
    public void The_colour_blind_ramp_is_blue_yellow_and_dark_and_differs_from_the_standard_one()
    {
        Color blue = HealthBarPalette.FillFor(true, 0.9f);
        Color yellow = HealthBarPalette.FillFor(true, 0.4f);
        Color dark = HealthBarPalette.FillFor(true, 0.1f);
        Assert.True(blue.B > blue.R && blue.B > blue.G);
        Assert.True(yellow.R > 200 && yellow.G > 180 && yellow.B < 100);
        Assert.True(dark.R < 130 && dark.G < 130 && dark.B < 140);
        for (float f = 0f; f <= 1f; f += 0.1f) Assert.NotEqual(HealthBarPalette.FillFor(false, f), HealthBarPalette.FillFor(true, f));
    }

    [Fact]
    public void The_colour_blind_bar_has_notches_at_half_and_a_quarter_and_the_standard_bar_has_none()
    {
        Assert.Equal(new[] { 20, 10 }, HealthBarPalette.NotchOffsets(true, 40));
        Assert.Empty(HealthBarPalette.NotchOffsets(false, 40));
        Assert.Empty(HealthBarPalette.NotchOffsets(true, 0));
    }

    [Fact]
    public void The_colour_blind_setting_is_off_by_default_and_survives_a_save_and_load()
    {
        Assert.False(Settings.Default.ColourBlindHealthBars);
        Settings on = Settings.Default with { ColourBlindHealthBars = true };
        Assert.True(Settings.Parse(on.ToToml()).ColourBlindHealthBars);
        Assert.False(Settings.Parse(Settings.Default.ToToml()).ColourBlindHealthBars);
    }
}
