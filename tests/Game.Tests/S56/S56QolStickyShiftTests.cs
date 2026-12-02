// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (modern X7): sticky Shift.</summary>
public sealed class S56QolStickyShiftTests
{
    [Fact]
    public void A_bare_tap_latches_shift_until_the_next_click_ends()
    {
        var s = new StickyShift();
        Assert.True(s.Update(true, false));    // pressed
        Assert.True(s.Update(false, false));   // released: latched
        Assert.True(s.Latched);
        Assert.True(s.Update(false, false));   // still on while idle
        Assert.True(s.Update(false, true));    // the click finishes: used on this frame
        Assert.False(s.Latched);
        Assert.False(s.Update(false, false));
    }

    [Fact]
    public void Shift_held_as_a_chord_does_not_latch()
    {
        var s = new StickyShift();
        s.Update(true, false);
        s.Update(true, true);                  // another key while Shift is down
        Assert.False(s.Update(false, false));
        Assert.False(s.Latched);
    }

    [Fact]
    public void Tapping_again_switches_it_off()
    {
        var s = new StickyShift();
        s.Update(true, false); s.Update(false, false);
        Assert.True(s.Latched);
        s.Update(true, false);
        Assert.False(s.Update(false, false));
        Assert.False(s.Latched);
    }

    [Fact]
    public void Apply_adds_Left_Shift_to_the_keyboard_while_latched_and_is_off_by_default()
    {
        Assert.False(Settings.Default.StickyShift);
        var s = new StickyShift();
        var none = new KeyboardState();
        var shift = new KeyboardState(Keys.LeftShift);
        var mouse = new MouseState();
        s.Apply(shift, none, mouse, mouse);
        KeyboardState seen = s.Apply(none, shift, mouse, mouse);   // released: latched
        Assert.True(seen.IsKeyDown(Keys.LeftShift));
        Assert.True(s.Apply(new KeyboardState(Keys.A), none, mouse, mouse).IsKeyDown(Keys.LeftShift));   // the key press uses it
        Assert.False(s.Latched);
    }
}
