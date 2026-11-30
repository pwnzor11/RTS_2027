// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): exp_08b "Listen", the alternative to exp_08, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up as designed, its tech lists
/// equal exp_08's, the lose conditions fire, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Exp08bTests
{
    private const string Mission = "exp_08b";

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
        Assert.Equal(new[] { "plateau", "seize", "listen" }, m.Host.VisibleObjectives.Select(o => o.Id));
        Assert.Equal(2, m.Host.Timers.Count);   // the cells and the first relief column
    }

    [Fact]
    public void The_alternative_shares_exp_08s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "exp_08"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("exp_09", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        // the human kit is exp_08's plus the mission-only Pioneer
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech!.Append("exp_pioneer"), b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // it ends on the listening count (D-289)
        Assert.False(string.IsNullOrWhiteSpace(b.ChoiceLabel));
        Assert.False(string.IsNullOrWhiteSpace(a.ChoiceLabel));
    }

    [Fact]
    public void The_party_and_the_mast_are_placed_as_in_exp_08()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.Equal(5, bot.Count("exp_glide_tank"));
        Assert.Equal(1, bot.Count("exp_survey_hover"));
        Assert.Equal(1, CountOf(m.Sim, 2, "dir_mast"));   // neutral until a Pioneer takes it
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
    public void Idling_loses_when_the_cells_run_dry()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 11000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void Destroying_the_mast_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int mast = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_mast", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 2 && s.Buildings.TypeIndex[i] == mast) s.Buildings.Health[i] = 0;
        bot.Idle(5);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "seize").Status);
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_clears_the_plateau_holds_the_pad_through_the_count_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_mast_is_seized_the_columns_come_and_the_win_line_is_spoken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e8b.radio.seized");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e8b.radio.counter");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e8b.radio.win");
        Assert.All(new[] { "plateau", "seize", "listen" }, id => Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == id).Status));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Tiers_1_and_5_run_cleanly_and_the_walk_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }
}
