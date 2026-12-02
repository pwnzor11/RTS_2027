// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Sidebar;

/// <summary>S57 U-13 (cnc#19): what the sell-mode and repair-mode keys do. The key works like the button: it switches its mode on, or off when it is already on. Pure.</summary>
public static class ModeKeys
{
    /// <summary>The mode after the key for <paramref name="wanted"/> (Sell or Repair) is pressed in <paramref name="current"/>.</summary>
    public static SidebarMode Toggle(SidebarMode current, SidebarMode wanted) => current == wanted ? SidebarMode.None : wanted;
}
