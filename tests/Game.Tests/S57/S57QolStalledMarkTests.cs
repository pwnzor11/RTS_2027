// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Sidebar;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (modern P7): a red marker on the tab whose production is stalled.</summary>
public sealed class S57QolStalledMarkTests
{
    private static PlayerHud Hud(params QueueView[] queues) =>
        new(0, 0, 5000, 100, 50, queues, Array.Empty<(ProductionCategory, int)>(), false);

    private static QueueView Q(ProductionCategory c, params QueueItemView[] items) => new(c, items, -1);

    [Fact]
    public void A_stalled_head_marks_its_tab_unless_you_are_on_it()
    {
        PlayerHud hud = Hud(Q(ProductionCategory.Vehicle, new QueueItemView(1, 200, true)), Q(ProductionCategory.Infantry, new QueueItemView(2, 100, false)));
        Assert.Equal(new[] { SidebarTab.Vehicles }, TabMarks.Stalled(hud, SidebarTab.Structures));
        Assert.Empty(TabMarks.Stalled(hud, SidebarTab.Vehicles));
    }

    [Fact]
    public void Only_the_head_of_a_queue_counts_and_empty_queues_do_not()
    {
        PlayerHud behind = Hud(Q(ProductionCategory.Vehicle, new QueueItemView(1, 200, false), new QueueItemView(1, 0, true)));
        Assert.Empty(TabMarks.Stalled(behind, SidebarTab.Structures));
        Assert.Empty(TabMarks.Stalled(Hud(Q(ProductionCategory.Vehicle)), SidebarTab.Structures));
    }

    [Fact]
    public void Two_stalled_queues_mark_two_tabs_and_the_setting_defaults_on()
    {
        PlayerHud hud = Hud(Q(ProductionCategory.Vehicle, new QueueItemView(1, 0, true)), Q(ProductionCategory.Infantry, new QueueItemView(2, 0, true)));
        Assert.Equal(2, TabMarks.Stalled(hud, SidebarTab.Structures).Count);
        Assert.True(Settings.Default.StalledMarkers);
        Assert.False(Settings.Parse((Settings.Default with { StalledMarkers = false }).ToToml()).StalledMarkers);
    }
}
