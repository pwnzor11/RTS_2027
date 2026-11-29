// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: auth_12 "The Ford" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, has its objectives, hidden bonus and
/// visible clock, loses on the ash front and when the yard falls, keeps its allow-list, flies dirigibles at the yard, and its scripted bot walk wins.
/// </summary>
public sealed class S49Auth12Tests
{
    private const string Mission = "auth_12";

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
        Assert.Equal(new[] { "nests", "ford", "yard", "air" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the airship bonus stays hidden until they come
        Assert.Equal(5, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("authority", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("auth_04", m.Def.Next[0]);
        Assert.Equal("ash_reckoning.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "auth_up_signals_net" }, m.Def.UnlocksOnWin);
        foreach (string id in new[] { "auth_signals_hq", "auth_howitzer", "auth_bulwark", "auth_gate", "auth_flak", "auth_airfield", "auth_interceptor", "auth_bomber",
                     "auth_up_composite_armour", "auth_up_tungsten_shot", "auth_seismic_mortar", "auth_blockhouse", "auth_foam_truck" })
            Assert.Contains(id, m.Def.StartsWith);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("auth_conyard"));
        Assert.Equal(1, bot.Count("auth_factory"));
        Assert.Equal(4, bot.Count("auth_tank"));
        Assert.Equal(8, bot.Count("auth_rifleman"));
        Assert.Equal(1, bot.Count("auth_engineering"));   // the T2 gate: the airfield can be raised at once
        var enemy = new MissionBot(m, 1);
        Assert.Equal(6, enemy.Count("dir_rocket_nest"));
        Assert.Equal(2, enemy.Count("dir_reactor_vent"));
    }

    [Fact]
    public void The_allow_list_holds_the_air_kit()
    {
        MissionDef d = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        var allow = new HashSet<string>(d.StartsWith);
        foreach (string t in d.Players.Single(p => p.Role == "human").Tech ?? Array.Empty<string>()) allow.Add(t);
        foreach (string id in new[] { "auth_airfield", "auth_interceptor", "auth_flak", "auth_howitzer", "auth_tank", "auth_ration_hall" }) Assert.Contains(id, allow);
        Assert.DoesNotContain("auth_atomic_battery", allow);   // auth_04's reward
        // auth_04 builds on everything this mission ends with
        MissionDef next = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "auth_04"));
        foreach (string id in d.StartsWith.Where(x => !x.StartsWith("auth_up_", StringComparison.Ordinal) && x != "auth_grouting"))
            if (id is not ("auth_seismic_mortar" or "auth_blockhouse" or "auth_foam_truck")) Assert.Contains(id, next.StartsWith);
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
    public void Idling_loses_to_the_ash_front()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 14200, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void Losing_the_yard_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int yard = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "auth_conyard", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == yard) s.Buildings.Health[i] = 0;
        bot.Idle(5);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "yard").Status);
    }

    [Fact]
    public void The_dirigibles_arrive_and_the_hidden_bonus_is_revealed()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        var bot = new MissionBot(m);
        var enemy = new MissionBot(m, 1);
        bot.RunUntil(() => enemy.Count("dir_dirigible") > 0, 7000, every: 10);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(2, enemy.Count("dir_dirigible"));
        Assert.Contains(m.Host.VisibleObjectives, o => o.Id == "sky");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a12.radio.air1");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_breaks_the_line_and_crosses_the_ford_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_walk_flies_interceptors_and_completes_the_objectives()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        foreach (string id in new[] { "nests", "ford", "yard", "air" })
            Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == id).Status);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a12.radio.win");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a12.radio.airfield");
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
