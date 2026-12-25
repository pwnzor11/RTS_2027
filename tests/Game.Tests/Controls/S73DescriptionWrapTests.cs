// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Linq;
using Rts.Game.Controls;
using Rts.Game.Screens;
using Rts.Game.Ui;
using Rts.Game.Ui.Fonts;
using Xunit;

namespace Rts.Game.Tests.Controls;

// S73 PT-101: a long key description wraps onto a second line inside its column instead of running past it.
public sealed class S73DescriptionWrapTests
{
    private static int Measure(string text) => text.Length * 6;

    [Fact]
    public void A_description_that_fits_stays_on_one_line()
    {
        var lines = ControlsScreen.DescriptionLines("Zoom", 200, Measure);

        Assert.Equal(new[] { "Zoom" }, lines);
        Assert.False(ControlsScreen.DescriptionCut("Zoom", 200, Measure));
    }

    [Fact]
    public void A_longer_description_wraps_onto_a_second_line_and_is_not_cut()
    {
        const string text = "Select every unit of the selected type, map-wide (Shift: add)";
        var lines = ControlsScreen.DescriptionLines(text, 300, Measure);

        Assert.Equal(2, lines.Count);
        Assert.All(lines, l => Assert.True(Measure(l) <= 300));
        Assert.Equal(text.Split(' '), string.Join(" ", lines).Split(' '));
        Assert.False(ControlsScreen.DescriptionCut(text, 300, Measure));
    }

    [Fact]
    public void A_description_longer_than_two_lines_is_cut_with_dots_on_the_second_line()
    {
        const string text = "Queue a waypoint, or on an enemy an attack: the selection walks the queue in order (up to 8); any plain order clears it";
        var lines = ControlsScreen.DescriptionLines(text, 300, Measure);

        Assert.Equal(ControlsScreen.DescriptionLineLimit, lines.Count);
        Assert.EndsWith("...", lines[^1]);
        Assert.All(lines, l => Assert.True(Measure(l) <= 300));
        Assert.True(ControlsScreen.DescriptionCut(text, 300, Measure));
    }

    [Fact]
    public void Max_scroll_is_the_first_item_from_which_the_rest_fits_the_page()
    {
        int[] heights = { 1, 2, 1, 2, 2, 1 };

        Assert.Equal(0, ControlsScreen.MaxScroll(heights, 20));
        Assert.Equal(2, ControlsScreen.MaxScroll(heights, 6));   // items 2..5 take 1 + 2 + 2 + 1 = 6 lines; item 1 would make 8
        Assert.Equal(3, ControlsScreen.MaxScroll(heights, 5));   // items 3..5 take 5 lines; item 2 would make 6
    }

    [Theory]
    [InlineData(2)]    // 100 % at 1280x720 (UI scale 1.0 is two units)
    [InlineData(3.2f)] // the largest scale 1280x720 holds (200 % setting, clamped to 1.6)
    public void Every_binding_description_fits_the_key_list_in_at_most_two_lines(float units)
    {
        UiUnit scale = new(units);
        // The key list's geometry, as ControlsScreen lays it out at 1280x720.
        int width = Math.Min(1280 - 8 * scale, 140 * scale * BitmapFont.Advance / 2);
        int listWidth = width - 2 * (5 * scale) - 5 * scale;
        int keyCol = 0;
        foreach (ControlRow r in GameKeys.Rows) keyCol = Math.Max(keyCol, BitmapFont.Measure(r.LabelFor(KeyBindings.Default), scale));
        keyCol = Math.Max(keyCol, BitmapFont.Measure("Left click (attack-move armed)", scale)) + 12 * scale + BitmapFont.Measure(" / Insert", scale);
        int room = listWidth - keyCol;
        Assert.True(room > 0);

        foreach (ControlRow row in GameKeys.Rows)
        {
            var lines = ControlsScreen.DescriptionLines(row.Description, room, t => BitmapFont.Measure(t, scale));
            Assert.InRange(lines.Count, 1, ControlsScreen.DescriptionLineLimit);
            Assert.All(lines, l => Assert.True(BitmapFont.Measure(l, scale) <= room, $"\"{l}\" is wider than the description column"));
        }
    }
}
