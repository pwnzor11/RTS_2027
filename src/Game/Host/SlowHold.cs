// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Host;

/// <summary>
/// S56 U-13 (modern F4): hold a key for slow motion. While it is held the single-player game speed is 0.5x; on release the speed from before
/// comes back. Pure; the game screen calls <see cref="Update"/> each frame with the speed in force and applies the result.
/// </summary>
public sealed class SlowHold
{
    private int? _saved;

    /// <summary>True while the slow-motion key has the speed lowered.</summary>
    public bool Active => _saved is not null;

    /// <summary>The speed percent to run at this frame.</summary>
    /// <param name="held">The key is down (and slow motion is allowed in this game).</param>
    /// <param name="current">The speed percent now.</param>
    public int Update(bool held, int current)
    {
        if (held)
        {
            _saved ??= current;
            return GameSpeed.Percents[0];
        }

        if (_saved is not { } back) return current;
        _saved = null;
        return back;
    }
}
