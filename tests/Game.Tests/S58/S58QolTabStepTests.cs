// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: next and previous sidebar tab (Alt + ] and Alt + [).</summary>
public sealed class S58QolTabStepTests
{
    [Fact]
    public void The_tabs_step_in_order_and_wrap_round()
    {
        Assert.Equal(SidebarTab.Defences, TabStep.Move(SidebarTab.Structures, false, 1));
        Assert.Equal(SidebarTab.Structures, TabStep.Move(SidebarTab.Upgrades, false, 1));
        Assert.Equal(SidebarTab.Upgrades, TabStep.Move(SidebarTab.Structures, false, -1));
        Assert.Equal(SidebarTab.Vehicles, TabStep.Move(SidebarTab.Infantry, false, 1));
    }

    [Fact]
    public void The_aircraft_tab_is_only_in_the_round_while_you_can_build_aircraft()
    {
        Assert.Equal(SidebarTab.Aircraft, TabStep.Move(SidebarTab.Upgrades, true, 1));
        Assert.Equal(SidebarTab.Structures, TabStep.Move(SidebarTab.Aircraft, true, 1));
        Assert.Equal(SidebarTab.Aircraft, TabStep.Move(SidebarTab.Structures, true, -1));
        Assert.Equal(SidebarTab.Structures, TabStep.Move(SidebarTab.Aircraft, false, 1));   // a stale Aircraft tab folds back into the five
    }

    [Fact]
    public void The_keys_are_Alt_close_and_open_bracket_and_free()
    {
        Assert.Equal(new KeyChord(Keys.OemCloseBrackets, true), KeyBindings.Default.GetChord(GameAction.TabNext));
        Assert.Equal(new KeyChord(Keys.OemOpenBrackets, true), KeyBindings.Default.GetChord(GameAction.TabPrevious));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.TabNext);
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.TabPrevious);
    }
}
