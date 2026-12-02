// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Controls;

/// <summary>
/// S56 U-13 (modern C2 follow-up): "go back" after a camera jump. Every jump (Home, an alert, a group, an idle key) stores the view it left; the
/// back key returns to the latest one, and again to the one before. Pure. Small moves are not stored, and the list keeps the last
/// <see cref="Capacity"/> places.
/// </summary>
public sealed class CameraBack
{
    /// <summary>Most places kept.</summary>
    public const int Capacity = 8;

    /// <summary>A jump shorter than this many world pixels is not worth going back from.</summary>
    public const float MinJumpPx = 128f;

    private readonly List<Vector2> _places = new();

    /// <summary>How many places are stored.</summary>
    public int Count => _places.Count;

    /// <summary>Notes a jump from <paramref name="from"/> to <paramref name="to"/> (both view top-left positions).</summary>
    public void Jumped(Vector2 from, Vector2 to)
    {
        if (Vector2.Distance(from, to) < MinJumpPx) return;
        _places.Add(from);
        if (_places.Count > Capacity) _places.RemoveAt(0);
    }

    /// <summary>The place to go back to (removing it), or null when there is none.</summary>
    public Vector2? Back()
    {
        if (_places.Count == 0) return null;
        Vector2 last = _places[^1];
        _places.RemoveAt(_places.Count - 1);
        return last;
    }

    /// <summary>Forgets everything.</summary>
    public void Clear() => _places.Clear();
}
