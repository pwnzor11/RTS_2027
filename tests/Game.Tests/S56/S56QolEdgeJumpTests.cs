// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#4): Alt + arrow jumps the view to the map edge.</summary>
public sealed class S56QolEdgeJumpTests
{
    private static readonly Vector2 View = new(1000f, 600f);

    [Fact]
    public void Left_and_up_go_to_zero_and_keep_the_other_axis()
    {
        Vector2 start = new(900f, 700f);
        Assert.Equal(new Vector2(0f, 700f), CameraEdgeJump.Jump(start, -1, 0, 96, 96, View));
        Assert.Equal(new Vector2(900f, 0f), CameraEdgeJump.Jump(start, 0, -1, 96, 96, View));
    }

    [Fact]
    public void Right_and_down_put_the_view_flush_with_the_far_edge()
    {
        Vector2 start = new(900f, 700f);
        float mapPx = 96 * Rts.Game.Render.Camera.CellPx;
        Assert.Equal(new Vector2(mapPx - 1000f, 700f), CameraEdgeJump.Jump(start, 1, 0, 96, 96, View));
        Assert.Equal(new Vector2(900f, mapPx - 600f), CameraEdgeJump.Jump(start, 0, 1, 96, 96, View));
    }

    [Fact]
    public void A_view_larger_than_the_map_sits_at_zero()
    {
        Assert.Equal(new Vector2(0f, 5f), CameraEdgeJump.Jump(new Vector2(40f, 5f), 1, 0, 8, 8, new Vector2(2000f, 2000f)));
    }

    [Theory]
    [InlineData(GameAction.JumpEdgeLeft, Keys.Left)]
    [InlineData(GameAction.JumpEdgeRight, Keys.Right)]
    [InlineData(GameAction.JumpEdgeUp, Keys.Up)]
    [InlineData(GameAction.JumpEdgeDown, Keys.Down)]
    public void The_keys_are_Alt_chords_that_do_not_clash_with_scrolling(GameAction action, Keys key)
    {
        Assert.Equal(new KeyChord(key, true), KeyBindings.Default.GetChord(action));
        Assert.Contains(GameKeys.Rows, r => r.Action == action);
        Assert.Empty(KeyBindings.Default.Conflicts());
    }
}
