// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: Play again (same settings, new seed) on the game-over menu.</summary>
public sealed class S66QolPlayAgainTests
{
    [Fact]
    public void Play_again_keeps_the_slots_and_rules_and_takes_the_new_seed_for_the_game_and_the_generated_map()
    {
        SkirmishSettings before = SkirmishSettings.Default;
        SkirmishSettings after = before.WithNewSeed(42);
        Assert.Equal(42UL, after.SimSeed);
        Assert.Equal(before.Slots, after.Slots);
        Assert.Equal(before.Rules, after.Rules);
        Assert.Equal(before.Map.File, after.Map.File);
        if (before.Map.Generated is { } g) Assert.Equal(42UL, after.Map.Generated!.Seed);
    }

    [Fact]
    public void The_menu_item_says_same_settings_and_new_seed()
    {
        Assert.Equal("Play again (same settings, new seed)", GameOverScreen.PlayAgainText);
    }
}
