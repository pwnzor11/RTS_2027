// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Game.Ui;

/// <summary>
/// S57 U-13 (modern F3, the advisor line): a nudge when you sit on a pile of unspent credits. Once the credits have stayed at or above the chosen
/// level for <see cref="HoldTicks"/> (one minute of play) it fires; while they stay above it fires again every <see cref="RepeatTicks"/>.
/// Dropping below the level starts the count over. All timing is sim ticks, so a pause stops the clock. Pure.
/// </summary>
public sealed class BankReminder
{
    /// <summary>Ticks the credits must stay above the level before the first reminder (60 s).</summary>
    public const int HoldTicks = 60 * SimConstants.TicksPerSecond;

    /// <summary>Ticks between reminders while the credits stay above the level (120 s).</summary>
    public const int RepeatTicks = 120 * SimConstants.TicksPerSecond;

    private int _since = -1;
    private int _lastTick = -1;
    private int _nextAt;

    /// <summary>Feeds one frame; true when a reminder is due now. <paramref name="level"/> 0 (or less) is off.</summary>
    /// <param name="credits">Cash plus stored credits.</param>
    /// <param name="tick">The sim tick.</param>
    /// <param name="level">The chosen level in credits.</param>
    public bool Update(int credits, int tick, int level)
    {
        if (tick < _lastTick) _since = -1;   // a restart or a load
        _lastTick = tick;
        if (level <= 0 || credits < level)
        {
            _since = -1;
            return false;
        }

        if (_since < 0)
        {
            _since = tick;
            _nextAt = tick + HoldTicks;
            return false;
        }

        if (tick < _nextAt) return false;
        _nextAt = tick + RepeatTicks;
        return true;
    }
}
