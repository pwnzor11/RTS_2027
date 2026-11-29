// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave A: dir_10 "Strangers on the Dunes" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired as play
/// position 9 (requires dir_03, next dir_11, starts with dir_03's tech plus its unlocks, unlocks the redoubt and bunker), starts with a base and two
/// dirigibles, loses when the shift is left to idle, has no audio table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir10Tests
{
    private const string Mission = "dir_10";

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
        Assert.Equal(new[] { "camp", "speakers" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the crest bonus is hidden until seen
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Contains(m.Host.Timers, t => t.Id == "hunt");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d10.radio.dirigible");
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("dir_11", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "dir_redoubt", "dir_bunker" }, m.Def.UnlocksOnWin);
        MissionSession prev = MissionSession.Create(TestData.DataDir, "dir_03");
        Assert.Equal(prev.Def.StartsWith.Concat(prev.Def.UnlocksOnWin).OrderBy(x => x, StringComparer.Ordinal), m.Def.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Empty(m.Def.StartsWith.Intersect(m.Def.UnlocksOnWin));
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("dir_shaft"));
        Assert.Equal(2, bot.Count("dir_dirigible"));
        Assert.Equal(0, bot.Count("dir_agitprop"));
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(1000);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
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
    public void A_bot_breaks_the_band_recovers_the_speakers_and_wins(int tier)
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
