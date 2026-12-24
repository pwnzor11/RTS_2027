// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 (C-12 wave A): auth_08 "Shaft Four" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up
/// as designed, the lose conditions fire, the allow-list holds, and its scripted bot walk wins.
/// </summary>
public sealed class S49Auth08Tests
{
    private const string Mission = "auth_08";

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
        Assert.Equal(new[] { "heads", "hoist", "yard" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the pump house bonus stays hidden until the shaft ground is entered
        Assert.Single(m.Host.Timers);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("authority", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("auth_09", m.Def.Next[0]);
        Assert.Equal("rustbelt_mill.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "auth_blockhouse", "auth_foam_truck", "auth_up_sodium_lamps", "auth_flak_halftrack" }, m.Def.UnlocksOnWin);   // Q5 (b): the reward upgrade is granted on win
        Assert.Contains("auth_seismic_mortar", m.Def.StartsWith);   // auth_07's unlock carries over
        MissionDef prev = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "auth_07"));
        Assert.Equal(prev.StartsWith.Concat(prev.UnlocksOnWin).OrderBy(x => x, StringComparer.Ordinal), m.Def.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("auth_conyard"));
        Assert.Equal(1, bot.Count("auth_factory"));
        int hatch = Rts.Sim.Rules.SimRules.IndexOf(m.Sim.Setup.Rules.Buildings, "dir_hatch", b => b.Id);
        int heads = 0;
        for (int i = 1; i < m.Sim.Buildings.Capacity; i++)
            if (m.Sim.Buildings.Slots.IsIndexAlive(i) && m.Sim.Buildings.Player[i] == 1 && m.Sim.Buildings.TypeIndex[i] == hatch) heads++;
        Assert.Equal(3, heads);   // the three tunnel heads exist
    }

    [Fact]
    public void The_allow_list_is_the_carry_over_plus_the_mission_kit()
    {
        MissionDef d = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        var allow = new HashSet<string>(d.StartsWith);
        foreach (string t in d.Players.Single(p => p.Role == "human").Tech ?? Array.Empty<string>()) allow.Add(t);
        foreach (string id in d.UnlocksOnWin.Where(x => !CampaignOrder.Rewards.Values.Contains(x) && x != "auth_flak_halftrack"))   // s71: the Flak Half-track comes with the win
             Assert.Contains(id, allow);   // the kit it unlocks is buildable in it (reward upgrades are gated, Q5 b)
        Assert.All(d.StartsWith, id => Assert.DoesNotContain(id, d.UnlocksOnWin));
        Assert.DoesNotContain("auth_airfield", allow);
    }

    [Fact]
    public void Voice_lines_have_voice_files_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        VoiceLineAsserts.VoicedWithFiles(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_shift_changes()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 16200, every: 20);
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

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_builds_an_army_and_breaks_shaft_four_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_moles_surface_and_the_win_line_is_spoken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8.radio.win");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "heads").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "hoist").Status);
    }

    [Fact]
    public void Idling_lets_the_moles_surface_behind_the_lines()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        new MissionBot(m).Idle(4600);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8.radio.moles1");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }
}
