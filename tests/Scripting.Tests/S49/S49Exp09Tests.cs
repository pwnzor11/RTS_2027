// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave A: exp_09 "Kell's Flight" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, starts with Kell's flight and fourteen stranded
/// people, loses explicitly when the weather window closes or the group or the flight is lost, keeps its allow-list, has no audio table (text only), and its scripted bot walk wins.
/// </summary>
public sealed class S49Exp09Tests
{
    private const string Mission = "exp_09";

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void The_script_runs_for_four_hundred_ticks_at_every_tier_without_errors(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        new MissionBot(m).Idle(400);   // the first band is sent at tick 450
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Equal(new[] { "reach", "lift" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the camp bonus is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "window");
        Assert.True(m.Sim.Players.KeepAlive[1]);
        Assert.True(m.Sim.Players.KeepAlive[2]);
    }

    /// <summary>D-422 (S67): the lift needs the escort. The Skyhooks alone (the Gunships and Jets lost at the start) cannot carry twelve home at tiers 1-3.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_lift_without_the_gunships_and_jets_does_not_win_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Simulation s = m.Sim;
        int gun = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_gunship", v => v.Id);
        int jet = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_jet", v => v.Id);
        int killed = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && (s.Units.TypeIndex[i] == gun || s.Units.TypeIndex[i] == jet)) { s.Units.Health[i] = 0; killed++; }
        Assert.Equal(6, killed);   // four Gunships and two Jets
        WalkResult r = CampaignWalks.Play(Mission, tier, m);
        Assert.Empty(r.Errors);
        Assert.False(r.Won, r.Diagnostics);
    }

    /// <summary>D-422 (S67): an idle player does not win exp_09 at tiers 1-3 (nothing flies by itself; the weather window closes).</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void An_idle_player_does_not_win_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 6000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("exp_03", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "exp_gunship", "exp_sam", "exp_skyhook" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(3, bot.Count("exp_skyhook"));
        Assert.Equal(4, bot.Count("exp_gunship"));
        Assert.Equal(2, bot.Count("exp_jet"));
        Assert.Equal(1, bot.Count("exp_flight_deck"));
        bot.Idle(2);   // the script's OnInit places the stranded group
        Assert.Equal(14, bot.Count("exp_pioneer"));
    }

    [Fact]
    public void The_allow_list_is_exp_02_plus_its_unlocks_and_the_air_kit_is_the_reward()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_quay", "exp_landing_craft", "exp_launch", "exp_shipyard", "exp_destroyer", "exp_sparker", "exp_minelayer", "exp_picket", "exp_flight_deck", "exp_jet", "exp_plotting_room" })
            Assert.Contains(id, allow);
        foreach (string id in new[] { "exp_gunship", "exp_sam", "exp_skyhook", "exp_core_hall", "exp_carrier" }) Assert.DoesNotContain(id, allow);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_briefing_and_the_radio_hint_the_secret_but_never_state_it()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        string text = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", Mission, "briefing.md")) + File.ReadAllText(Path.Combine(TestData.DataDir, "missions", Mission, "locale.toml"));
        Assert.DoesNotContain("manifest", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", text, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(m.Def.Locale.Warnings);
    }

    [Fact]
    public void Idling_loses_when_the_weather_window_closes()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 8000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "lift").Status);
    }

    [Fact]
    public void Losing_the_whole_flight_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) s.Infantry.Health[i] = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_the_stranded_group_loses_even_with_the_flight_intact()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int killed = 0;
        for (int i = 1; i < s.Infantry.Capacity && killed < 3; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) { s.Infantry.Health[i] = 0; killed++; }   // 11 left: fewer than the twelve that must come home
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 200, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("stranded group"));
    }

    /// <summary>PT-25: the pocket objective waits for a Skyhook; the stranded pioneers stand in the pocket from tick 0.</summary>
    [Fact]
    public void The_pocket_objective_completes_when_a_skyhook_gets_there_not_at_the_start()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(60);
        Assert.False(bot.Done("reach"), bot.Diagnostics());

        Simulation s = m.Sim;
        int type = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_skyhook", x => x.Id);
        EntityId hook = default;
        for (int i = 1; i < s.Units.Capacity && hook == default; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == type) hook = s.Units.Slots.IdOf(i);
        Assert.NotEqual(default, hook);
        bot.Send(CommandKind.Move, hook, new CellCoord(71, 58), (int)ActorKind.Vehicle);
        Assert.True(bot.RunUntil(() => bot.Done("reach"), 6000, every: 10), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_flies_the_group_out_before_the_window_closes(int tier)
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
}
