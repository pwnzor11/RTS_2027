// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Controls;

/// <summary>
/// S58 U-13 (cnc#41, feel): the edge scroll waits until the mouse has rested at the window edge for the chosen time, so a quick swipe past
/// the edge to the sidebar or the window frame does not move the view. 0 scrolls at once (as always). Leaving the edge starts the wait over.
/// The caller supplies the clock in milliseconds, so the rule is testable. Pure.
/// </summary>
public sealed class EdgeDwell
{
    private long _sinceMs = -1;

    /// <summary>The edge direction to scroll with: <paramref name="edge"/> once it has been non-zero for <paramref name="delayMs"/>, else zero.</summary>
    /// <param name="edge">The direction <see cref="CameraScroll.EdgeDirection"/> gave this frame.</param>
    /// <param name="nowMs">The clock in milliseconds.</param>
    /// <param name="delayMs">The wait in milliseconds; 0 or less scrolls at once.</param>
    public Vector2 Gate(Vector2 edge, long nowMs, int delayMs)
    {
        if (edge == Vector2.Zero)
        {
            _sinceMs = -1;
            return Vector2.Zero;
        }

        if (_sinceMs < 0) _sinceMs = nowMs;
        return delayMs <= 0 || nowMs - _sinceMs >= delayMs ? edge : Vector2.Zero;
    }
}
