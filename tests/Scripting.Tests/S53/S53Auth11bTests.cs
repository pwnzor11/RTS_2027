// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): auth_11b "Strike the Device", the alternative to auth_11, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set
/// up as designed, its tech lists equal auth_11's, the lose conditions fire, and its scripted bot walk wins at tiers 3 and 5.
/// </summary>
public sealed class S53Auth11bTests
{
    private const string Mission = "auth_11b";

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
        Assert.Equal(new[] { "w", "c", "e" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the drawings bonus stays hidden until found
        Assert.Single(m.Host.Timers);   // the closing clock
    }

    [Fact]
    public void The_alternative_shares_auth_11s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "auth_11"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("auth_12", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(240, b.ParSeconds);   // S54: par from sweep sw54 (D-289)
    }

    [Fact]
    public void The_column_and_the_three_batteries_exist()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("auth_conyard"));
        Assert.Equal(2, bot.Count("auth_engineer"));
        Assert.Equal(6, CountOf(m.Sim, 1, "dir_rocket_nest"));
        Assert.Equal(3, CountOf(m.Sim, 1, "dir_pillbox"));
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
    public void Idling_loses_when_the_closing_clock_runs_out()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 5000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void Idling_lets_the_relief_come()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        new MissionBot(m).Idle(2600);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a11b.radio.thrall");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Destroying_every_battery_structure_wins()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        int nest = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_rocket_nest", b => b.Id);
        int box = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_pillbox", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && (s.Buildings.TypeIndex[i] == nest || s.Buildings.TypeIndex[i] == box)) s.Buildings.Health[i] = 0;
        bot.Idle(10);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a11b.radio.win");
    }

    [Fact]
    public void Losing_dray_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.Position[i].Equals(LeptonCoord.CenterOf(new CellCoord(49, 10)))) s.Infantry.Health[i] = 0;
        bot.Idle(10);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void A_bot_leads_the_column_through_the_three_batteries_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }
}
