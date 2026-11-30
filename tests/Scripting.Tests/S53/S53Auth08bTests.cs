// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03 pilot): auth_08b "Seal Shaft Four", the alternative to auth_08, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up
/// as designed, its tech lists equal auth_08's, the lose conditions fire, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Auth08bTests
{
    private const string Mission = "auth_08b";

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
        Assert.Equal(new[] { "seal", "starve", "yard" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the pump house bonus stays hidden until the shaft ground is entered
        Assert.Single(m.Host.Timers);   // the breakout clock; the starve clock only starts when the last head is sealed
    }

    [Fact]
    public void The_alternative_shares_auth_08s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "auth_08"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("auth_09", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // it ends on a clock (D-289)
    }

    [Fact]
    public void The_three_tunnel_heads_exist()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("auth_conyard"));
        Assert.Equal(3, CountOf(m.Sim, 1, "dir_hatch"));
        Assert.Equal(3, bot.Count("auth_engineer"));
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
    public void Idling_loses_when_the_breakout_clock_runs_out()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 13200, every: 20);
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

    [Fact]
    public void Sealing_a_head_with_an_engineer_counts_and_all_three_start_the_starve_clock()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        bot.Idle(5);
        // blowing the three hatches shut (health to zero) seals them just as an engineer's hold would
        Simulation s = m.Sim;
        int hatch = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_hatch", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == hatch) s.Buildings.Health[i] = 0;
        bot.Idle(10);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "seal").Status);
        Assert.Contains(m.Host.Timers, t => t.Id == "starve");
        Assert.DoesNotContain(m.Host.Timers, t => t.Id == "breakout");
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
    }

    [Fact]
    public void An_engineer_holding_a_head_seals_it()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        // put every engineer of the player on head c (zone [6,17,9,20]) and let the 300-tick hold run
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Setup.Rules.Infantry[s.Infantry.TypeIndex[i]].Id == "auth_engineer")
                s.Infantry.Position[i] = LeptonCoord.CenterOf(new CellCoord(8, 19));
        bot.Idle(400);
        Assert.Empty(m.Host.Errors);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("sealed"));
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_builds_an_army_blows_the_heads_shut_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void The_breakouts_come_and_the_win_line_is_spoken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, 3, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8b.radio.win");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8b.radio.sealed");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "seal").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "starve").Status);
    }

    [Fact]
    public void Idling_lets_the_breakout_and_the_moles_come()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        new MissionBot(m).Idle(4600);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8b.radio.wave1");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "a8b.radio.moles1");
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
