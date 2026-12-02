// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;

namespace Rts.Game.Input;

/// <summary>
/// S57 U-13 (modern X7, follow-up): sticky Ctrl for one-handed play, the twin of <see cref="StickyShift"/>. Tap Ctrl on its own and it stays on
/// until the next click is finished or the next key is pressed; tap it again while it is on to switch it off. Ctrl held as a chord works as
/// always. It uses the same state machine as sticky Shift.
/// </summary>
public sealed class StickyCtrl
{
    private readonly StickyShift _machine = new();

    /// <summary>True while a tapped Ctrl is waiting to be used.</summary>
    public bool Latched => _machine.Latched;

    /// <summary>Feeds one frame (see <see cref="StickyShift.Update"/>). Returns whether Ctrl counts as held this frame.</summary>
    public bool Update(bool ctrlDown, bool activity) => _machine.Update(ctrlDown, activity);

    /// <summary>Clears the state (the setting was switched off).</summary>
    public void Reset() => _machine.Reset();

    /// <summary>
    /// The keyboard state to hand the game this frame: <paramref name="into"/> (the real one when null), with Left Ctrl added while sticky Ctrl is on.
    /// <paramref name="keys"/> and <paramref name="previous"/> are the physical states.
    /// </summary>
    public KeyboardState Apply(KeyboardState keys, KeyboardState previous, MouseState mouse, MouseState previousMouse, KeyboardState? into = null)
    {
        bool ctrlDown = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
        bool effective = Update(ctrlDown, StickyShift.Activity(keys, previous, mouse, previousMouse));
        KeyboardState result = into ?? keys;
        if (!effective || ctrlDown) return result;
        var down = new List<Keys>(result.GetPressedKeys()) { Keys.LeftControl };
        return new KeyboardState(down.ToArray());
    }
}
