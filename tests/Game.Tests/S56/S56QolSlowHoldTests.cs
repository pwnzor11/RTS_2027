// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Host;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (modern F4): hold a key for slow motion.</summary>
public sealed class S56QolSlowHoldTests
{
    [Fact]
    public void Holding_drops_to_half_speed_and_releasing_restores_the_speed_from_before()
    {
        var hold = new SlowHold();
        Assert.Equal(150, hold.Update(false, 150));
        Assert.Equal(50, hold.Update(true, 150));
        Assert.True(hold.Active);
        Assert.Equal(50, hold.Update(true, 50));
        Assert.Equal(150, hold.Update(false, 50));
        Assert.False(hold.Active);
        Assert.Equal(100, hold.Update(false, 100));
    }

    [Fact]
    public void The_key_is_Alt_period_and_free_also_in_the_Laptop_preset()
    {
        Assert.Equal(new KeyChord(Keys.OemPeriod, true), KeyBindings.Default.GetChord(GameAction.SlowHold));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.SlowHold);
    }
}
