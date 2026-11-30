// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): lb_08b "Hold the Flat", the alternative to lb_08, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up as designed,
/// its tech lists equal lb_08's, the lose condition fires, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Lb08bTests
{
    private const string Mission = "lb_08b";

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
        Assert.Equal(new[] { "hold" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the loudspeaker bonus stays hidden until the old Kettle's yard is entered
        Assert.Single(m.Host.Timers);   // the next-column clock
    }

    [Fact]
    public void The_alternative_shares_lb_08s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_08"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("lb_09", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // it ends on the columns (D-289)
    }

    [Fact]
    public void The_camp_stays_put_and_the_war_band_is_the_same()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(1, bot.Count("lb_mother_rig"));
        Assert.Equal(1, bot.Count("lb_yard"));
        Assert.Equal(1, bot.Count("lb_still_rig"));
        Assert.Equal(10, bot.Count("lb_slinger"));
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
    public void Losing_the_mother_rig_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int rig = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "lb_mother_rig", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == rig) s.Buildings.Health[i] = 0;
        bot.Idle(120);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "hold").Status);
    }

    [Fact]
    public void Idling_lets_the_columns_come_one_after_another()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        new MissionBot(m).Idle(1400);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l8b.radio.wave1");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_holds_the_ford_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_win_line_is_spoken_and_the_objective_completes()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l8b.radio.wave4");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l8b.radio.win");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "hold").Status);
    }

    [Fact]
    public void Tier_5_runs_cleanly_and_the_walk_still_wins()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
    }
}
