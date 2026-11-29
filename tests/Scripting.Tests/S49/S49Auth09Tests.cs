// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: auth_09 "Fenn's Map" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, loses when the light fails (and
/// when Fenn or the whole party dies), has no audio table (text only), keeps its allow-list, and its scripted bot walk wins.
/// </summary>
public sealed class S49Auth09Tests
{
    private const string Mission = "auth_09";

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
        Assert.Equal(new[] { "m1", "m2", "m3", "m4" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the theodolite stand is hidden
        Assert.Equal(5, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("authority", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("auth_03", m.Def.Next[0]);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "auth_up_flak_vests" }, m.Def.UnlocksOnWin);
        Assert.Contains("auth_seismic_mortar", m.Def.StartsWith);   // auth_07's unlock
        Assert.Contains("auth_blockhouse", m.Def.StartsWith);       // auth_08's table unlocks
        Assert.Contains("auth_foam_truck", m.Def.StartsWith);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("auth_conyard"));   // no base
        Assert.Equal(1, bot.Count("auth_engineer"));  // Fenn
        Assert.Equal(1, bot.Count("auth_carrier"));
        Assert.Equal(6, bot.Count("auth_rifleman"));
        Assert.Equal(2, bot.Count("auth_marksman"));
        Assert.Equal(2, bot.Count("auth_jeep"));
        Assert.Equal(0, bot.Count("lb_scavenger"));   // the watchers come later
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
    public void Idling_loses_when_the_light_fails()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 9000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "m1").Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("light has gone") || x.Text.Contains("party is lost") || x.Text.Contains("Fenn is dead"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_walks_the_four_markers_and_wins(int tier)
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

    [Fact]
    public void The_walk_reads_every_marker_in_order_and_the_watchers_shadow_the_party()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        foreach (string id in new[] { "m1", "m2", "m3", "m4" })
            Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == id).Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("keeping pace"));
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a9.radio.drift");   // Calloway-Ross on the watchers' band
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a9.radio.win");
    }

    [Fact]
    public void Entering_the_stand_zone_pays_the_hidden_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var b = new MissionBot(m);
        b.OrderAll(CommandKind.Move, new CellCoord(36, 84));
        Assert.True(b.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "stand").Status == ObjectiveStatus.Completed, 4000, every: 10), b.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }
}
