// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Controls;

/// <summary>S56 U-13: which way a mouse-wheel turn zooms. Wheel up zooms in, or out when "Reverse wheel zoom" is on. Pure.</summary>
public static class WheelZoom
{
    /// <summary>+1 zoom in, -1 zoom out, 0 for no wheel movement.</summary>
    public static int Steps(int wheelDelta, bool reverse)
    {
        if (wheelDelta == 0) return 0;
        int step = wheelDelta > 0 ? 1 : -1;
        return reverse ? -step : step;
    }
}
