// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;

namespace Rts.Game.Input;

/// <summary>
/// S56 U-13 (modern X7): sticky Shift for one-handed play. Tap Shift on its own (press and let go with nothing else in between) and it stays
/// on until the next click is finished or the next key is pressed; tap it again while it is on to switch it off. Shift held as a chord works
/// as always. Pure state machine; <see cref="Apply"/> adapts it to the keyboard state.
/// </summary>
public sealed class StickyShift
{
    private bool _shiftWasDown;
    private bool _usedWhileDown;

    /// <summary>True while a tapped Shift is waiting to be used.</summary>
    public bool Latched { get; private set; }

    /// <summary>Feeds one frame. Returns whether Shift counts as held this frame.</summary>
    /// <param name="shiftDown">A physical Shift key is down.</param>
    /// <param name="activity">A key (other than a modifier) went down, or a mouse button went up, this frame.</param>
    public bool Update(bool shiftDown, bool activity)
    {
        if (shiftDown && !_shiftWasDown) _usedWhileDown = false;
        if (shiftDown && activity) _usedWhileDown = true;
        if (!shiftDown && _shiftWasDown && !_usedWhileDown) Latched = !Latched;   // a bare tap: latch or unlatch
        bool effective = shiftDown || Latched;
        if (Latched && activity && !shiftDown && !(_shiftWasDown && !_usedWhileDown)) Latched = false;   // used: it ends after this frame
        _shiftWasDown = shiftDown;
        return effective;
    }

    /// <summary>Clears the state (the setting was switched off).</summary>
    public void Reset()
    {
        Latched = false;
        _shiftWasDown = false;
        _usedWhileDown = false;
    }

    /// <summary>The keyboard state to hand the game this frame: the real one, with Left Shift added while sticky Shift is on.</summary>
    public KeyboardState Apply(KeyboardState keys, KeyboardState previous, Microsoft.Xna.Framework.Input.MouseState mouse, Microsoft.Xna.Framework.Input.MouseState previousMouse)
    {
        bool shiftDown = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        bool activity = Activity(keys, previous, mouse, previousMouse);

        bool effective = Update(shiftDown, activity);
        if (!effective || shiftDown) return keys;
        var down = new List<Keys>(keys.GetPressedKeys()) { Keys.LeftShift };
        return new KeyboardState(down.ToArray());
    }

    /// <summary>S57: a key (other than a modifier) went down, or the left or right mouse button went up, this frame.</summary>
    internal static bool Activity(KeyboardState keys, KeyboardState previous, Microsoft.Xna.Framework.Input.MouseState mouse, Microsoft.Xna.Framework.Input.MouseState previousMouse)
    {
        if (MouseWentUp(mouse, previousMouse)) return true;
        foreach (Keys k in keys.GetPressedKeys())
            if (!previous.IsKeyDown(k) && !IsModifier(k)) return true;
        return false;
    }

    private static bool IsModifier(Keys k) =>
        k is Keys.LeftShift or Keys.RightShift or Keys.LeftControl or Keys.RightControl or Keys.LeftAlt or Keys.RightAlt;

    private static bool MouseWentUp(Microsoft.Xna.Framework.Input.MouseState m, Microsoft.Xna.Framework.Input.MouseState p) =>
        (p.LeftButton == ButtonState.Pressed && m.LeftButton == ButtonState.Released)
        || (p.RightButton == ButtonState.Pressed && m.RightButton == ButtonState.Released);
}
