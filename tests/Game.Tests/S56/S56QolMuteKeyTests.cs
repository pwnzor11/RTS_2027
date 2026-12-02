// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Menu;

namespace Rts.Game.Tests.S56;

/// <summary>S56 U-13 (cnc#35 follow-up): the mute key.</summary>
public sealed class S56QolMuteKeyTests
{
    [Fact]
    public void The_key_mutes_in_the_foreground_and_leaves_the_saved_volumes_alone()
    {
        Settings s = Settings.Default;
        Assert.False(AudioSettings.MutedNow(s, true, false));
        Assert.True(AudioSettings.MutedNow(s, true, true));
        Assert.True(AudioSettings.MutedNow(s, false, true));
        Assert.Equal(100, s.MasterVolume);
    }

    [Fact]
    public void The_background_rule_still_applies_when_the_key_is_not_used()
    {
        Settings s = Settings.Default with { MuteInBackground = true };
        Assert.True(AudioSettings.MutedNow(s, false, false));
        Assert.False(AudioSettings.MutedNow(s, true, false));
    }

    [Fact]
    public void The_key_is_Alt_M_and_free()
    {
        Assert.Equal(new KeyChord(Keys.M, true), KeyBindings.Default.GetChord(GameAction.MuteSound));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.MuteSound);
    }
}
