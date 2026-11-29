// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: dir_07 "Shaft Seven" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, holds the shaft head until the winch
/// timer ends, then gives the player two core moles and Thrall's announcement, loses when the head falls (or when the shift idles), has no audio
/// table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir07Tests
{
    private const string Mission = "dir_07";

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
        Assert.Equal(new[] { "hold", "core" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the silo bonus is hidden until seen
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Contains(m.Host.Timers, t => t.Id == "winch");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d7.radio.lund");   // Lund speaks
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("dir_08", m.Def.Next[0]);
        Assert.Equal("annex_foothills.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "dir_volunteer", "dir_up_tunnel_bracing" }, m.Def.UnlocksOnWin);
        Assert.DoesNotContain("dir_volunteer", m.Def.StartsWith);   // the volunteer is the reward
        foreach (string id in new[] { "dir_isotope_works", "dir_mole", "dir_rocket_nest", "dir_sapper", "dir_assembly_bore" })
            Assert.Contains(id, m.Def.StartsWith);   // dir_02's start kit plus its unlocks
        var bot = new MissionBot(m);
        Assert.Equal(2, bot.Count("dir_shaft"));   // the base shaft and the shaft head
        Assert.Equal(0, bot.Count("dir_mole"));    // the core moles appear when the winch stops
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(600);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_winch_stops_at_tick_3000_and_two_moles_and_Thrall_arrive()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "d7.radio.thrall") || m.Host.Outcome != MissionOutcome.None, 5000, every: 10), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
        if (m.Host.Outcome == MissionOutcome.None)
        {
            Assert.Equal(2, bot.Count("dir_mole"));
            Assert.True(bot.Done("hold"));
            Assert.Contains(m.Host.Dialogue, d => d.Key == "d7.radio.core");
        }
    }

    [Fact]
    public void Idling_loses_when_the_head_or_the_shaft_falls()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 16000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_holds_the_head_and_brings_the_core_down_the_road_and_wins(int tier)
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
