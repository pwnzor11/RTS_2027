// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;

namespace Rts.Game.Tests.S67;

/// <summary>PT-94: the first-run offer calls the tutorial short, not "5-minute" (it is not timed).</summary>
public sealed class S67TutorialOfferTests
{
    [Fact]
    public void First_run_offer_calls_the_tutorial_short()
    {
        Assert.Contains("short tutorial", FirstRunOffer.Text);
        Assert.DoesNotContain("5-minute", FirstRunOffer.Text);
    }
}
