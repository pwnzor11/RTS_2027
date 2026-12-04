// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Tests.S60;

/// <summary>S60 (Q-s59-2, D-390): the "try an easier tier" game-over line is a setting, off by default.</summary>
public sealed class S60EasierTierTipTests
{
    [Fact]
    public void The_tip_is_off_by_default()
    {
        Assert.False(Settings.Default.EasierTierTip);
        Assert.False(Settings.Parse("").EasierTierTip);
    }

    [Fact]
    public void The_setting_round_trips_through_the_settings_file()
    {
        Settings on = Settings.Default with { EasierTierTip = true };
        string text = on.ToToml();
        Assert.Contains("easier_tier_tip = true", text);
        Assert.True(Settings.Parse(text).EasierTierTip);
        Assert.False(Settings.Parse(Settings.Default.ToToml()).EasierTierTip);
    }
}
