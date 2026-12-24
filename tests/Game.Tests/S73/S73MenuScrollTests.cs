// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rts.Game.Screens;
using Rts.Game.Ui;
using Xunit;

namespace Rts.Game.Tests.S73;

// S73 PT-112b: Settings is one long list that scrolls at the text size the other menus use.
public sealed class S73MenuScrollTests
{
    private static MenuItem[] Rows(int count) => Enumerable.Range(0, count).Select(i => new MenuItem(() => "Row " + i)).ToArray();

    private static MenuPanel Panel(int count, bool scrolls) => new("Settings", Rows(count)) { Scrolls = scrolls };

    [Fact]
    public void The_window_rules_keep_the_page_inside_the_list_and_bring_a_row_into_view()
    {
        Assert.Equal(0, MenuWindow.Clamp(-3, 40, 10));
        Assert.Equal(30, MenuWindow.Clamp(99, 40, 10));
        Assert.Equal(0, MenuWindow.Clamp(5, 4, 10));   // a list shorter than the page never scrolls

        Assert.Equal(5, MenuWindow.ShowRow(10, 5, 10));    // above the page: the row becomes the top row
        Assert.Equal(12, MenuWindow.ShowRow(10, 21, 10));  // below the page: the row becomes the bottom row
        Assert.Equal(10, MenuWindow.ShowRow(10, 15, 10));  // already on the page: no change
    }

    [Fact]
    public void A_hit_test_after_scrolling_finds_the_row_drawn_there()
    {
        const int pitch = 20;
        Assert.Equal(7, MenuWindow.RowAt(7, 5, 40, 0, pitch));
        Assert.Equal(11, MenuWindow.RowAt(7, 5, 40, 4 * pitch + 3, pitch));
        Assert.Equal(-1, MenuWindow.RowAt(7, 5, 40, 5 * pitch, pitch));   // below the page
        Assert.Equal(39, MenuWindow.RowAt(38, 5, 40, pitch, pitch));
        Assert.Equal(-1, MenuWindow.RowAt(38, 5, 40, 2 * pitch, pitch));   // past the last row
    }

    [Fact]
    public void A_scrolled_list_draws_and_hits_only_the_rows_on_its_page()
    {
        var viewport = new Viewport(0, 0, 1280, 720);
        UiUnit scale = UiUnit.FromScale(UiScale.Resolve(1280, 720, 100).Scale);
        MenuPanel panel = Panel(40, scrolls: true);
        panel.Scroll = 10;
        panel.Relayout(viewport, scale);

        Assert.True(panel.Windowed);
        Assert.Equal(10, panel.FirstRow);
        int visible = panel.VisibleRows;
        Assert.True(visible >= MenuPanel.MinPageRows);

        Rectangle top = panel.RowRect(10);
        Rectangle second = panel.RowRect(11);
        Assert.Equal(Rectangle.Empty, panel.RowRect(9));       // scrolled off: not drawn, not clickable
        Assert.Equal(Rectangle.Empty, panel.RowRect(10 + visible));
        Assert.True(panel.PanelRect.Height <= viewport.Height - 8);

        int pitch = second.Y - top.Y;
        for (int k = 0; k < visible; k++)
        {
            Rectangle r = panel.RowRect(10 + k);
            Point centre = r.Center;
            Assert.Equal(10 + k, MenuWindow.RowAt(panel.FirstRow, visible, 40, centre.Y - top.Y, pitch));
        }
    }

    [Theory]
    [InlineData(1280, 720, 100)]
    [InlineData(1280, 720, 200)]
    [InlineData(1920, 1080, 100)]
    [InlineData(1920, 1080, 200)]
    public void Settings_keeps_the_text_size_the_other_menus_use(int width, int height, int percent)
    {
        var viewport = new Viewport(0, 0, width, height);
        UiUnit requested = UiUnit.FromScale(UiScale.Resolve(width, height, percent).Scale);

        MenuPanel settings = Panel(35, scrolls: true);
        settings.Relayout(viewport, requested);
        MenuPanel menu = Panel(3, scrolls: false);
        menu.Relayout(viewport, requested);

        Assert.Equal(requested.Value, settings.LayoutScale.Value);   // not shrunk to fit
        Assert.Equal(menu.LayoutScale.Value, settings.LayoutScale.Value);
        Assert.True(settings.Windowed);
        Assert.True(settings.PanelRect.Height <= height - 8);
        Assert.True(settings.PanelRect.Width <= width - 8);
    }

    [Fact]
    public void A_list_that_fits_is_not_windowed_and_a_menu_that_does_not_scroll_keeps_its_old_shrink()
    {
        var viewport = new Viewport(0, 0, 1280, 720);
        UiUnit requested = UiUnit.FromScale(UiScale.Resolve(1280, 720, 100).Scale);

        MenuPanel small = Panel(5, scrolls: true);
        small.Relayout(viewport, requested);
        Assert.False(small.Windowed);
        Assert.Equal(5, small.VisibleRows);

        MenuPanel plain = Panel(35, scrolls: false);
        plain.Relayout(viewport, requested);
        Assert.False(plain.Windowed);
        Assert.True(plain.LayoutScale.Value < requested.Value);   // the unchanged shrink-to-fit for other menus
        Assert.Equal(35, plain.VisibleRows);
    }
}
