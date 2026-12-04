// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;

namespace Rts.Game.Tests.S59;

/// <summary>S59 U-13: the Left-hand keys preset mirrors the letter keys across the keyboard and keeps every binding unique.</summary>
public sealed class S59QolLeftHandTests
{
    [Fact]
    public void Letters_mirror_across_the_middle_and_back()
    {
        Keys[] keys = { Keys.Q, Keys.W, Keys.E, Keys.R, Keys.T, Keys.A, Keys.S, Keys.D, Keys.F, Keys.G, Keys.Z, Keys.X, Keys.C, Keys.V, Keys.B,
            Keys.Y, Keys.U, Keys.I, Keys.O, Keys.P, Keys.H, Keys.J, Keys.K, Keys.L, Keys.M, Keys.N, Keys.OemSemicolon, Keys.OemQuestion, Keys.OemPeriod, Keys.OemComma };
        foreach (Keys k in keys) Assert.Equal(k, KeyBindings.MirrorKey(KeyBindings.MirrorKey(k)));
        Assert.Equal(Keys.P, KeyBindings.MirrorKey(Keys.Q));
        Assert.Equal(Keys.L, KeyBindings.MirrorKey(Keys.S));
        Assert.Equal(Keys.Left, KeyBindings.MirrorKey(Keys.Left));   // keys that are not letters stay put
        Assert.Equal(Keys.D1, KeyBindings.MirrorKey(Keys.D1));
    }

    [Fact]
    public void The_preset_moves_stop_to_L_and_leaves_the_arrows()
    {
        Assert.Equal(Keys.S, KeyBindings.Default.Get(GameAction.Stop));
        Assert.Equal(Keys.L, KeyBindings.LeftHand.Get(GameAction.Stop));
        Assert.Equal(Keys.Left, KeyBindings.LeftHand.Get(GameAction.ScrollLeft));
        Assert.Equal(Keys.D1, KeyBindings.LeftHand.Get(GameAction.Group1));
        Assert.NotEqual(KeyBindings.Default, KeyBindings.LeftHand);
    }

    [Fact]
    public void Alt_chords_mirror_with_their_Alt_flag()
    {
        Assert.Equal(new KeyChord(Keys.OemComma, true), KeyBindings.LeftHand.GetChord(GameAction.SelectArmyOnScreen));   // Alt + C
        Assert.Equal(new KeyChord(Keys.OemSemicolon, true), KeyBindings.LeftHand.GetChord(GameAction.AlertHistory));   // Alt + A
        Assert.Equal(new KeyChord(Keys.OemOpenBrackets, true), KeyBindings.LeftHand.GetChord(GameAction.TabPrevious));   // Alt + [ is not a letter
    }

    [Fact]
    public void No_preset_has_a_clash()
    {
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Empty(KeyBindings.LeftHand.Conflicts());
    }

    [Fact]
    public void The_preset_is_a_full_set_of_bindings_for_every_action()
    {
        foreach (ActionInfo info in GameKeys.Infos)
        {
            Assert.NotEqual(Keys.None, KeyBindings.LeftHand.Get(info.Action));
            Assert.True(KeyBindings.LeftHand.Uses(info.Action, KeyBindings.LeftHand.GetChord(info.Action)));
        }
    }
}
