// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;
using Xunit;

namespace Rts.Game.Tests.S73;

// S73 PT-112: a drill's briefing showed its title twice (the screen title and the "# Drill: ..." heading that starts its text).
public sealed class S73BriefingTitleTests
{
    [Fact]
    public void A_leading_heading_that_repeats_the_title_is_dropped_with_the_blank_lines_after_it()
    {
        const string text = "# Drill: Raid\n\n**Authority. Practice range.**\n\nAn enemy depot sits in the north-east.";

        string shown = BriefingModel.WithoutTitleHeading(text, "Drill: Raid");

        Assert.Equal("**Authority. Practice range.**\n\nAn enemy depot sits in the north-east.", shown);
    }

    [Fact]
    public void A_heading_that_is_not_the_title_is_kept()
    {
        const string text = "# Orders\n\nHold the bridge.";

        Assert.Equal(text, BriefingModel.WithoutTitleHeading(text, "Drill: Raid"));
    }

    [Fact]
    public void Text_without_a_heading_is_unchanged()
    {
        const string text = "**Authority.** Wreck the depot.";

        Assert.Equal(text, BriefingModel.WithoutTitleHeading(text, "Drill: Raid"));
    }

    [Fact]
    public void A_drill_briefing_loses_only_its_title_heading()
    {
        string shown = BriefingModel.WithoutTitleHeading("# Drill: Build order\n\nBuild a Refinery.", "Drill: Build order");
        Assert.StartsWith("Build a Refinery.", shown);
    }
}
