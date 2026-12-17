// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Xunit.Abstractions;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>
/// M8-15 balance table: walks every mission at tiers 1 to 5 and prints one markdown row per run (lines starting with <c>ROW |</c>) for
/// docs/balance/m8_15_acceptance.md. D-420: the walks run with the mission's computer player attached, as the game runs a mission.
/// Tiers 1-3 must win before the design limit (the pairs on <see cref="CampaignWalks.AiFailures"/> are skipped until the mission is fixed);
/// tiers 4-5 are measured and printed, and never fail.
/// </summary>
public sealed class BalanceTableTests
{
    private readonly ITestOutputHelper _out;
    public BalanceTableTests(ITestOutputHelper output) => _out = output;

    /// <summary>mm:ss at the sim tick rate.</summary>
    internal static string Clock(int tick)
    {
        int s = tick / SimConstants.TicksPerSecond;
        return $"{s / 60}:{s % 60:00}";
    }

    public static IEnumerable<object[]> MissionTiers() =>
        CampaignWalks.AllMissions.SelectMany(id => Enumerable.Range(1, 5).Select(t => new object[] { id, t }));

    /// <summary>D-420 (owner): tiers 1-3 must win. Tiers 4 and 5 are measured only (S21, D-221: tier 5 aims at 3-12 wins in 12 seeds, Q-75,
    /// so one seed may lose). The balance gate for every tier is the 12-seed sweep (SeedSweepTests, D-218).</summary>
    internal static bool MustWin(int tier) => tier <= 3;

    [WalkTheory]
    [MemberData(nameof(MissionTiers))]
    public void Every_mission_tier_is_walked_and_reported(string id, int tier)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        WalkResult r = WalkCache.Get(id, tier);
        int limit = CampaignWalks.TickLimit(id);
        string note = r.Failure is not null ? "walk stopped: " + r.Failure[..Math.Min(80, r.Failure.Length)]
            : !r.Won ? "not won" : r.Tick >= limit ? "over the design limit"
            : $"{r.Tick * 100 / limit}% of limit {Clock(limit)}";
        _out.WriteLine($"ROW | {id} | {tier} | {(r.Won ? "yes" : "NO")} | {r.Tick} | {Clock(r.Tick)} | {r.PlayerLosses} | {r.EnemyLosses} | {note} | {sw.ElapsedMilliseconds} ms");
        if (!MustWin(tier)) return;
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < limit, r.Diagnostics);
    }
}
