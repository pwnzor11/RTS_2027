// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave B: dir_12 "Order Seven" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, starts without a base, loses explicitly when the dawn clock runs
/// out or every Bore is gone, keeps its allow-list (the reward upgrade is listed like every upgrade), has no audio table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir12Tests
{
    private const string Mission = "dir_12";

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
        Assert.Equal(new[] { "cross", "hatch" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the listening-post bonus is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "dawn");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("dir_04", m.Def.Next[0]);
        Assert.Equal("ash_reckoning.map.toml", m.Def.MapFile);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "dir_up_blackout_canisters" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("dir_shaft"));   // no base
        Assert.Equal(2, bot.Count("dir_bore"));
        Assert.Equal(2, bot.Count("dir_delver"));
        Assert.Equal(6, bot.Count("dir_conscript"));
    }

    [Fact]
    public void The_allow_list_is_the_dir_03_kit_plus_its_unlocks_and_the_parallel_rewards()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "dir_bore_head", "dir_mole", "dir_hatch", "dir_commissar", "dir_dirigible", "dir_redoubt", "dir_bunker", "dir_delver", "dir_ash_sower", "dir_up_hot_cores" }) Assert.Contains(id, allow);
        foreach (string id in new[] { "dir_committee_hall", "dir_sunrise", "dir_reactor_crawler", "dir_great_dirigible", "dir_landtrain" }) Assert.DoesNotContain(id, allow);   // dir_04's rewards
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
    public void Idling_loses_when_the_dawn_clock_runs_out()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Simulation s = m.Sim;
        // the pickets and patrols would find the idle party first, so the Authority's units are removed as they appear: only the dawn clock is left to end it
        new MissionBot(m).RunUntil(() =>
        {
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 1) s.Infantry.Health[i] = 0;
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 1) s.Units.Health[i] = 0;
            return m.Host.Outcome != MissionOutcome.None;
        }, 10500, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("no hatch stands"));
    }

    [Fact]
    public void Losing_every_bore_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int bore = SimRules.IndexOf(s.Setup.Rules.Vehicles, "dir_bore", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == bore) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_crosses_the_causeway_raises_the_hatch_and_seals_the_line(int tier)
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
