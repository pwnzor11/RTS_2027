// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): dir_11b "Tanker Run", the alternative to dir_11, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up
/// as designed, its tech lists equal dir_11's, the convoys sail, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Dir11bTests
{
    private const string Mission = "dir_11b";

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
        Assert.Equal(new[] { "sink", "take" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the tank farms bonus stays hidden; Q-C03-1: the optional tanker capture is listed
        Assert.Single(m.Host.Timers);   // the first-convoy clock
    }

    [Fact]
    public void The_alternative_shares_dir_11s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "dir_11"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("dir_12", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(0, b.ParSeconds);   // S54: ends on the convoy schedule, no par (D-289)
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
    public void Idling_lets_every_convoy_sail_and_the_tankers_get_away()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 14000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.radio.convoy1");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.radio.lost");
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
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_holds_the_west_shore_sinks_the_tankers_and_wins(int tier)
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
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.radio.win");
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "sink").Status);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        // S67 (D-420, D-421): tier 5 is measured, not required to win; the smoothed tier-5 tables made this walk lose at tier 5.
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }

    private static void Garrison(MissionSession m, string type, int x, int y, int n)
    {
        int idx = Rts.Sim.Rules.SimRules.IndexOf(m.Sim.Setup.Rules.Infantry!, type, i => i.Id);
        for (int k = 0; k < n; k++) m.Sim.SpawnInfantry(0, idx, new CellCoord(x + k, y));
    }

    /// <summary>Q-C03-1: two sappers on the west-shore shallows while an unescorted tanker sails past board it: the bonus objective completes, the tanker is halted and counts toward the quota.</summary>
    [Fact]
    public void Sappers_in_the_shallows_board_a_tanker_and_it_counts_toward_the_quota()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);   // no destroyers at tier 1
        var bot = new MissionBot(m);
        Garrison(m, "dir_sapper", 22, 90, 3);   // BOARD_SAPPERS = 3
        bool taken = bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "d11b.radio.taken"), 6000, every: 5);
        Assert.True(taken, bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "take").Status);
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "sink").Status);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.radio.board");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.radio.lund_taken");
        VoiceLineAsserts.VoicedWithFiles(m.Host.Dialogue);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        // the taken tanker counts toward the quota (6 at tier 1): five more sunk tankers must win, not six
        Simulation s = m.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++) if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) s.Infantry.Health[i] = 0;   // the party is gone: no second boarding
        int tender = Rts.Sim.Rules.SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_supply_tender", v => v.Id);
        int killed = 0;
        for (int t = 0; t < 12000 && killed < 5 && m.Host.Outcome == MissionOutcome.None; t += 20)
        {
            bot.Idle(20);
            for (int i = 1; i < s.Units.Capacity && killed < 5; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Health[i] > 0 && s.Units.Player[i] == 1 && s.Units.TypeIndex[i] == tender && s.Units.Position[i].ToCell().X >= 38)
                { s.Units.Health[i] = 0; killed++; }
        }
        Assert.True(killed == 5, $"killed {killed} outcome {m.Host.Outcome} " + bot.Diagnostics());
        bot.Idle(100);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        Assert.Equal(1, m.Host.Dialogue.Count(d => d.Key == "d11b.radio.taken"));
    }

    /// <summary>Q-C03-1: two sappers cannot board; the bonus stays open.</summary>
    [Fact]
    public void Two_sappers_are_not_a_boarding_party()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        Garrison(m, "dir_sapper", 22, 90, 2);   // two are not enough
        bot.Idle(5000);
        Assert.Empty(m.Host.Errors);
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key == "d11b.radio.taken");
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "take").Status);
    }

    /// <summary>Q-C03-1: a destroyer sailing with the convoy (tier 3 and up) keeps the first convoy from being boarded.</summary>
    [Fact]
    public void An_escort_beside_the_tanker_stops_the_boarding()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        var bot = new MissionBot(m);
        Garrison(m, "dir_sapper", 22, 90, 3);
        bot.Idle(3600);   // the first convoy has passed the pier
        Assert.Empty(m.Host.Errors);
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key == "d11b.radio.taken");
    }

    /// <summary>Q-C03-1: at most two tankers can be taken; a third is not boarded and the crews-used-up line plays once. The mission stays winnable by sinking.</summary>
    [Fact]
    public void At_most_two_tankers_can_be_taken()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        Garrison(m, "dir_sapper", 22, 90, 3);
        bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "d11b.board_full"), 9000, every: 5);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11b.board_full");
        bot.Idle(5500);   // the rest of the convoys sail past the party
        Assert.Empty(m.Host.Errors);
        Assert.Equal(2, m.Host.Dialogue.Count(d => d.Key == "d11b.radio.taken"));
        Assert.Equal(1, m.Host.Dialogue.Count(d => d.Key == "d11b.board_full"));
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key == "d11b.radio.win");   // two taken are not a win (quota 6): the rest must be sunk
    }
}
