// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: Alt + E switches edge scrolling off or on for the match.</summary>
public sealed class S58QolEdgeKeyTests
{
    [Fact]
    public void The_key_flips_the_switch_and_never_turns_on_what_the_setting_turned_off()
    {
        var sw = new EdgeScrollSwitch();
        Assert.True(sw.Allows(true));
        Assert.False(sw.Allows(false));
        Assert.False(sw.Toggle());
        Assert.True(sw.Off);
        Assert.False(sw.Allows(true));
        Assert.False(sw.Allows(false));
        Assert.True(sw.Toggle());
        Assert.True(sw.Allows(true));
        Assert.False(sw.Allows(false));   // the saved Edge scroll setting still has the last word
    }

    [Fact]
    public void An_edge_scroll_that_is_switched_off_gives_no_direction()
    {
        var window = new Rectangle(0, 0, 1280, 720);
        var sw = new EdgeScrollSwitch();
        Assert.NotEqual(Vector2.Zero, CameraScroll.EdgeDirection(new Point(0, 300), window, sw.Allows(true), true, false));
        sw.Toggle();
        Assert.Equal(Vector2.Zero, CameraScroll.EdgeDirection(new Point(0, 300), window, sw.Allows(true), true, false));
    }

    [Fact]
    public void The_key_is_Alt_E_and_free()
    {
        Assert.Equal(new KeyChord(Keys.E, true), KeyBindings.Default.GetChord(GameAction.EdgeScrollToggle));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.EdgeScrollToggle);
    }
}
