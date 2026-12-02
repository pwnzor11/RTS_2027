// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (modern X7, follow-up): sticky Ctrl.</summary>
public sealed class S57QolStickyCtrlTests
{
    [Fact]
    public void A_bare_tap_latches_ctrl_until_the_next_click_ends()
    {
        var s = new StickyCtrl();
        Assert.True(s.Update(true, false));
        Assert.True(s.Update(false, false));
        Assert.True(s.Latched);
        Assert.True(s.Update(false, true));
        Assert.False(s.Latched);
        Assert.False(s.Update(false, false));
    }

    [Fact]
    public void Ctrl_held_as_a_chord_does_not_latch_and_a_second_tap_switches_it_off()
    {
        var s = new StickyCtrl();
        s.Update(true, false);
        s.Update(true, true);
        Assert.False(s.Update(false, false));
        s.Update(true, false); s.Update(false, false);
        Assert.True(s.Latched);
        s.Update(true, false);
        Assert.False(s.Update(false, false));
    }

    [Fact]
    public void Apply_adds_Left_Ctrl_while_latched_keeps_a_sticky_Shift_and_is_off_by_default()
    {
        Assert.False(Settings.Default.StickyCtrl);
        Assert.False(Settings.Parse(Settings.Default.ToToml()).StickyCtrl);
        Assert.True(Settings.Parse((Settings.Default with { StickyCtrl = true }).ToToml()).StickyCtrl);
        var s = new StickyCtrl();
        var none = new KeyboardState();
        var ctrl = new KeyboardState(Keys.LeftControl);
        var mouse = new MouseState();
        s.Apply(ctrl, none, mouse, mouse);
        KeyboardState seen = s.Apply(none, ctrl, mouse, mouse);   // released: latched
        Assert.True(seen.IsKeyDown(Keys.LeftControl));
        var withShift = new KeyboardState(Keys.LeftShift);
        KeyboardState both = s.Apply(new KeyboardState(Keys.A), none, mouse, mouse, withShift);   // the key press uses it; Shift from `into` stays
        Assert.True(both.IsKeyDown(Keys.LeftControl));
        Assert.True(both.IsKeyDown(Keys.LeftShift));
        Assert.False(s.Latched);
    }
}
