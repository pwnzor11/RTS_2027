// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// S58 U-13: the next-tab and previous-tab keys (Alt + ] and Alt + [) step the sidebar through its tabs, left to right and wrapping round. The
/// Aircraft tab is only in the round while you can build aircraft. Pure.
/// </summary>
public static class TabStep
{
    /// <summary>The tab <paramref name="direction"/> places on from <paramref name="tab"/> (+1 next, -1 previous).</summary>
    public static SidebarTab Move(SidebarTab tab, bool hasAircraft, int direction)
    {
        int n = SidebarTabs.CountFor(hasAircraft);
        int at = Math.Min((int)tab, n - 1);
        return (SidebarTab)(((at + direction) % n + n) % n);
    }
}
