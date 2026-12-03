// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13 (cnc#41, feel): the edge scroll waits until the mouse has rested at the edge.</summary>
public sealed class S58QolEdgeDelayTests
{
    private static readonly Vector2 Left = new(-1f, 0f);

    [Fact]
    public void No_delay_scrolls_at_once_as_always()
    {
        var d = new EdgeDwell();
        Assert.Equal(Left, d.Gate(Left, 1000, 0));
        Assert.Equal(Vector2.Zero, d.Gate(Vector2.Zero, 1010, 0));
    }

    [Fact]
    public void A_delay_holds_the_scroll_back_until_the_mouse_has_rested_and_leaving_starts_it_over()
    {
        var d = new EdgeDwell();
        Assert.Equal(Vector2.Zero, d.Gate(Left, 1000, 200));
        Assert.Equal(Vector2.Zero, d.Gate(Left, 1199, 200));
        Assert.Equal(Left, d.Gate(Left, 1200, 200));
        Assert.Equal(Left, d.Gate(Left, 5000, 200));
        Assert.Equal(Vector2.Zero, d.Gate(Vector2.Zero, 5010, 200));   // the mouse left the edge
        Assert.Equal(Vector2.Zero, d.Gate(Left, 5020, 200));           // and the wait starts again
        Assert.Equal(Left, d.Gate(Left, 5220, 200));
    }

    [Fact]
    public void The_default_is_none_and_the_setting_round_trips_and_snaps()
    {
        Assert.Equal(0, Settings.Default.EdgeScrollDelayMs);
        Assert.Equal(500, Settings.Parse((Settings.Default with { EdgeScrollDelayMs = 500 }).ToToml()).EdgeScrollDelayMs);
        Assert.Equal(0, Settings.Parse("version = 2\n").EdgeScrollDelayMs);
        Assert.Equal(200, Settings.Parse("version = 2\nedge_scroll_delay_ms = 250\n").EdgeScrollDelayMs);
        Assert.Equal(200, PlayChoices.Step(PlayChoices.EdgeDelays, 0, 1));
        Assert.Equal(0, PlayChoices.Step(PlayChoices.EdgeDelays, 500, 1));
        Assert.Equal("None", PlayChoices.EdgeDelayText(0));
        Assert.Equal("Short (0.2 s)", PlayChoices.EdgeDelayText(200));
    }
}
