// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the setting "Group key centres the view".</summary>
public sealed class S58QolGroupCentreTests
{
    [Fact]
    public void A_recall_centres_on_the_second_tap_always_and_on_the_first_only_with_the_setting()
    {
        Assert.False(ControlGroups.RecallCentres(false, false));
        Assert.True(ControlGroups.RecallCentres(false, true));
        Assert.True(ControlGroups.RecallCentres(true, false));
        Assert.True(ControlGroups.RecallCentres(true, true));
    }

    [Fact]
    public void The_setting_defaults_off_and_round_trips()
    {
        Assert.False(Settings.Default.GroupRecallCentres);
        Assert.True(Settings.Parse((Settings.Default with { GroupRecallCentres = true }).ToToml()).GroupRecallCentres);
        Assert.False(Settings.Parse("version = 2\n").GroupRecallCentres);
        Assert.False(Settings.Parse("version = 2\ngroup_recall_centres = 5\n").GroupRecallCentres);   // a wrong type falls back
    }
}
