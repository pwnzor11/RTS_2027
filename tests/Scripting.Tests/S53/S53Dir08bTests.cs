// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): dir_08b "The Order Carried Out", the alternative to dir_08, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up
/// as designed, its tech lists equal dir_08's, the lose conditions fire, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Dir08bTests
{
    private const string Mission = "dir_08b";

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
        Assert.Equal(new[] { "order", "shaft" }, m.Host.VisibleObjectives.Select(o => o.Id));
        Assert.Single(m.Host.Timers);   // the order clock
    }

    [Fact]
    public void The_alternative_shares_dir_08s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "dir_08"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("dir_09", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // the lead sets pars after the sweep
    }

    [Fact]
    public void The_shift_has_a_base_and_the_battalion_has_a_dug_in_yard()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("dir_shaft"));
        Assert.Equal(2, CountOf(m.Sim, 1, "dir_reactor_vent"));
        Assert.Equal(1, CountOf(m.Sim, 1, "dir_muster_hatch"));
        Assert.True(CountOf(m.Sim, 1, "dir_pillbox") >= 2);
    }

    private static int CountOf(Simulation s, byte player, string buildingId)
    {
        int idx = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, buildingId, b => b.Id);
        int n = 0;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && s.Buildings.TypeIndex[i] == idx) n++;
        return n;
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
    public void Idling_loses_when_the_order_clock_runs_out_or_the_battalion_comes_for_the_shaft()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 24200, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void Losing_the_shaft_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int shaft = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_shaft", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == shaft) s.Buildings.Health[i] = 0;
        bot.Idle(5);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "shaft").Status);
    }

    [Fact]
    public void The_sortie_comes_at_the_shaft()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        new MissionBot(m).Idle(4900);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8b.radio.sortie");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8b.radio.sighted");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_builds_a_shift_marches_south_and_carries_out_the_order(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_runners_break_and_the_win_line_is_spoken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8b.radio.ran");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d8b.radio.win");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "order").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "shaft").Status);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);   // D-349: tier 5 still wins the walk
    }
}
