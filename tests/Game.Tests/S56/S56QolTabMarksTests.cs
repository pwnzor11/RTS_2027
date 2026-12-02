// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Sidebar;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#33): a marker on the tab where a finished structure waits.</summary>
public sealed class S56QolTabMarksTests
{
    private static PlayerHud Hud(params QueueView[] queues) =>
        new(0, 0, 5000, 100, 50, queues, Array.Empty<(ProductionCategory, int)>(), false);

    private static QueueView Q(ProductionCategory c, int ready) => new(c, Array.Empty<QueueItemView>(), ready);

    [Fact]
    public void A_waiting_structure_marks_its_tab_unless_you_are_on_it()
    {
        PlayerHud hud = Hud(Q(ProductionCategory.Structure, 3), Q(ProductionCategory.Defence, -1), Q(ProductionCategory.Vehicle, -1));
        Assert.Equal(new[] { SidebarTab.Structures }, TabMarks.Ready(hud, SidebarTab.Vehicles));
        Assert.Empty(TabMarks.Ready(hud, SidebarTab.Structures));
    }

    [Fact]
    public void Two_waiting_items_mark_two_tabs()
    {
        PlayerHud hud = Hud(Q(ProductionCategory.Structure, 0), Q(ProductionCategory.Defence, 2));
        Assert.Equal(2, TabMarks.Ready(hud, SidebarTab.Infantry).Count);
    }

    [Fact]
    public void The_marker_blinks_and_the_setting_defaults_on()
    {
        Assert.NotEqual(TabMarks.Lit(0), TabMarks.Lit(5));
        Assert.True(Settings.Default.ReadyMarkers);
        Assert.False(Settings.Parse((Settings.Default with { ReadyMarkers = false }).ToToml()).ReadyMarkers);
    }
}
