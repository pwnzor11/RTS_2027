// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Data;

namespace Rts.Game.Tests.Campaign;

/// <summary>S67 PT-77: a replay of an early mission starts with the tech it had on first play, not the whole campaign tech set.</summary>
public sealed class CampaignFirstPlayTechTests
{
    private static string RulesDir =>
        RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");

    private static string DataDir => Path.GetFullPath(Path.Combine(RulesDir, ".."));

    // Authority play order: auth_01, auth_05, auth_06, auth_02. auth_01 unlocks auth_turret; auth_05 unlocks auth_engineer and auth_rocketeer.
    private static CampaignProgress Won()
    {
        CampaignProgress p = CampaignProgress.New("authority");
        p = p.WithWin("auth_01", 1, new[] { "auth_turret" });
        p = p.WithWin("auth_05", 1, new[] { "auth_engineer", "auth_rocketeer" });
        p = p.WithWin("auth_06", 1, new[] { "auth_scraper" });
        return p.WithWin("auth_02", 1, Array.Empty<string>());
    }

    [Fact]
    public void Replaying_an_early_mission_gets_only_the_tech_of_the_missions_before_it()
    {
        CampaignProgress p = Won();
        IReadOnlyList<string> tech = CampaignService.CampaignTechAtStart(DataDir, "auth_05", "authority", p);
        Assert.Equal(new[] { "auth_turret" }, tech);   // not auth_engineer (its own unlock), not auth_scraper (later)
        Assert.Contains("auth_scraper", p.TechSet);   // the whole set does have it, which the replay must not get
    }

    [Fact]
    public void A_mission_not_yet_won_keeps_the_progress_tech_set()
    {
        CampaignProgress p = CampaignProgress.New("authority").WithWin("auth_01", 1, new[] { "auth_turret" });
        Assert.Equal(p.TechSet, CampaignService.CampaignTechAtStart(DataDir, "auth_05", "authority", p));
    }

    [Fact]
    public void The_first_mission_replays_with_no_campaign_tech()
    {
        Assert.Empty(CampaignService.CampaignTechAtStart(DataDir, "auth_01", "authority", Won()));
    }
}
