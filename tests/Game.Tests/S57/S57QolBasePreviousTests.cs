// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#2, follow-up): Shift + Home steps back to the previous base.</summary>
public sealed class S57QolBasePreviousTests
{
    private static readonly Vector2[] Bases = { new(1000, 1000), new(5000, 1000), new(9000, 1000) };

    [Fact]
    public void Nothing_to_go_to_gives_minus_one_and_the_first_press_goes_to_the_last_base()
    {
        Assert.Equal(-1, BaseCycle.Previous(Array.Empty<Vector2>(), Vector2.Zero, -1));
        Assert.Equal(2, BaseCycle.Previous(Bases, new Vector2(3000, 3000), -1));
    }

    [Fact]
    public void Pressing_again_on_the_base_steps_back_and_wraps()
    {
        Assert.Equal(1, BaseCycle.Previous(Bases, new Vector2(9010, 1000), 2));
        Assert.Equal(0, BaseCycle.Previous(Bases, new Vector2(5010, 1000), 1));
        Assert.Equal(2, BaseCycle.Previous(Bases, new Vector2(1010, 1000), 0));
    }

    [Fact]
    public void After_scrolling_away_it_starts_again_at_the_last_base_and_one_base_stays_put()
    {
        Assert.Equal(2, BaseCycle.Previous(Bases, new Vector2(3000, 3000), 1));
        Assert.Equal(0, BaseCycle.Previous(new[] { new Vector2(1000, 1000) }, new Vector2(1000, 1000), 0));
    }
}
