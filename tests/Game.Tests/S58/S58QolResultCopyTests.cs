// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the game-over "Copy result" row.</summary>
public sealed class S58QolResultCopyTests
{
    [Fact]
    public void The_text_is_the_headline_then_the_table_one_line_each()
    {
        Assert.Equal("Victory\nPLAYER  ARMY  KILLS\nYou  12  30\nAI  0  2", ResultText.Build("Victory", new[] { "PLAYER  ARMY  KILLS", "You  12  30", "AI  0  2" }));
        Assert.Equal("Defeat", ResultText.Build("Defeat", Array.Empty<string>()));
    }
}
