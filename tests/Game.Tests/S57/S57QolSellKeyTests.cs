// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#19): the sell-mode key.</summary>
public sealed class S57QolSellKeyTests
{
    [Fact]
    public void The_key_switches_sell_mode_on_and_a_second_press_switches_it_off()
    {
        Assert.Equal(SidebarMode.Sell, ModeKeys.Toggle(SidebarMode.None, SidebarMode.Sell));
        Assert.Equal(SidebarMode.None, ModeKeys.Toggle(SidebarMode.Sell, SidebarMode.Sell));
        Assert.Equal(SidebarMode.Sell, ModeKeys.Toggle(SidebarMode.Placement, SidebarMode.Sell));
    }

    [Fact]
    public void The_key_is_Alt_S_and_free()
    {
        Assert.Equal(new KeyChord(Keys.S, true), KeyBindings.Default.GetChord(GameAction.SellMode));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.SellMode);
    }
}
