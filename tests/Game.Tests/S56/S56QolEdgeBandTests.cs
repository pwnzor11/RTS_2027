// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#41 feel): the edge-scroll band width setting.</summary>
public sealed class S56QolEdgeBandTests
{
    [Fact]
    public void The_default_is_todays_band_and_it_round_trips()
    {
        Assert.Equal(CameraScroll.EdgeBandPx, Settings.Default.EdgeScrollBand);
        Assert.Equal(24, Settings.Parse((Settings.Default with { EdgeScrollBand = 24 }).ToToml()).EdgeScrollBand);
        Assert.Equal(12, Settings.Parse("version = 2\nedge_scroll_band = 13\n").EdgeScrollBand);   // snaps to the nearest choice
        Assert.Equal(12, Settings.Parse("version = 2\n").EdgeScrollBand);
    }

    [Fact]
    public void Stepping_wraps_round_the_three_widths()
    {
        Assert.Equal(24, PlayChoices.Step(PlayChoices.EdgeBands, 12, 1));
        Assert.Equal(6, PlayChoices.Step(PlayChoices.EdgeBands, 24, 1));
        Assert.Equal(24, PlayChoices.Step(PlayChoices.EdgeBands, 6, -1));
        Assert.Equal("Wide (24 px)", PlayChoices.EdgeBandText(24));
    }

    [Fact]
    public void A_wider_band_scrolls_where_a_narrow_one_does_not()
    {
        var window = new Rectangle(0, 0, 1000, 600);
        var mouse = new Point(20, 300);
        Assert.Equal(Vector2.Zero, CameraScroll.EdgeDirection(mouse, window, true, true, false, 6));
        Assert.Equal(new Vector2(-1f, 0f), CameraScroll.EdgeDirection(mouse, window, true, true, false, 24));
    }
}
