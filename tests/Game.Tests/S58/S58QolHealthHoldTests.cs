// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: hold Alt + H to show every health bar.</summary>
public sealed class S58QolHealthHoldTests
{
    [Fact]
    public void The_bars_show_everywhere_with_the_setting_or_while_the_key_is_held()
    {
        Assert.False(HealthBarHold.Always(false, false));
        Assert.True(HealthBarHold.Always(false, true));
        Assert.True(HealthBarHold.Always(true, false));
        Assert.True(HealthBarHold.Always(true, true));
        Assert.True(Rts.Game.Render.HealthBars.ShouldShow(HealthBarHold.Always(false, true), selected: false, damaged: false));
        Assert.False(Rts.Game.Render.HealthBars.ShouldShow(HealthBarHold.Always(false, false), selected: false, damaged: false));
    }

    [Fact]
    public void The_key_is_Alt_H_and_free_and_plain_H_still_toggles_the_decor()
    {
        Assert.Equal(new KeyChord(Keys.H, true), KeyBindings.Default.GetChord(GameAction.HealthBarsHold));
        Assert.Equal(new KeyChord(Keys.H, false), KeyBindings.Default.GetChord(GameAction.DecorToggle));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.HealthBarsHold);
    }
}
