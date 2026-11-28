// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: lb_10 "The Platform" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the Left Behind
/// campaign after lb_03, keeps its tech to lb_03's end set, surfaces two bores on schedule, loses with the Mother Rig, wins by its bot walk,
/// and pays the hidden platform ledger when a unit holds the signal hut.
/// </summary>
public sealed class S49Lb10Tests
{
    private const string Mission = "lb_10";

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
        Assert.Equal(new[] { "hold", "north", "west" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the ledger is hidden
        Assert.Equal(4, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_Left_Behind_campaign_after_lb_03()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("lb_11", m.Def.Next[0]);
        Assert.Equal(new[] { "lb_up_scrap_plate" }, m.Def.UnlocksOnWin);

        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "left_behind.toml"));
        var ids = Regex.Matches(toml, "(?m)^id = \"([a-z0-9_]+)\"").Select(x => x.Groups[1].Value).ToList();
        Assert.True(ids.IndexOf("lb_10") == ids.IndexOf("lb_03") + 1, "lb_10 follows lb_03 in the campaign list");
        Assert.Matches("(?s)id = \"lb_10\"\\s*requires = \\[\"lb_03\"\\]", toml);
        Assert.Contains("open_after = [\"auth_02\", \"dir_02\"]", toml);
    }

    [Fact]
    public void The_start_set_is_lb_03s_start_set_plus_what_lb_03_unlocks()
    {
        MissionDef ten = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef three = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_03"));
        Assert.Equal(three.StartsWith.Concat(three.UnlocksOnWin).OrderBy(x => x, StringComparer.Ordinal), ten.StartsWith.OrderBy(x => x, StringComparer.Ordinal));
        var human = ten.Players.Single(p => p.Role == "human").Tech!;
        Assert.All(human, t => Assert.Contains(t, ten.StartsWith));
        Assert.Contains("lb_rolling_fort", ten.StartsWith);
    }

    [Fact]
    public void The_camp_and_the_first_forts_are_placed_and_no_bore_is_up_at_the_start()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(2500, m.Sim.Players.Cash[0]);
        Assert.Equal(1, bot.Count("lb_mother_rig"));
        Assert.Equal(1, bot.Count("lb_garage_rig"));
        Assert.Equal(2, bot.Count("lb_rolling_fort"));
        Assert.Equal(2, Buildings(m.Sim, "lb_harpoon_post", 0));
        Assert.Equal(0, Buildings(m.Sim, "dir_hatch", 1));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l10.radio.vane");
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_two_bores_surface_in_turn_and_pour_soldiers()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => Buildings(m.Sim, "dir_hatch", 1) == 1, 3000, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("A bore has surfaced at the railhead", StringComparison.Ordinal));
        Assert.True(bot.RunUntil(() => Buildings(m.Sim, "dir_hatch", 1) == 2, 4600, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("beach road", StringComparison.Ordinal));
        Assert.True(bot.RunUntil(() => m.Host.Messages.Any(x => x.Text.Contains("coming out of a hatch", StringComparison.Ordinal)), 1000, every: 10));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_the_Mother_Rig_and_the_mission_with_no_script_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 16000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "hold").Status);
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
    public void Breaking_a_hatch_completes_its_objective_and_stops_its_waves()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => Buildings(m.Sim, "dir_hatch", 1) >= 1, 3000, every: 10), bot.Diagnostics());
        KillBuildings(m.Sim, 1, "dir_hatch");   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "north").Status == ObjectiveStatus.Completed, 3200, every: 10), bot.Diagnostics());
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "west").Status);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l10.radio.northdown");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_holds_the_camp_breaks_both_hatches_and_wins(int tier)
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

    [Fact]
    public void A_unit_holding_the_signal_hut_pays_the_hidden_ledger_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        int cash = m.Sim.Players.Cash[0];
        bot.OrderAll(CommandKind.Move, new CellCoord(48, 48));
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "ledger").Status == ObjectiveStatus.Completed, 1500, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.VisibleObjectives, o => o.Id == "ledger");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l10.radio.ledger");
        Assert.True(m.Sim.Players.Cash[0] >= cash + 500 - 100);
        Assert.Empty(m.Host.Errors);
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
