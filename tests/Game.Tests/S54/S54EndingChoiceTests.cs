// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Campaign;
using Xunit;

namespace Rts.Game.Tests.S54;

/// <summary>S54 (D-359): the ending slides read the C-03 choice. Option A and option B of a slot show different captions.</summary>
public sealed class S54EndingChoiceTests
{
    private static string DataDir =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data"));

    [Theory]
    [InlineData("directorate", "dir_08", "dir_08b")]
    [InlineData("left_behind", "lb_08", "lb_08b")]
    [InlineData("expedition", "exp_11", "exp_11b")]
    public void Option_A_and_option_B_show_different_captions(string faction, string optionA, string optionB)
    {
        EndingDef e = EndingDef.Load(EndingDef.PathOf(DataDir, faction));
        CampaignProgress a = CampaignProgress.New(faction).WithWin(optionA, 3, Array.Empty<string>());
        CampaignProgress b = CampaignProgress.New(faction).WithWin(optionB, 3, Array.Empty<string>());
        string[] capsA = e.SlidesFor(a).Select(s => e.Text[s.Key]).ToArray();
        string[] capsB = e.SlidesFor(b).Select(s => e.Text[s.Key]).ToArray();
        Assert.NotEqual(capsA, capsB);
        Assert.Equal(capsA.Length, capsB.Length);                                   // a variant, not an extra slide
        Assert.Equal(e.SlidesFor(a).Select(s => s.Image), e.SlidesFor(b).Select(s => s.Image));   // no new art
    }
}
