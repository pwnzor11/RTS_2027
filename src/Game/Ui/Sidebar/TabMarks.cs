// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// S56 U-13 (cnc#33, the classic READY flash): which sidebar tabs get a marker because a finished structure or defence waits to be placed
/// there. The tab you are looking at gets none. Pure; reads only the player's HUD view.
/// </summary>
public static class TabMarks
{
    /// <summary>The tabs other than <paramref name="active"/> whose queue holds a finished structure waiting for a place.</summary>
    public static IReadOnlyList<SidebarTab> Ready(PlayerHud hud, SidebarTab active)
    {
        var tabs = new List<SidebarTab>();
        foreach (QueueView q in hud.Queues)
        {
            if (q.ReadyTypeIndex < 0 || SidebarTabs.TabOf(q.Category) is not { } tab || tab == active || tabs.Contains(tab)) continue;
            tabs.Add(tab);
        }

        return tabs;
    }

    /// <summary>
    /// S57 U-13 (modern P7): the tabs other than <paramref name="active"/> whose queue has a stalled item at its head (no money or no power
    /// to go on). Reads only the player's HUD view.
    /// </summary>
    public static IReadOnlyList<SidebarTab> Stalled(PlayerHud hud, SidebarTab active)
    {
        var tabs = new List<SidebarTab>();
        foreach (QueueView q in hud.Queues)
        {
            if (q.Items.Count == 0 || !q.Items[0].Stalled || SidebarTabs.TabOf(q.Category) is not { } tab || tab == active || tabs.Contains(tab)) continue;
            tabs.Add(tab);
        }

        return tabs;
    }

    /// <summary>True while the marker is lit: it blinks about twice a second (20 ticks a second).</summary>
    public static bool Lit(int tick) => (tick / 5 % 2) == 0;
}
