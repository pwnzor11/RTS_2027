// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave B: exp_12 "The River Mouth" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, keeps its allow-list (the exp_10 kit plus the exp_11
/// unlocks; Guided Shells is the reward), starts as a fleet at sea with the Directorate's cliff guns on the ridge, loses explicitly when the Command Ship dies before the landing,
/// sends the landing craft once the guns are silent, and its scripted bot walk wins.
/// </summary>
public sealed class S49Exp12Tests
{
    private const string Mission = "exp_12";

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
        Assert.Equal(new[] { "guns", "garrison", "beachhead", "hold" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the tenement bonus is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "col1");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("exp_04", m.Def.Next[0]);
        Assert.Equal("ash_reckoning.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "exp_up_guided_shells" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        bot.Idle(2);   // S54 C-03: the second destroyer is created by OnInit (tick 1)
        Assert.Equal(2, bot.Count("exp_cruiser"));
        Assert.Equal(2, bot.Count("exp_destroyer"));
        Assert.Equal(1, bot.Count("exp_command_ship"));
        Assert.Equal(0, bot.Count("exp_landing_depot"));
        Assert.Equal(3, CountOf(m.Sim, 1, "dir_rad_mortar"));   // the cliff guns are part of the map from the first tick
    }

    private static int CountOf(Simulation s, byte player, string buildingId)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Buildings, buildingId, b => b.Id);
        int n = 0;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && s.Buildings.TypeIndex[i] == t) n++;
        return n;
    }

    [Fact]
    public void The_allow_list_is_the_exp_10_kit_plus_the_exp_11_unlocks()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_pile_house", "exp_billet", "exp_cruiser", "exp_destroyer", "exp_landing_craft", "exp_ironbound", "exp_core_hall", "exp_canister_skiff", "exp_gyro", "exp_up_hardened_hulls", "exp_up_veteran_drill" })
            Assert.Contains(id, allow);
        foreach (string id in new[] { "exp_barrage_lander", "exp_repair_hover" }) Assert.Contains(id, allow);   // S53 (D-356): earlier unlocks in play order are in starts_with (a play-through's progress tech set gives them anyway)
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
    public void Losing_the_Command_Ship_before_the_landing_loses()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        int ship = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == ship) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None || s.GameOver, 400, every: 1), bot.Diagnostics());
        Assert.True(s.GameOver);   // the sim or the script ends it, whichever is first
        Assert.Equal(1, s.WinningTeam);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Silencing_the_cliff_guns_sends_the_landing_craft()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        Assert.Equal(0, bot.Count("exp_landing_craft"));
        int t = SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_rad_mortar", b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == t) s.Buildings.Health[i] = 0;
        Assert.True(bot.RunUntilObjective("guns", 200), bot.Diagnostics());
        bot.Idle(20);
        Assert.Equal(2, bot.Count("exp_landing_craft"));
        Assert.Equal(4, bot.Count("exp_ironbound"));
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e12.radio.hhour");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_shells_the_ridge_lands_and_holds_the_beachhead(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, tier, m);
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "guns").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "hold").Status);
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
