// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Ui;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13: the camera follows the selection until you scroll.</summary>
public sealed class S56QolCameraFollowTests
{
    [Fact]
    public void It_follows_only_while_on_and_a_manual_scroll_switches_it_off()
    {
        var follow = new CameraFollow();
        Vector2 at = new(300, 400);
        Assert.Null(follow.Update(at, false));
        Assert.True(follow.Toggle());
        Assert.Equal(at, follow.Update(at, false));
        Assert.Null(follow.Update(null, false));          // nothing selected: stays on, nothing to follow
        Assert.True(follow.Active);
        Assert.Null(follow.Update(at, true));             // the player scrolled
        Assert.False(follow.Active);
        Assert.Null(follow.Update(at, false));
    }

    [Fact]
    public void The_key_is_Alt_F_and_the_toasts_exist()
    {
        Assert.Equal(new KeyChord(Keys.F, true), KeyBindings.Default.GetChord(GameAction.CameraFollow));
        Assert.Equal(new KeyChord(Keys.F, false), KeyBindings.Default.GetChord(GameAction.SelectVehicles));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Equal("Camera follows the selection", UiText.Get(UiText.FollowOn));
        Assert.Equal("Camera follow off", UiText.Get(UiText.FollowOff));
    }
}
