// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Controls;

/// <summary>
/// S58 U-13: the order-lines key (Alt + O) flips Settings > Order lines (the thin lines from the selected units to their targets) without a
/// trip to the settings pages. Pure.
/// </summary>
public static class OrderLineToggle
{
    /// <summary>The settings with the order lines flipped.</summary>
    public static Settings Flip(Settings settings) => settings with { ShowOrderLines = !settings.ShowOrderLines };
}
