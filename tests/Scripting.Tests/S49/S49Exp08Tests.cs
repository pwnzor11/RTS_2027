// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave B: exp_08 "The Hum" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, starts without a base on the annex_foothills
/// river mouth, loses explicitly when the cells run dry or the whole party dies, keeps its allow-list (the Flight Deck and the Jet are the reward),
/// has no audio table (text only), and its scripted bot walk wins.
/// </summary>
public sealed class S49Exp08Tests
{
    private const string Mission = "exp_08";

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
        Assert.Equal(new[] { "plateau", "mast" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the listening bonus is hidden
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Contains(m.Host.Timers, t => t.Id == "cells");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("exp_09", m.Def.Next[0]);
        Assert.Equal("annex_foothills.map.toml", m.Def.MapFile);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "exp_flight_deck", "exp_jet" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("exp_landing_depot") + bot.Count("exp_command_ship"));   // no base, no ship
        Assert.Equal(5, bot.Count("exp_glide_tank"));
        Assert.Equal(1, bot.Count("exp_survey_hover"));
        Assert.Equal(1, EnemyCount(m, "dir_mast"));
    }

    [Fact]
    public void The_allow_list_is_exp_02_plus_its_unlocks_and_exp_07_and_the_air_kit_is_the_reward()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_glide_tank", "exp_hover_yard", "exp_quay", "exp_destroyer", "exp_sparker", "exp_minelayer", "exp_picket", "exp_up_sonar_nets" }) Assert.Contains(id, allow);
        foreach (string id in new[] { "exp_flight_deck", "exp_jet", "exp_gunship", "exp_sam", "exp_core_hall" }) Assert.DoesNotContain(id, allow);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_cells_run_dry()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 11000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "mast").Status);
    }

    [Fact]
    public void Losing_the_whole_party_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_the_mast_wins_even_if_the_survey_hover_is_lost()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Setup.Rules.Buildings[s.Buildings.TypeIndex[i]].Id == "dir_mast") s.Buildings.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "mast").Status);
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_runs_the_river_and_breaks_the_mast(int tier)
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

    private static int EnemyCount(MissionSession m, string typeId)
    {
        Simulation s = m.Sim;
        int n = 0;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Setup.Rules.Buildings[s.Buildings.TypeIndex[i]].Id == typeId) n++;
        return n;
    }
}
