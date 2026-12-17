// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>D-420 / PT-P4: what the single-mission walk tests (drills, tutorial) share with the campaign walks: tiers 1-5, the computer player on.</summary>
internal static class AiWalkSupport
{
    /// <summary>xunit data: one row (mission id, tier) per tier 1..5 for each mission id.</summary>
    public static IEnumerable<object[]> Rows(params string[] ids) => ids.SelectMany(id => Enumerable.Range(1, 5).Select(t => new object[] { id, t }));

    /// <summary>A bot on a fresh session of <paramref name="id"/> at <paramref name="tier"/> with the mission's computer player attached.</summary>
    public static (MissionSession Session, MissionBot Bot) Start(string id, int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        m.Host.SetDifficulty(tier);
        return (m, new MissionBot(m) { Ai = CampaignWalks.NewAi(m, tier) });
    }

    /// <summary>
    /// Runs the walk <paramref name="body"/>. Tiers 1-3 must pass it; tiers 4-5 are measured: a failed check is printed and the test passes
    /// (D-420, <see cref="BalanceTableTests.MustWin"/>).
    /// </summary>
    public static void Walk(ITestOutputHelper output, string id, int tier, Action body)
    {
        if (BalanceTableTests.MustWin(tier)) { body(); return; }
        try
        {
            body();
            output.WriteLine($"MEASURED {id} tier {tier}: passed");
        }
        catch (XunitException e)
        {
            output.WriteLine($"MEASURED {id} tier {tier}: FAILED (not a test failure): {e.Message.ReplaceLineEndings(" ")}");
        }
    }
}
