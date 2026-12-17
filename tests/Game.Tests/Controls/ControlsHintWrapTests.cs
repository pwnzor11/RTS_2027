// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Linq;
using Rts.Game.Screens;
using Xunit;

namespace Rts.Game.Tests.Controls;

public class ControlsHintWrapTests
{
    private static int Measure(string text) => text.Length * 6;

    [Fact]
    public void A_long_hint_wraps_into_rows_that_each_fit_the_room()
    {
        const string hint = "Up/Down select   Enter or click: rebind   Left or right-click: second key   Wheel: scroll   Esc: back";
        var rows = ControlsScreen.HintLines(hint, 200, Measure);

        Assert.True(rows.Count is > 1 and <= ControlsScreen.HintLineLimit);
        Assert.All(rows, r => Assert.True(Measure(r) <= 200));
    }

    [Fact]
    public void Wrapping_loses_no_words()
    {
        const string message = "Press the second key for this action.  Delete: clear it.  Esc: cancel.";
        var rows = ControlsScreen.HintLines(message, 240, Measure);

        string joined = string.Join(" ", rows);
        Assert.Equal(
            message.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            joined.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void A_short_hint_stays_on_one_row()
    {
        var rows = ControlsScreen.HintLines("Esc: back", 500, Measure);

        Assert.Equal(new[] { "Esc: back" }, rows);
    }
}
