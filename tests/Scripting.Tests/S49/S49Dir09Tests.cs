// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: dir_09 "The Glass Road" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, tells fused glass from soft ground,
/// completes the crossing only after the hold, holds back the Agitprop Crawler and the Lead Lining upgrade as rewards, loses when the shift is left
/// to idle, has no audio table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir09Tests
{
    private const string Mission = "dir_09";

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
        Assert.Equal(new[] { "soft", "line", "relays" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the spare relay bonus is hidden
        Assert.Equal(4, m.Host.Objectives.Count);
        Assert.Contains(m.Host.Timers, t => t.Id == "alarm");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d9.radio.thrall");
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("dir_03", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "dir_agitprop", "dir_up_lead_lining" }, m.Def.UnlocksOnWin);
        Assert.Contains("dir_isotope_works", m.Def.StartsWith);   // dir_02's unlocks
        Assert.Contains("dir_volunteer", m.Def.StartsWith);       // dir_07 / dir_08 table unlocks
        Assert.Contains("dir_informant", m.Def.StartsWith);
        Assert.DoesNotContain("dir_agitprop", m.Def.StartsWith);
        Assert.Equal(1, new MissionBot(m).Count("dir_shaft"));
        Assert.Equal(0, new MissionBot(m).Count("dir_agitprop"));
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(900);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Fused_glass_does_not_count_and_soft_ground_does_and_the_crossing_needs_a_hold()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.OrderAll(CommandKind.Move, new CellCoord(26, 15));
        bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "d9.radio.fusedn"), 3000, 10);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d9.radio.fusedn");
        Assert.NotEqual(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "soft").Status);
        bot.OrderAll(CommandKind.Move, new CellCoord(30, 37));
        Assert.True(bot.RunUntilObjective("soft", bot.Sim.Tick + 3000), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d9.radio.soft");
        Assert.Equal(0, bot.Count("dir_agitprop"));   // the crawler comes only when the line is across
        Assert.True(bot.RunUntilObjective("line", bot.Sim.Tick + 1500), bot.Diagnostics());
        Assert.Equal(1, bot.Count("dir_agitprop"));
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d9.radio.caravan2");   // the Left Behind cameo
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_shaft_falls()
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
    public void A_bot_finds_the_ground_holds_it_and_cuts_the_relays(int tier)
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
