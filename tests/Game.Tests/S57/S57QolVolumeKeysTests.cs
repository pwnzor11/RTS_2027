// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Menu;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#35 follow-up): the master volume keys.</summary>
public sealed class S57QolVolumeKeysTests
{
    [Theory]
    [InlineData(100, 1, 100)]
    [InlineData(100, -1, 90)]
    [InlineData(90, -1, 80)]
    [InlineData(95, 1, 100)]
    [InlineData(95, -1, 90)]
    [InlineData(5, -1, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 1, 10)]
    [InlineData(70, 1, 80)]
    public void One_press_moves_the_master_volume_by_ten_and_stays_in_range(int from, int direction, int expected) =>
        Assert.Equal(expected, AudioSettings.StepMaster(from, direction));

    [Fact]
    public void Out_of_range_values_are_pulled_in()
    {
        Assert.Equal(100, AudioSettings.StepMaster(250, 1));
        Assert.Equal(90, AudioSettings.StepMaster(250, -1));
        Assert.Equal(10, AudioSettings.StepMaster(-30, 1));
    }

    [Fact]
    public void The_keys_are_Alt_PageUp_and_Alt_PageDown_and_free()
    {
        Assert.Equal(new KeyChord(Keys.PageUp, true), KeyBindings.Default.GetChord(GameAction.VolumeUp));
        Assert.Equal(new KeyChord(Keys.PageDown, true), KeyBindings.Default.GetChord(GameAction.VolumeDown));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.VolumeUp);
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.VolumeDown);
    }
}
