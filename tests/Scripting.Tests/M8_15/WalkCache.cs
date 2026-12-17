// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Collections.Concurrent;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>
/// Uninterrupted walks are deterministic, so the test classes of M8-15 that need "the straight run" of a mission at a tier
/// (the save/load comparison, the balance table) share one run per (mission, tier) instead of repeating it.
/// </summary>
internal static class WalkCache
{
    private static readonly ConcurrentDictionary<(string, int, bool), Lazy<WalkResult>> Runs = new();

    /// <summary>
    /// A fresh, uncached straight walk. D-420: <paramref name="ai"/> (default) runs it with the mission's computer player attached, as the
    /// game runs the mission; false runs the old no-AI walk (only the save/load comparison needs it: it compares a save of the script and
    /// sim state, and the computer player's own state is not part of that save).
    /// </summary>
    public static WalkResult Fresh(string missionId, int tier, bool ai = true) =>
        ai ? CampaignWalks.PlayWithAi(missionId, tier)
           : CampaignWalks.Play(missionId, tier, MissionSession.Create(TestData.DataDir, missionId));

    /// <summary>The straight walk of the mission at the tier; played once per process.</summary>
    public static WalkResult Get(string missionId, int tier, bool ai = true) =>
        Runs.GetOrAdd((missionId, tier, ai), k => new Lazy<WalkResult>(() => Fresh(k.Item1, k.Item2, k.Item3))).Value;

    /// <summary>Stores a fresh result (made with the computer player unless <paramref name="ai"/> is false) so later <see cref="Get"/> calls reuse it.</summary>
    public static void Remember(WalkResult r, bool ai = true) =>
        Runs.TryAdd((r.Mission, r.Tier, ai), new Lazy<WalkResult>(() => r));
}
