// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Controls;

/// <summary>
/// S56 U-13 (cnc#4): Alt + an arrow key jumps the view to that edge of the map. Pure: it works on the camera's top-left world position and
/// leaves the other axis where it is.
/// </summary>
public static class CameraEdgeJump
{
    /// <summary>
    /// The new top-left world position after a jump. <paramref name="dx"/> and <paramref name="dy"/> are -1, 0 or 1 (one of them is non-zero).
    /// The view stops flush with the map edge; a view larger than the map sits at 0.
    /// </summary>
    /// <param name="topLeft">The camera's top-left world position now.</param>
    /// <param name="dx">-1 = left edge, 1 = right edge, 0 = keep x.</param>
    /// <param name="dy">-1 = top edge, 1 = bottom edge, 0 = keep y.</param>
    /// <param name="mapWidthCells">Map width in cells.</param>
    /// <param name="mapHeightCells">Map height in cells.</param>
    /// <param name="viewWorldSize">Size of the map view in world pixels (view pixels divided by zoom).</param>
    public static Vector2 Jump(Vector2 topLeft, int dx, int dy, int mapWidthCells, int mapHeightCells, Vector2 viewWorldSize)
    {
        float mapW = mapWidthCells * Rts.Game.Render.Camera.CellPx;
        float mapH = mapHeightCells * Rts.Game.Render.Camera.CellPx;
        float x = dx < 0 ? 0f : dx > 0 ? Math.Max(0f, mapW - viewWorldSize.X) : topLeft.X;
        float y = dy < 0 ? 0f : dy > 0 ? Math.Max(0f, mapH - viewWorldSize.Y) : topLeft.Y;
        return new Vector2(x, y);
    }
}
