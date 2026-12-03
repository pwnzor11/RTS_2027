// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Controls;

/// <summary>
/// S58 U-13 (OpenRA-style status bars on demand): while the hold key (Alt + H) is down every unit and building shows its health bar, as with
/// Settings > Health bars: Always. Letting go goes back to the setting. Pure.
/// </summary>
public static class HealthBarHold
{
    /// <summary>True when health bars are drawn on everything: the Always setting, or the hold key held.</summary>
    public static bool Always(bool setting, bool held) => setting || held;
}
