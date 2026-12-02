// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Controls;

/// <summary>S56 U-13 (modern C3): smooth camera jumps. Each frame the view covers most of the way to its target, so a jump glides instead of snapping. Pure.</summary>
public static class CameraGlide
{
    /// <summary>Fraction of the remaining distance covered per second (as a rate: higher is quicker).</summary>
    public const float Rate = 14f;

    /// <summary>Within this many world pixels the glide ends and the view lands on the target.</summary>
    public const float SnapPx = 1f;

    /// <summary>The glide rate for a speed setting in percent of normal (Settings > Play options > Camera glide speed): 100 gives <see cref="Rate"/>.</summary>
    public static float RateFor(int percent) => Rate * PlayChoices.SnapGlideSpeed(percent) / 100f;

    /// <summary>The next view position, and whether it has arrived.</summary>
    public static Vector2 Step(Vector2 from, Vector2 target, float seconds, out bool arrived) => Step(from, target, seconds, Rate, out arrived);

    /// <summary>The next view position at a given <paramref name="rate"/> (see <see cref="Rate"/>), and whether it has arrived.</summary>
    public static Vector2 Step(Vector2 from, Vector2 target, float seconds, float rate, out bool arrived)
    {
        Vector2 gap = target - from;
        if (gap.Length() <= SnapPx || seconds <= 0f && gap == Vector2.Zero)
        {
            arrived = true;
            return target;
        }

        float k = 1f - MathF.Exp(-rate * Math.Max(0f, seconds));
        Vector2 next = from + gap * k;
        arrived = (target - next).Length() <= SnapPx;
        return arrived ? target : next;
    }
}
