// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 (C-12 wave B): dir_08 "A Redistribution of Effort" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, loses explicitly
/// (order clock, whole battalion dead, fewer than six left), holds its allow-list, has no audio table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir08Tests
{
    private const string Mission = "dir_08";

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
        Assert.Equal(new[] { "far", "alive" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the notebook bonus is hidden until it is found
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("annex_foothills.map.toml", m.Def.MapFile);
        Assert.Equal("dir_09", m.Def.Next[0]);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "dir_informant" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(10, bot.Count("dir_conscript"));
        Assert.Equal(2, bot.Count("dir_ashthrower"));
        Assert.Equal(0, bot.Count("dir_shaft"));   // no base
        bot.Idle(2);
        Assert.Equal(3, new MissionBot(m, 2).Count("dir_informant"));   // tier 3 default
    }

    [Fact]
    public void The_allow_list_is_dir_02s_kit_plus_its_unlocks_and_dir_07s_table_unlocks()
    {
        MissionDef two = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "dir_02"));
        MissionDef me = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        var allowed = two.StartsWith.Concat(two.UnlocksOnWin).Concat(new[] { "dir_volunteer", "dir_up_tunnel_bracing" }).ToHashSet();
        Assert.Equal(allowed.OrderBy(x => x, StringComparer.Ordinal), me.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(me.Players[0].Tech!, t => Assert.Contains(t, me.StartsWith));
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
    public void The_weather_report_hints_the_long_way_and_never_states_the_secret()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8.radio.order");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8.radio.weather" && d.Text.Contains("long way"));
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Text.Contains("secret", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Idling_loses_when_the_order_clock_runs_out()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 10000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "far").Status);
    }

    [Fact]
    public void Losing_the_whole_battalion_loses_at_once()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var b = new MissionBot(m);
        b.Idle(5);
        Simulation s = b.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) s.Infantry.Health[i] = 0;
        Assert.True(b.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 200, every: 1), b.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.True(s.Tick < 1000, "lost long before the order clock");
    }

    [Fact]
    public void Losing_all_but_five_breaks_the_battalion()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var b = new MissionBot(m);
        b.Idle(5);
        Simulation s = b.Sim;
        int killed = 0;
        for (int i = 1; i < s.Infantry.Capacity && killed < 7; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) { s.Infantry.Health[i] = 0; killed++; }
        Assert.True(b.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 200, every: 1), b.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "alive").Status);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_walks_the_battalion_the_long_way_to_the_far_hatch(int tier)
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
