// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the kills line in the HUD.</summary>
public sealed class S58QolKillLineTests
{
    [Fact]
    public void The_line_shows_kills_and_all_losses()
    {
        Assert.Equal("Kills 0  Lost 0", KillLine.Format(default));
        Assert.Equal("Kills 12  Lost 7", KillLine.Format(new PlayerStats(30, 5, 4, 2, 12, 0, 0)));
    }

    [Fact]
    public void The_setting_defaults_off_and_round_trips()
    {
        Assert.False(Settings.Default.ShowKillLine);
        Assert.True(Settings.Parse((Settings.Default with { ShowKillLine = true }).ToToml()).ShowKillLine);
        Assert.False(Settings.Parse("version = 2\n").ShowKillLine);
    }
}
