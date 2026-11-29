// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: lb_12 "The Second Drift" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the Left Behind
/// campaign before lb_04, keeps its tech to lb_03's end set plus lb_11's gifts, completes "seed" only for a shot over the anchorage, loses with the
/// Drift or the Mother Rig, wins by its bot walk, and pays the hidden "dark" bonus only for eyes broken while the dust holds.
/// </summary>
public sealed class S49Lb12Tests
{
    private const string Mission = "lb_12";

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
        Assert.Equal(new[] { "seed", "eyes" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the dark bonus is hidden
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
    }

    [Fact]
    public void The_mission_is_wired_into_the_Left_Behind_campaign_before_lb_04()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("lb_04", m.Def.Next[0]);
        Assert.Equal(new[] { "lb_second_drift", "lb_up_grapple" }, m.Def.UnlocksOnWin);

        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "left_behind.toml"));
        var ids = Regex.Matches(toml, "(?m)^id = \"([a-z0-9_]+)\"").Select(x => x.Groups[1].Value).ToList();
        Assert.True(ids.IndexOf("lb_12") == ids.IndexOf("lb_04") - 1, "lb_12 is right before the finale in the campaign list");
        Assert.Matches("(?s)id = \"lb_04\"[^\\[]*requires = \\[\"lb_12\"\\]", toml);
        Assert.Contains("open_after = [\"auth_02\", \"dir_02\"]", toml);
    }

    [Fact]
    public void The_start_set_is_lb_03s_plus_what_lb_03_unlocks_plus_lb_11s_gifts_and_has_no_Second_Drift_to_build()
    {
        MissionDef twelve = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef three = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_03"));
        var expected = three.StartsWith.Concat(three.UnlocksOnWin).Concat(new[] { "lb_up_scrap_plate", "lb_rotor", "lb_kite", "lb_flak_net" }).Distinct()
            .OrderBy(x => x, StringComparer.Ordinal);
        Assert.Equal(expected, twelve.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        var human = twelve.Players.Single(p => p.Role == "human").Tech!;
        Assert.All(human, t => Assert.Contains(t, twelve.StartsWith));
        Assert.DoesNotContain("lb_second_drift", twelve.StartsWith);   // this mission pays it out
        Assert.Contains("lb_rotor", twelve.StartsWith);
    }

    [Fact]
    public void The_camp_has_one_Drift_and_the_anchorage_has_its_eyes()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(2500, m.Sim.Players.Cash[0]);
        Assert.Equal(1, bot.Count("lb_mother_rig"));
        Assert.Equal(1, Buildings(m.Sim, "lb_second_drift", 0));
        Assert.Equal(1, Buildings(m.Sim, "exp_anchorage", 1));
        Assert.Equal(1, Buildings(m.Sim, "exp_plotting_room", 1));
        Assert.Equal(2, Buildings(m.Sim, "exp_picket", 1));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l12.radio.tindall");
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_the_mission_with_no_script_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 17000, every: 20);
        Assert.Empty(m.Host.Errors);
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
    public void Losing_the_Drift_before_it_fires_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillBuildings(m.Sim, 0, "lb_second_drift");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 10));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "seed").Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("lost before it fired", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void A_shot_on_empty_ground_is_wasted_and_a_shot_on_the_anchorage_seeds_the_storm()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Sim.CanFireSuperweapon(0, DriftId(m.Sim), new CellCoord(20, 40)), 12000, every: 20), "the Drift charges");
        bot.Send(CommandKind.Special, DriftId(m.Sim), new CellCoord(20, 40), 0);
        bot.Idle(5);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("empty ground", StringComparison.Ordinal));
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "seed").Status);
        Assert.False(m.Sim.CanFireSuperweapon(0, DriftId(m.Sim), new CellCoord(49, 87)));   // recharging
        Assert.True(bot.RunUntil(() => m.Sim.CanFireSuperweapon(0, DriftId(m.Sim), new CellCoord(49, 87)), m.Sim.Tick + 12000, every: 20), "the Drift charges again");
        bot.Send(CommandKind.Special, DriftId(m.Sim), new CellCoord(49, 87), 0);
        bot.Idle(5);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "seed").Status);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l12.radio.shot");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Eyes_broken_before_the_shot_complete_the_eyes_but_not_the_dark_bonus_and_the_win_waits_for_the_shot()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillBuildings(m.Sim, 1, "exp_plotting_room", "exp_picket");   // test-only direct kill
        bot.Idle(60);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "eyes").Status);
        Assert.DoesNotContain(m.Host.VisibleObjectives, o => o.Id == "dark");
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Eyes_broken_under_the_dust_pay_the_hidden_dark_bonus_and_the_mission_is_won()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Sim.CanFireSuperweapon(0, DriftId(m.Sim), new CellCoord(49, 87)), 12000, every: 20), "the Drift charges");
        bot.Send(CommandKind.Special, DriftId(m.Sim), new CellCoord(49, 87), 0);
        bot.Idle(5);
        int cash = m.Sim.Players.Cash[0];
        KillBuildings(m.Sim, 1, "exp_plotting_room", "exp_picket");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome == MissionOutcome.Won, m.Sim.Tick + 400, every: 10), bot.Diagnostics());
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "dark").Status);
        Assert.Contains(m.Host.VisibleObjectives, o => o.Id == "dark");
        Assert.True(m.Sim.Players.Cash[0] >= cash + 500);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_fleet_arriving_with_its_eyes_open_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Sim.CanFireSuperweapon(0, DriftId(m.Sim), new CellCoord(49, 87)), 12000, every: 20), "the Drift charges");
        bot.Send(CommandKind.Special, DriftId(m.Sim), new CellCoord(49, 87), 0);   // seed done, eyes open
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 17000, every: 20));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("eyes open", StringComparison.Ordinal) || x.Text.Contains("Mother Rig is lost", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_fires_the_Drift_breaks_the_eyes_and_wins(int tier)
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

    private static EntityId DriftId(Simulation s)
    {
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && IsType(s, i, "lb_second_drift")) return s.Buildings.Slots.IdOf(i);
        return default;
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
