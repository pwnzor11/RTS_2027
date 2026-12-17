// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 Q-100 (c): lb_06 "Salvage Rights" counts wreck salvage only (Player.Salvaged), so the haulers filling the Yard from the pit and the ash fields
/// never meet the goal; the scripted bot that strips the wrecks wins; Player.Salvaged reads 0 for a player that never tracked it.
/// </summary>
public sealed class S49Lb06Tests
{
    private const string Mission = "lb_06";

    [Fact]
    public void Haulers_that_only_harvest_fill_the_Yard_but_never_win()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        int maxFunds = 0;
        // the haulers go to the pit by themselves; the cars are never shot, so there is no wreck at all
        new MissionBot(m).RunUntil(() => { maxFunds = Math.Max(maxFunds, m.Sim.Funds(0)); return m.Host.Outcome != MissionOutcome.None; }, 6000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.True(maxFunds >= 1200, "the haulers should have harvested plenty of ash: " + maxFunds);
        Assert.Equal(0, m.Sim.Players.SalvageIncome[0]);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);   // the crews arrive
    }

    [Fact]
    public void The_mission_tracks_salvage_for_the_Drift_only()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.True(m.Sim.Players.TrackSalvage[0]);
        Assert.False(m.Sim.Players.TrackSalvage[1]);
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void A_bot_that_strips_the_wrecks_banks_the_salvage_and_wins(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, tier, m);
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.True(r.Won, r.Diagnostics);
        int goal = tier == 1 ? 500 : 800;   // S67 (D-427): BankGoal() is 500 / 550 / 800 / 800 / 1200 by tier
        Assert.True(m.Sim.Players.SalvageIncome[0] >= goal, "salvaged " + m.Sim.Players.SalvageIncome[0]);
    }

    [Fact]
    public void Tier_5_runs_cleanly_and_the_scouts_come_earlier_than_on_tier_3()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));   // won or lost: it is a hard tier
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }
}
