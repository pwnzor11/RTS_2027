// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: Hide the sidebar (the map takes the full width) and its setting, off by default.</summary>
public sealed class S66QolHideSidebarTests
{
    [Fact]
    public void A_hidden_sidebar_gives_the_map_the_whole_window_and_leaves_no_sidebar_part_to_draw_or_click()
    {
        SidebarLayout shown = SidebarLayout.Compute(1280, 720, 1f);
        SidebarLayout hidden = shown.Hidden(1280, 720);
        Assert.Equal(new Rectangle(0, 0, 1280, 720), hidden.MapView);
        Assert.True(shown.MapView.Width < 1280);
        Assert.Equal(Rectangle.Empty, hidden.Panel);
        Assert.Equal(Rectangle.Empty, hidden.Minimap);
        Assert.Equal(Rectangle.Empty, hidden.Grid);
        Assert.Empty(hidden.Tabs);
        Assert.True(hidden.Columns >= 1);
        Assert.Equal(shown.CameoSize, hidden.CameoSize);
    }

    [Fact]
    public void The_hide_sidebar_setting_is_off_by_default_and_survives_a_save_and_load()
    {
        Assert.False(Settings.Default.HideSidebar);
        Assert.True(Settings.Parse((Settings.Default with { HideSidebar = true }).ToToml()).HideSidebar);
        Assert.False(Settings.Parse(Settings.Default.ToToml()).HideSidebar);
    }
}
