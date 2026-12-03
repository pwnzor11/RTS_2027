// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Sim.Core;

namespace Rts.Game.Ui.Alerts;

/// <summary>
/// S58 U-13 (modern): where the view should jump when one of your buildings comes under attack (Settings > Jump to attacks). It remembers the
/// newest "base under attack" place and hands it out once; after a jump the next one waits <see cref="CooldownTicks"/> so a long siege does not
/// keep pulling the view back. The caller reads it every frame, switch on or not, so an old alert never fires late. Pure; time is the sim tick.
/// </summary>
public sealed class AttackJump
{
    /// <summary>Ticks between two jumps (20 s).</summary>
    public const int CooldownTicks = 20 * SimConstants.TicksPerSecond;

    private LeptonCoord? _pending;
    private int _lastJump = int.MinValue / 2;

    /// <summary>Feeds one counted alert; a base-under-attack alert with a place becomes the pending jump.</summary>
    public void Offer(GameAlert alert)
    {
        if (alert.Kind == AlertKind.BaseUnderAttack && alert.Pos is { } at) _pending = at;
    }

    /// <summary>Forgets everything (a new game).</summary>
    public void Clear()
    {
        _pending = null;
        _lastJump = int.MinValue / 2;
    }

    /// <summary>
    /// The place to jump to now, or null. The pending place is always taken; it is returned only when <paramref name="enabled"/> and the cooldown
    /// since the last jump is over.
    /// </summary>
    public LeptonCoord? Take(bool enabled, int tick)
    {
        LeptonCoord? at = _pending;
        _pending = null;
        if (tick < _lastJump) _lastJump = int.MinValue / 2;   // the tick went back: a restart or a load
        if (at is null || !enabled || tick - _lastJump < CooldownTicks) return null;
        _lastJump = tick;
        return at;
    }

    /// <summary>True when the world point lies inside the view [<paramref name="min"/>, <paramref name="max"/>] (the view then does not need to move).</summary>
    public static bool InView(Vector2 world, Vector2 min, Vector2 max) => world.X >= min.X && world.X <= max.X && world.Y >= min.Y && world.Y <= max.Y;
}
