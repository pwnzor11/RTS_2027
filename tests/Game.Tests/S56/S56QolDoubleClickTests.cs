// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#42 feel): the double-click speed setting.</summary>
public sealed class S56QolDoubleClickTests
{
    [Fact]
    public void The_default_is_todays_window_and_it_round_trips()
    {
        Assert.Equal((int)TapTracker<int>.WindowMs, Settings.Default.DoubleClickMs);
        Assert.Equal(500, Settings.Parse((Settings.Default with { DoubleClickMs = 500 }).ToToml()).DoubleClickMs);
        Assert.Equal(250, Settings.Parse("version = 2\ndouble_click_ms = 200\n").DoubleClickMs);
    }

    [Fact]
    public void A_slower_window_accepts_a_later_second_tap()
    {
        var normal = new TapTracker<int>();
        normal.Tap(1, 0);
        Assert.False(normal.Tap(1, 450));

        var slow = new TapTracker<int> { Window = 500 };
        slow.Tap(1, 0);
        Assert.True(slow.Tap(1, 450));
    }

    [Fact]
    public void A_fast_window_rejects_what_normal_accepts()
    {
        var fast = new TapTracker<int> { Window = 250 };
        fast.Tap(1, 0);
        Assert.False(fast.Tap(1, 300));
        var normal = new TapTracker<int>();
        normal.Tap(1, 0);
        Assert.True(normal.Tap(1, 300));
    }

    [Fact]
    public void The_row_text_names_the_speed()
    {
        Assert.Equal("Normal (350 ms)", PlayChoices.DoubleClickText(350));
        Assert.Equal(500, PlayChoices.Step(PlayChoices.DoubleClickMs, 350, 1));
    }
}
