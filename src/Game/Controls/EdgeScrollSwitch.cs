// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Controls;

/// <summary>
/// S58 U-13: the edge-scroll key (Alt + E) switches the mouse-at-the-edge scrolling off or on for the rest of the match, on top of
/// the saved Edge scroll setting (which it never changes). Handy in a window, where the mouse often brushes the edge. Pure.
/// </summary>
public sealed class EdgeScrollSwitch
{
    /// <summary>True while the key has switched edge scrolling off.</summary>
    public bool Off { get; private set; }

    /// <summary>The key was pressed: flips the switch and returns whether edge scrolling is now allowed by it.</summary>
    public bool Toggle()
    {
        Off = !Off;
        return !Off;
    }

    /// <summary>Whether edge scrolling is on: the saved setting and the switch both allow it.</summary>
    public bool Allows(bool setting) => setting && !Off;
}
