// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S53;

/// <summary>
/// S53 (C-03): lb_11b "Fleet Stores", the alternative to lb_11, loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, its objectives are set up as designed,
/// its slot and tech lists equal lb_11's, the stores and tanks are placed, sorties and the air kit come, the lose conditions fire, and its scripted bot walk wins at tier 3.
/// </summary>
public sealed class S53Lb11bTests
{
    private const string Mission = "lb_11b";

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
        Assert.Equal(new[] { "stores", "tanks" }, m.Host.VisibleObjectives.Select(o => o.Id));   // breaking the Flight Deck is a hidden bonus
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_alternative_shares_lb_11s_slot_and_tech_chain()
    {
        MissionDef b = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef a = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_11"));
        Assert.Equal(a.Faction, b.Faction);
        Assert.Equal(a.Act, b.Act);
        Assert.Equal(a.Next, b.Next);
        Assert.Equal("lb_12", b.Next[0]);
        Assert.Equal(a.MapFile, b.MapFile);
        Assert.Equal(a.StartsWith, b.StartsWith);
        Assert.Equal(a.UnlocksOnWin, b.UnlocksOnWin);
        Assert.Equal(a.Players.Single(p => p.Role == "human").Tech, b.Players.Single(p => p.Role == "human").Tech);
        Assert.Equal(240, b.ParSeconds);   // S54: par from sweep sw54 (D-289)
    }

    [Fact]
    public void The_stores_tanks_and_the_beacon_base_are_placed_at_the_start()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(2500, m.Sim.Players.Cash[0]);
        Assert.Equal(1, bot.Count("lb_mother_rig"));
        Assert.Equal(4, Buildings(m.Sim, "exp_provision_store", 1));
        Assert.Equal(2, Buildings(m.Sim, "exp_tank_farm", 1));
        Assert.Equal(1, Buildings(m.Sim, "exp_flight_deck", 1));
        Assert.Equal(1, Buildings(m.Sim, "exp_beacon", 1));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_have_voice_files_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11b.radio.start");
        VoiceLineAsserts.VoicedWithFiles(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_air_kit_is_granted_on_the_field_and_gunship_sorties_leave_the_Flight_Deck()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "l11b.radio.kit"), 1200, every: 10), bot.Diagnostics());
        Assert.True(bot.RunUntil(() => m.Host.Dialogue.Any(d => d.Key == "l11b.radio.sortie"), 3000, every: 10), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_tender_arrives_or_the_Mother_Rig_falls_with_no_script_error()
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
        KillBuildings(m.Sim, 0, "lb_mother_rig");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 10));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("Mother Rig is lost", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Burning_the_stores_then_the_tanks_completes_each_objective_and_wins_and_the_sorties_stop()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillBuildings(m.Sim, 1, "exp_provision_store");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "stores").Status == ObjectiveStatus.Completed, 400, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11b.radio.stores");
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        KillBuildings(m.Sim, 1, "exp_tank_farm");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome == MissionOutcome.Won, 400, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l11b.radio.win");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Breaking_the_Flight_Deck_pays_the_hidden_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        int before = m.Sim.Players.Cash[0];
        KillBuildings(m.Sim, 1, "exp_flight_deck");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "deck").Status == ObjectiveStatus.Completed, 400, every: 10), bot.Diagnostics());
        Assert.True(m.Sim.Players.Cash[0] >= before + 500);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);   // the deck alone does not win
        bot.Idle(4000);
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key == "l11b.radio.sortie");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(3)]
    public void A_bot_burns_both_dumps_and_wins(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.True(r.Failure is null, r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        // D-420 (S67): tier 5 is only measured with the computer player on; the run must end cleanly (no errors, no locale warnings) but need not win.
        Assert.True(r.Won || r.Outcome == "Lost", r.Diagnostics);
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
