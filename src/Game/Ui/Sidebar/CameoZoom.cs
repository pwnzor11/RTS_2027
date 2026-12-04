// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// S59 U-13: the Big sidebar cameos setting. A cameo must be at least this wide (in layout units, before the UI scale) to fit a column; the
/// layout then fits fewer columns, so each cameo is bigger. Off, the width is the one the sidebar has always used. Pure.
/// </summary>
public static class CameoZoom
{
    /// <summary>The narrowest cameo the sidebar has always drawn (the default).</summary>
    public const int NormalMinWidthUnits = 56;

    /// <summary>The narrowest cameo with Big sidebar cameos on.</summary>
    public const int BigMinWidthUnits = 76;

    /// <summary>The minimum cameo width for a setting value.</summary>
    public static int MinWidthUnits(bool big) => big ? BigMinWidthUnits : NormalMinWidthUnits;
}
