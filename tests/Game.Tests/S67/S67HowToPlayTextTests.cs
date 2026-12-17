// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Menu;

namespace Rts.Game.Tests.S67;

/// <summary>PT-135 (name all four factions) and PT-136 (harvesters unload at a refinery, not a silo).</summary>
public sealed class S67HowToPlayTextTests
{
    private static string AllLines() => string.Join("\n", HowToPlayContent.Pages.SelectMany(p => p.Lines));

    [Theory]
    [InlineData("Continental Reconstruction Authority")]
    [InlineData("Directorate of the Interior")]
    [InlineData("The Left Behind")]
    [InlineData("Overseas Expedition")]
    public void How_to_play_names_each_faction_on_its_own_line(string faction)
    {
        Assert.Contains(HowToPlayContent.Pages.SelectMany(p => p.Lines), l => l.Contains(faction, StringComparison.Ordinal));
    }

    [Fact]
    public void Harvesters_unload_at_a_refinery_not_a_silo()   // PT-136
    {
        string all = AllLines();
        Assert.DoesNotContain("Silo", all);
        Assert.Contains("carries it back to a refinery and unloads", all);
    }
}
