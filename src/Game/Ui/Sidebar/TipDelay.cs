// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// S57 U-13 (QOL-06, follow-up): the delay before a sidebar tooltip shows. The tooltip appears once the mouse has rested on the same thing
/// (told apart by the tooltip's first line) for the chosen time. 0 shows it at once (as always), a negative delay never shows it. The caller
/// supplies the clock in milliseconds, so the rule is testable without a window. Pure.
/// </summary>
public sealed class TipDelay
{
    private string? _key;
    private long _sinceMs;

    /// <summary>True when the tooltip whose first line is <paramref name="key"/> (null = no tooltip) may show at <paramref name="nowMs"/>.</summary>
    public bool Visible(string? key, long nowMs, int delayMs)
    {
        if (key is null)
        {
            _key = null;
            return false;
        }

        if (key != _key)
        {
            _key = key;
            _sinceMs = nowMs;
        }

        if (delayMs < 0) return false;
        return delayMs == 0 || nowMs - _sinceMs >= delayMs;
    }
}
