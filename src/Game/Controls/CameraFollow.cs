// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Controls;

/// <summary>
/// S56 U-13 (modern, BAR-style follow): the camera follows the selected units until you scroll yourself. A key toggles it; any manual
/// scroll (arrow keys, the screen edge, a middle-drag) switches it off. Pure.
/// </summary>
public sealed class CameraFollow
{
    /// <summary>True while the camera follows the selection.</summary>
    public bool Active { get; private set; }

    /// <summary>The key was pressed: switches follow on or off. Returns the new state.</summary>
    public bool Toggle() => Active = !Active;

    /// <summary>
    /// One frame. Returns the point to centre on, or null for none (follow is off, nothing is selected, or the player scrolled, which also
    /// switches follow off).
    /// </summary>
    /// <param name="selectionCentre">The centre of the selected units, or null when no unit is selected.</param>
    /// <param name="manualScroll">The player is scrolling the view by hand.</param>
    public Vector2? Update(Vector2? selectionCentre, bool manualScroll)
    {
        if (!Active) return null;
        if (manualScroll)
        {
            Active = false;
            return null;
        }

        return selectionCentre;
    }
}
