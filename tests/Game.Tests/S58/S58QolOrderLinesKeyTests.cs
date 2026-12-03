// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: Alt + O shows or hides the order lines.</summary>
public sealed class S58QolOrderLinesKeyTests
{
    [Fact]
    public void Flipping_changes_only_the_order_lines_setting()
    {
        Settings on = Settings.Default;
        Assert.True(on.ShowOrderLines);
        Settings off = OrderLineToggle.Flip(on);
        Assert.False(off.ShowOrderLines);
        Assert.Equal(on with { ShowOrderLines = false }, off);
        Assert.True(OrderLineToggle.Flip(off).ShowOrderLines);
    }

    [Fact]
    public void The_key_is_Alt_O_and_free()
    {
        Assert.Equal(new KeyChord(Keys.O, true), KeyBindings.Default.GetChord(GameAction.OrderLinesToggle));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.OrderLinesToggle);
    }
}
