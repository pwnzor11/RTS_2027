// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: auth_11 "The Buried Warheads" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, loses when a vault is armed
/// (and when Dray or the whole column dies), has no audio table (text only), keeps its allow-list, and its scripted bot walk wins.
/// </summary>
public sealed class S49Auth11Tests
{
    private const string Mission = "auth_11";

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
        Assert.Equal(new[] { "c", "e", "w" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the drawings cache is hidden
        Assert.Equal(4, m.Host.Objectives.Count);
        Assert.Equal(3, m.Host.Timers.Count);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("authority", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("auth_12", m.Def.Next[0]);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "auth_up_tungsten_shot" }, m.Def.UnlocksOnWin);
        Assert.Contains("auth_signals_hq", m.Def.StartsWith);   // auth_03's unlocks
        Assert.Contains("auth_seismic_mortar", m.Def.StartsWith);
        Assert.Contains("auth_up_composite_armour", m.Def.StartsWith);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("auth_conyard"));   // no base
        Assert.Equal(3, bot.Count("auth_engineer"));
        Assert.Equal(1, bot.Count("auth_carrier"));
        Assert.Equal(6, bot.Count("auth_rifleman"));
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
    public void Idling_loses_when_the_first_vault_is_armed()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 9000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "c").Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("vault is armed") || x.Text.Contains("column is lost") || x.Text.Contains("Dray is dead"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_disarms_the_three_vaults_and_wins(int tier)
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
    public void The_walk_disarms_every_vault_and_the_bore_crews_and_Thrall_appear()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        foreach (string id in new[] { "c", "e", "w" })
            Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == id).Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("bore crew"));
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a11.radio.thrall");   // Thrall on the enemy net
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a11.radio.win");
    }

    [Fact]
    public void Entering_the_cache_zone_pays_the_hidden_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var b = new MissionBot(m);
        b.OrderAll(CommandKind.Move, new CellCoord(29, 15));
        Assert.True(b.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "cache").Status == ObjectiveStatus.Completed, 4000, every: 10), b.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }
}
