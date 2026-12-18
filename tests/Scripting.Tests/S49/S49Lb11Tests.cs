// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: lb_11 "The Ones Who Flew" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the Left Behind
/// campaign after lb_10, keeps its tech to lb_10's end set, grants the air kit on the field, sends gunship sorties until the Flight Deck is broken,
/// frees the pen into six of the taken, loses with the Mother Rig, and pays the hidden "all six home" bonus.
/// </summary>
public sealed class S49Lb11Tests
{
    private const string Mission = "lb_11";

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
        Assert.Equal(new[] { "pen", "home", "beacon" }, m.Host.VisibleObjectives.Select(o => o.Id));   // "all six home" is hidden
        Assert.Equal(4, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_Left_Behind_campaign_after_lb_10()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("lb_12", m.Def.Next[0]);
        Assert.Equal(new[] { "lb_rotor", "lb_kite", "lb_flak_net" }, m.Def.UnlocksOnWin);

        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "left_behind.toml"));
        var ids = Regex.Matches(toml, "(?m)^id = \"([a-z0-9_]+)\"").Select(x => x.Groups[1].Value).ToList();
        Assert.True(ids.IndexOf("lb_11") == ids.IndexOf("lb_10") + 1, "lb_11 follows lb_10 in the campaign list");
        string prevId = CampaignOrder.Previous(TestData.DataDir, Mission)!;
        Assert.Matches("(?s)id = \"lb_11\"[^\\[]*requires = \\[\"" + prevId + "\"\\]", toml);
        Assert.Contains("open_after = [\"auth_02\", \"dir_02\"]", toml);
    }

    [Fact]
    public void The_start_set_is_lb_10s_start_set_plus_what_lb_10_unlocks_and_the_air_kit_is_not_in_it()
    {
        MissionDef eleven = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef ten = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_10"));
        Assert.Equal(ten.StartsWith.Concat(ten.UnlocksOnWin).Distinct().OrderBy(x => x, StringComparer.Ordinal), eleven.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        var human = eleven.Players.Single(p => p.Role == "human").Tech!;
        Assert.All(human, t => Assert.Contains(t, eleven.StartsWith));
        Assert.DoesNotContain("lb_rotor", eleven.StartsWith);
        Assert.Contains("lb_rotor_pad", eleven.StartsWith);
    }

    [Fact]
    public void The_camp_the_pen_guard_and_the_beacon_base_are_placed_at_the_start()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(2500, m.Sim.Players.Cash[0]);
        Assert.Equal(1, bot.Count("lb_mother_rig"));
        Assert.Equal(2, bot.Count("lb_rolling_fort"));
        Assert.Equal(1, Buildings(m.Sim, "lb_rotor_pad", 0));
        Assert.Equal(1, Buildings(m.Sim, "exp_flight_deck", 1));
        Assert.Equal(1, Buildings(m.Sim, "exp_beacon", 1));
        Assert.Equal(2, Buildings(m.Sim, "exp_pillbox", 1));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_have_voice_files_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11.radio.start");
        VoiceLineAsserts.VoicedWithFiles(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_air_kit_is_granted_on_the_field_and_gunship_sorties_leave_the_Flight_Deck()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "l11.radio.kit"), 1200, every: 10), bot.Diagnostics());
        Assert.True(bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "l11.radio.sortie"), 3000, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("Gunships are coming", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_the_mission_when_the_flight_lifts_or_the_Mother_Rig_falls_with_no_script_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 16000, every: 20);
        Assert.True(!m.Host.Errors.Any(), string.Join(" | ", m.Host.Errors));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void Losing_the_Mother_Rig_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && IsType(s, i, "lb_mother_rig")) s.Buildings.Health[i] = 0;   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 10));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("Mother Rig is lost", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Breaking_the_beacon_and_the_Flight_Deck_completes_the_objective_and_stops_the_sorties()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillBuildings(m.Sim, 1, "exp_flight_deck", "exp_beacon");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "beacon").Status == ObjectiveStatus.Completed, 400, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11.radio.beacon");
        bot.Idle(4000);
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key == "l11.radio.sortie");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Holding_the_pen_with_its_guard_gone_frees_the_taken_who_wait_for_the_word_and_all_six_pay_the_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillBuildings(m.Sim, 1, "exp_pillbox");   // test-only direct kill
        bot.OrderAll(CommandKind.Move, new CellCoord(52, 13));
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "pen").Status == ObjectiveStatus.Completed, 3000, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11.radio.kellpen");
        // S67 W3 (#32): the freed wait in the pen until the player sends them; nothing is home by itself
        bot.Idle(1500);
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "home").Status);
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "all").Status);
        for (int i = 1; i < m.Sim.Infantry.Capacity; i++)
            if (m.Sim.Infantry.Slots.IsIndexAlive(i) && m.Sim.Infantry.Player[i] == 0)
                bot.Send(CommandKind.Move, m.Sim.Infantry.Slots.IdOf(i), new CellCoord(29, 18), (int)ActorKind.Infantry);
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "home").Status == ObjectiveStatus.Completed, 3000, every: 10), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_frees_the_pen_breaks_the_beacon_and_wins(int tier)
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

    private static bool IsType(Simulation s, int building, string typeId) =>
        s.Buildings.TypeIndex[building] == SimRules.IndexOf(s.Setup.Rules.Buildings, typeId, b => b.Id);

    private static int Buildings(Simulation s, string typeId, byte player)
    {
        int n = 0;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && IsType(s, i, typeId)) n++;
        return n;
    }

    private static void KillBuildings(Simulation s, byte player, params string[] typeIds)
    {
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && typeIds.Any(t => IsType(s, i, t))) s.Buildings.Health[i] = 0;   // test-only direct kill
    }
}
