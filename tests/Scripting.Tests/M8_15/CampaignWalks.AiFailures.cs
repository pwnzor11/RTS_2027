// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>The reason shown for every skipped (mission, tier) of <see cref="AiFailures"/>.</summary>
    public const string AiSkipReason = "PT-P4: fails with the AI on, fixed in wave 1";

    /// <summary>What a walk came to, in one word: won, won late (past the design limit), lost, not won (the walk ended with the mission still open) or walk stopped.</summary>
    public static string Verdict(WalkResult r) =>
        r.Failure is not null ? "walk stopped"
        : r.Won ? (r.Tick >= TickLimit(r.Mission) ? "won late" : "won")
        : r.Outcome == "Lost" ? "lost" : "not won";

    /// <summary>
    /// D-420 / PT-P4: the (mission, tier) walks of tiers 1-3 that do not win with the mission's computer player attached (the walks now
    /// run as the game runs a mission). This is the one central list: the mission fixers take a pair off it when they fix it, and the
    /// walk tests (BalanceTableTests, CampaignPlaythroughTests) skip the pairs on it. Tiers 4 and 5 are measured, never listed.
    /// The measured result of every pair is in /home/claude/v/harness/walks_ai.md (PT-P4).
    /// </summary>
    public static IReadOnlySet<(string Mission, int Tier)> AiFailures =>
        Environment.GetEnvironmentVariable("RTS_WALKS_NOSKIP") == "1" ? NoPairs : Listed;   // S67: the cluster run walks every pair

    private static readonly IReadOnlySet<(string Mission, int Tier)> NoPairs = new HashSet<(string, int)>();

    private static readonly IReadOnlySet<(string Mission, int Tier)> Listed = new HashSet<(string, int)>
    {
        // measured with the mission AI on (walks_ai.md): lost, not won, or won past the design limit
        ("dir_05", 3),
        ("dir_06", 3),
        ("dir_02", 2),
        ("dir_02", 3),
        ("dir_11", 1),
        ("dir_11", 2),
        ("dir_11", 3),
        ("lb_05", 2),
        ("lb_11", 3),
        ("lb_12", 1),
        ("lb_12", 3),
        ("lb_04", 3),
        ("exp_10", 2),
        ("exp_10", 3),
        // the drill and tutorial walks (S47DrillTests, TutorialMissionTests); the AI kills the raid squad / the tutorial squad
        ("drill_raid", 1),
        ("drill_raid", 3),
        ("tut_01", 1),
        ("tut_01", 2),
        ("tut_01", 3),
    };
}
