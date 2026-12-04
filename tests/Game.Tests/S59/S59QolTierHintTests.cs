// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;

namespace Rts.Game.Tests.S59;

/// <summary>S59 U-13: the "try an easier tier" line after a skirmish defeat.</summary>
public sealed class S59QolTierHintTests
{
    [Fact]
    public void The_hint_shows_only_after_a_defeat_against_a_tier_above_the_lowest()
    {
        Assert.True(EasierTierHint.Shown(defeat: true, aiTier: 2));
        Assert.False(EasierTierHint.Shown(defeat: true, aiTier: 1));
        Assert.False(EasierTierHint.Shown(defeat: false, aiTier: 3));
    }

    [Fact]
    public void The_line_is_added_last_and_the_table_is_not_changed()
    {
        var table = new List<string> { "Header", "Row" };
        IReadOnlyList<string>? shown = EasierTierHint.Lines(table, true);
        Assert.NotNull(shown);
        Assert.Equal(3, shown!.Count);
        Assert.Equal(EasierTierHint.Text, shown[2]);
        Assert.Equal(2, table.Count);
    }

    [Fact]
    public void Without_the_hint_the_table_is_returned_as_it_is()
    {
        var table = new List<string> { "Header" };
        Assert.Same(table, EasierTierHint.Lines(table, false));
        Assert.Null(EasierTierHint.Lines(null, false));
        Assert.Equal(new[] { EasierTierHint.Text }, EasierTierHint.Lines(null, true));
    }
}
