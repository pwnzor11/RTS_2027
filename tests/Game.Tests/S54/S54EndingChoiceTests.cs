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

    /// <summary>S67 #76: the Authority has two choice slots (auth_08 / auth_08b and auth_11 / auth_11b). All four paths must read differently.</summary>
    [Fact]
    public void Authority_ending_differs_for_every_combination_of_its_two_choices()
    {
        EndingDef e = EndingDef.Load(EndingDef.PathOf(DataDir, "authority"));
        string[] shafts = { "auth_08", "auth_08b" };
        string[] strikes = { "auth_11", "auth_11b" };
        var paths = new List<(string Key, CampaignProgress Progress)>();
        foreach (string shaft in shafts)
            foreach (string strike in strikes)
            {
                CampaignProgress p = CampaignProgress.New("authority")
                    .WithWin(shaft, 3, Array.Empty<string>(), "auth_08")
                    .WithWin(strike, 3, Array.Empty<string>(), "auth_11")
                    .WithWin("auth_03", 3, Array.Empty<string>())
                    .WithWin("auth_04", 3, Array.Empty<string>());
                paths.Add((shaft + "+" + strike, p));
            }

        var captions = paths.Select(x => string.Join("|", e.SlidesFor(x.Progress).Select(s => e.Text[s.Key]))).ToArray();
        Assert.Equal(4, captions.Distinct().Count());                                  // each choice changes the ending
        int count = e.SlidesFor(paths[0].Progress).Count;
        Assert.All(paths, x => Assert.Equal(count, e.SlidesFor(x.Progress).Count));    // a variant, not an extra slide
        Assert.All(paths, x => Assert.Equal(e.SlidesFor(paths[0].Progress).Select(s => s.Image), e.SlidesFor(x.Progress).Select(s => s.Image)));
    }
}
