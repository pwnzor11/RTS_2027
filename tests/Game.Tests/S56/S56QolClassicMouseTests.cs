// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#43): the classic mouse scheme rules.</summary>
public sealed class S56QolClassicMouseTests
{
    [Fact]
    public void It_is_off_by_default_and_round_trips()
    {
        Assert.False(Settings.Default.ClassicMouse);
        Assert.True(Settings.Parse((Settings.Default with { ClassicMouse = true }).ToToml()).ClassicMouse);
        Assert.False(ClassicMouse.LeftClickOrders(false, true, false, false, false));
        Assert.False(ClassicMouse.RightDeselects(false, true, false, false));
    }

    [Theory]
    [InlineData(true, false, false, false, true)]    // ground or enemy with units selected: order
    [InlineData(false, false, false, false, false)]  // nothing selected: a click selects as before
    [InlineData(true, true, false, false, false)]    // own unit: select it
    [InlineData(true, false, true, false, false)]    // own building: select it
    [InlineData(true, false, false, true, false)]    // Ctrl or Shift keep their meaning
    public void A_left_click_orders_only_on_ground_or_enemy_with_units_selected(bool units, bool ownUnit, bool ownBuilding, bool modifier, bool expected) =>
        Assert.Equal(expected, ClassicMouse.LeftClickOrders(true, units, ownUnit, ownBuilding, modifier));

    [Fact]
    public void A_right_click_deselects_unless_an_order_is_armed_or_a_building_is_selected()
    {
        Assert.True(ClassicMouse.RightDeselects(true, true, false, false));
        Assert.False(ClassicMouse.RightDeselects(true, true, true, false));
        Assert.False(ClassicMouse.RightDeselects(true, true, false, true));
        Assert.False(ClassicMouse.RightDeselects(true, false, false, false));
    }
}
