// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (modern C2): go back to the view before the last jump.</summary>
public sealed class S56QolCameraBackTests
{
    [Fact]
    public void Back_returns_the_latest_place_then_the_one_before()
    {
        var back = new CameraBack();
        back.Jumped(new Vector2(0, 0), new Vector2(1000, 0));
        back.Jumped(new Vector2(1000, 0), new Vector2(0, 2000));
        Assert.Equal(new Vector2(1000, 0), back.Back());
        Assert.Equal(new Vector2(0, 0), back.Back());
        Assert.Null(back.Back());
    }

    [Fact]
    public void Small_moves_are_not_stored_and_only_eight_places_are_kept()
    {
        var back = new CameraBack();
        back.Jumped(Vector2.Zero, new Vector2(50, 0));
        Assert.Equal(0, back.Count);
        for (int i = 0; i < 12; i++) back.Jumped(new Vector2(i * 1000, 0), new Vector2(i * 1000 + 500, 0));
        Assert.Equal(CameraBack.Capacity, back.Count);
        Assert.Equal(new Vector2(11000, 0), back.Back());
    }

    [Fact]
    public void The_key_is_Alt_Home_and_free()
    {
        Assert.Equal(new KeyChord(Keys.Home, true), KeyBindings.Default.GetChord(GameAction.CameraBack));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.CameraBack);
    }
}
