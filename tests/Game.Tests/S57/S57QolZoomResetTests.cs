// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Render;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#3 follow-up): the reset-zoom key.</summary>
public sealed class S57QolZoomResetTests
{
    [Fact]
    public void Resetting_goes_back_to_the_start_zoom_about_the_anchor()
    {
        var camera = new Camera();
        camera.MoveTo(new Vector2(1000f, 600f));
        var middle = new Point(400, 300);
        camera.ZoomBy(1, middle);
        Assert.Equal(2f, camera.Zoom);
        Vector2 world = camera.WorldFromScreen(middle);
        camera.SetZoomPercent(100, middle);
        Assert.Equal(1f, camera.Zoom);
        Assert.Equal(world.X, camera.WorldFromScreen(middle).X, 3);
        Assert.Equal(world.Y, camera.WorldFromScreen(middle).Y, 3);
    }

    [Fact]
    public void At_the_start_zoom_already_the_view_does_not_move_and_other_starts_work()
    {
        var camera = new Camera();
        camera.MoveTo(new Vector2(300f, 200f));
        camera.SetZoomPercent(100, new Point(100, 100));
        Assert.Equal(new Vector2(300f, 200f), camera.Position);
        camera.SetZoomPercent(50, new Point(100, 100));
        Assert.Equal(0.5f, camera.Zoom);
    }

    [Fact]
    public void The_key_is_Alt_Z_and_free()
    {
        Assert.Equal(new KeyChord(Keys.Z, true), KeyBindings.Default.GetChord(GameAction.ZoomReset));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.ZoomReset);
    }
}
