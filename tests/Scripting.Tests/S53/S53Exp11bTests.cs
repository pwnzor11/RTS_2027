// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): exp_11b "The Homeward Half", the alternative to exp_11, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up as designed,
/// its tech lists equal exp_11's, the lose conditions fire, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Exp11bTests
{
    private const string Mission = "exp_11b";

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
        Assert.Equal(new[] { "home", "hold" }, m.Host.VisibleObjectives.Select(o => o.Id));   // "all three home" is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "castoff");
        Assert.Contains(m.Host.Timers, t => t.Id == "spent");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    /// <summary>D-422 (S67): an idle player does not win exp_11b at tiers 1-3; the raid must be fought (the pre-placed SAM Mounts alone do not hold it).</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void An_idle_player_does_not_win_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 11500, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void The_alternative_shares_exp_11s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "exp_11"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("exp_12", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // it ends on a clock (D-289)
    }

    [Fact]
    public void Six_tankers_and_the_advance_base_stand_at_the_start()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("exp_landing_depot"));
        Assert.Equal(6, bot.Count("exp_supply_tender"));
        Assert.Equal(6, bot.Count("exp_sam"));   // exp_11's four and two more at the south end of the beach, over against the lane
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

    private static void Kill(MissionSession m, int count, int skip)
    {
        Simulation s = m.Sim;
        int tender = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_supply_tender", v => v.Id);
        int seen = 0, killed = 0;
        for (int i = 1; i < s.Units.Capacity && killed < count; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == tender)
            {
                if (seen++ < skip) continue;
                s.Units.Health[i] = 0;
                killed++;
            }
    }

    [Fact]
    public void Losing_the_depot_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int depotType = SimRules.IndexOf(s.Setup.Rules.Buildings, "exp_landing_depot", v => v.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == depotType) s.Buildings.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_two_homeward_tankers_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Kill(m, 2, 0);   // slots follow the placement order: the first two are the southern (homeward) tankers
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("homeward"));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_two_staying_tankers_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Kill(m, 2, 3);   // the last three placed are the staying tankers
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("stayed"));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_one_tanker_of_each_half_does_not_lose()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Kill(m, 1, 0);
        Kill(m, 1, 4);
        bot.Idle(200);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    // Tier 5 is probed in Tier_5_runs_cleanly; its fixed seed is stepped as the walk allows (D-349).
    public void A_bot_covers_the_lane_and_the_anchorage_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_raids_come_the_tankers_cast_off_and_the_win_line_is_spoken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e11b.radio.win");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e11b.radio.castoff");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e11b.radio.raid2");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "home").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "hold").Status);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
    }
}
