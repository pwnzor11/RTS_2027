// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave B: exp_11 "The Recall" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, starts with the advance base and four tankers,
/// loses explicitly when the depot or two tankers fall, keeps its allow-list, has no audio table (text only), and its scripted walk wins.
/// </summary>
public sealed class S49Exp11Tests
{
    private const string Mission = "exp_11";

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
        Assert.Equal(new[] { "hold", "sail" }, m.Host.VisibleObjectives.Select(o => o.Id));   // "lose no tanker" is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "sail");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("exp_12", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "exp_canister_skiff", "exp_gyro", "exp_up_hardened_hulls" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("exp_landing_depot"));
        Assert.Equal(4, bot.Count("exp_supply_tender"));
    }

    [Fact]
    public void The_allow_list_is_the_exp_10_kit_plus_its_unlocks_and_the_reward_is_not_in_it()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_sam", "exp_flight_deck", "exp_jet", "exp_gunship", "exp_core_hall", "exp_barrage_lander", "exp_repair_hover" }) Assert.Contains(id, allow);
        foreach (string id in new[] { "exp_canister_skiff", "exp_gyro" }) Assert.DoesNotContain(id, allow);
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
    public void The_radio_hints_at_the_telex_but_never_states_the_recall()
    {
        string locale = string.Join("\n", File.ReadAllLines(Path.Combine(TestData.DataDir, "missions", Mission, "locale.toml")).Where(l => !l.StartsWith('#'))).ToLowerInvariant();
        string briefing = string.Join("\n", File.ReadAllLines(Path.Combine(TestData.DataDir, "missions", Mission, "briefing.md")).Where(l => !l.StartsWith("RE:"))).ToLowerInvariant();
        Assert.Contains("telex", locale);
        foreach (string word in new[] { "recall", "recalled", "orders from home", "sail home" })
        {
            Assert.DoesNotContain(word, locale);
            Assert.DoesNotContain(word, briefing);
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
    public void Losing_two_tankers_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int tender = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_supply_tender", v => v.Id);
        int killed = 0;
        for (int i = 1; i < s.Units.Capacity && killed < 2; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == tender) { s.Units.Health[i] = 0; killed++; }
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    /// <summary>PT-24 (D-422): an idle player does not hold the anchorage at tiers 1-3; the pre-placed SAM Mounts do not beat every raid.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void An_idle_player_loses_the_anchorage_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 9000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_holds_the_anchorage_and_sees_the_tankers_out(int tier)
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
    }
}
