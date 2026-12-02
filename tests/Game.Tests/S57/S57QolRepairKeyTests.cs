// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#19): the repair-mode key.</summary>
public sealed class S57QolRepairKeyTests
{
    [Fact]
    public void The_key_switches_repair_mode_on_and_a_second_press_switches_it_off()
    {
        Assert.Equal(SidebarMode.Repair, ModeKeys.Toggle(SidebarMode.None, SidebarMode.Repair));
        Assert.Equal(SidebarMode.None, ModeKeys.Toggle(SidebarMode.Repair, SidebarMode.Repair));
    }

    [Fact]
    public void The_sell_key_changes_over_from_repair_mode()
    {
        Assert.Equal(SidebarMode.Repair, ModeKeys.Toggle(SidebarMode.Sell, SidebarMode.Repair));
        Assert.Equal(SidebarMode.Sell, ModeKeys.Toggle(SidebarMode.Repair, SidebarMode.Sell));
    }

    [Fact]
    public void The_key_is_Alt_R_and_free()
    {
        Assert.Equal(new KeyChord(Keys.R, true), KeyBindings.Default.GetChord(GameAction.RepairMode));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.RepairMode);
    }
}
