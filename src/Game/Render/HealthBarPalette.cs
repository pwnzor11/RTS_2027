// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Render;

/// <summary>
/// S66 U-13: the colours of a health bar. The standard ramp is green above half health, yellow above a quarter, red below. The
/// colour-blind ramp (Settings > Play options > Health bar colours) is blue, yellow and dark, and the bar gets a dark notch at the 50 and
/// 25 percent marks, so the level reads from the pattern as well as from the colour. Pure: no drawing here.
/// </summary>
public static class HealthBarPalette
{
    /// <summary>The fraction of health at which the colour-blind bar gets its notches (the two marks are halfway and a quarter).</summary>
    public static readonly float[] NotchFractions = { 0.5f, 0.25f };

    /// <summary>The colour of the notch drawn over a colour-blind bar.</summary>
    public static readonly Color Notch = new(0x10, 0x10, 0x14);

    private static readonly Color StandardGreen = new(0x3C, 0xC8, 0x50);
    private static readonly Color StandardYellow = new(0xE8, 0xC0, 0x30);
    private static readonly Color StandardRed = new(0xD0, 0x30, 0x30);
    private static readonly Color BlindBlue = new(0x3B, 0x7D, 0xD8);
    private static readonly Color BlindYellow = new(0xF2, 0xD0, 0x3A);
    private static readonly Color BlindDark = new(0x6A, 0x6A, 0x74);

    /// <summary>The fill colour of a bar at <paramref name="fraction"/> (0..1 of health) for the chosen ramp.</summary>
    public static Color FillFor(bool colourBlind, float fraction)
    {
        if (colourBlind) return fraction > 0.5f ? BlindBlue : fraction > 0.25f ? BlindYellow : BlindDark;
        return fraction > 0.5f ? StandardGreen : fraction > 0.25f ? StandardYellow : StandardRed;
    }

    /// <summary>The x offset (in pixels from the bar's left edge) of each notch on a bar this wide. Empty for the standard ramp.</summary>
    public static int[] NotchOffsets(bool colourBlind, int width)
    {
        if (!colourBlind || width <= 0) return Array.Empty<int>();
        var offsets = new int[NotchFractions.Length];
        for (int i = 0; i < NotchFractions.Length; i++) offsets[i] = (int)MathF.Round(width * NotchFractions[i]);
        return offsets;
    }
}
