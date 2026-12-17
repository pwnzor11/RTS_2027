// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 lb_09 "Strangers with Loudspeakers": loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, has no base,
/// loses when the clock runs out or the raid party dies, is text only, and its scripted bot walk (hunt the crawlers) wins.
/// </summary>
public sealed class S49Lb09Tests
{
    private const string Mission = "lb_09";

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void The_script_runs_for_a_thousand_ticks_at_every_tier_without_errors(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        new MissionBot(m).Idle(1000);
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Equal(new[] { "hunt", "rigs" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the retune bonus is hidden
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("lb_03", m.Def.Next[0]);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "lb_dust_sail" }, m.Def.UnlocksOnWin);
        Assert.Contains("lb_tow", m.Def.StartsWith);
        Assert.Contains("lb_scrap_wall", m.Def.StartsWith);
        Assert.Contains("lb_harpoon_wagon", m.Def.StartsWith);
        Assert.DoesNotContain("lb_dust_sail", m.Def.StartsWith);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("lb_mother_rig"));   // no base
        Assert.Equal(6, bot.Count("lb_buggy"));
        Assert.Equal(3, bot.Count("lb_harpoon_wagon"));
        Assert.Equal(1, bot.Count("lb_tinker"));
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_crawlers_reach_the_rigs_or_the_clock_ends()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 5000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    /// <summary>PT-33: the shown clock ends about when the crawlers really reach the rigs (1220 to 1540 ticks unopposed), not at 3:30.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void The_shown_clock_matches_the_real_arrival_of_the_crawlers(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 5000, every: 20);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        int clockEnd = m.Host.Timers.Single(t => t.Id == "air").EndTick;
        Assert.True(clockEnd <= 1600, $"clock ends at {clockEnd}");
        Assert.True(m.Sim.Tick <= clockEnd, $"lost at {m.Sim.Tick}, clock {clockEnd}");
        Assert.True(m.Sim.Tick >= 1000, $"lost at {m.Sim.Tick}");
    }

    [Fact]
    public void Losing_the_whole_raid_party_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        for (int i = 1; i < m.Sim.Units.Capacity; i++)
            if (m.Sim.Units.Slots.IsIndexAlive(i) && m.Sim.Units.Player[i] == 0) m.Sim.Units.Health[i] = 0;
        for (int i = 1; i < m.Sim.Infantry.Capacity; i++)
            if (m.Sim.Infantry.Slots.IsIndexAlive(i) && m.Sim.Infantry.Player[i] == 0) m.Sim.Infantry.Health[i] = 0;
        bot.Idle(40);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_hunts_the_crawlers_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }
}
