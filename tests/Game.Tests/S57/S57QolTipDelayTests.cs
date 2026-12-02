// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (QOL-06, follow-up): the sidebar tooltip delay.</summary>
public sealed class S57QolTipDelayTests
{
    [Fact]
    public void Instant_shows_at_once_and_a_delay_waits_for_the_mouse_to_rest()
    {
        var d = new TipDelay();
        Assert.True(d.Visible("Rifleman", 1000, 0));
        var slow = new TipDelay();
        Assert.False(slow.Visible("Rifleman", 1000, 400));
        Assert.False(slow.Visible("Rifleman", 1399, 400));
        Assert.True(slow.Visible("Rifleman", 1400, 400));
    }

    [Fact]
    public void Moving_to_another_cameo_or_leaving_starts_the_wait_again()
    {
        var d = new TipDelay();
        d.Visible("Rifleman", 0, 400);
        Assert.True(d.Visible("Rifleman", 500, 400));
        Assert.False(d.Visible("Rocketeer", 600, 400));
        Assert.True(d.Visible("Rocketeer", 1000, 400));
        Assert.False(d.Visible(null, 1100, 400));
        Assert.False(d.Visible("Rocketeer", 1200, 400));
    }

    [Fact]
    public void Off_never_shows_and_the_setting_defaults_to_instant()
    {
        var d = new TipDelay();
        Assert.False(d.Visible("Rifleman", 0, -1));
        Assert.False(d.Visible("Rifleman", 100000, -1));
        Assert.Equal(0, Settings.Default.SidebarTipDelayMs);
        Assert.Equal(-1, Settings.Parse((Settings.Default with { SidebarTipDelayMs = -1 }).ToToml()).SidebarTipDelayMs);
        Assert.Equal(400, Settings.Parse("version = 2\nsidebar_tip_delay_ms = 500\n").SidebarTipDelayMs);
        Assert.Equal("Off", PlayChoices.TipDelayText(-1));
        Assert.Equal(0, PlayChoices.Step(PlayChoices.TipDelays, -1, 1));
    }
}
