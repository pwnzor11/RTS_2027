// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave A: lb_07 "A Name for the Brigadier" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the
/// Left Behind campaign after lb_02, keeps its tech inside lb_02's end set, loses when the fuel gets through or the war band dies, wins by its bot
/// walk, and pays or fails the hidden envoy bonus.
/// </summary>
public sealed class S49Lb07Tests
{
    private const string Mission = "lb_07";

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
        Assert.Equal(new[] { "fuel" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the envoy bonus is hidden
        Assert.Equal(2, m.Host.Objectives.Count);
        Assert.Single(m.Host.Timers);   // the column's clock starts when the escort appears
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_Left_Behind_campaign_after_lb_02()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("lb_08", m.Def.Next[0]);
        Assert.Equal(new[] { "lb_tow", "lb_up_ash_wraps" }, m.Def.UnlocksOnWin);

        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "left_behind.toml"));
        var ids = Regex.Matches(toml, "(?m)^id = \"([a-z0-9_]+)\"").Select(x => x.Groups[1].Value).ToList();
        Assert.True(ids.IndexOf("lb_07") == ids.IndexOf("lb_02") + 1, "lb_07 follows lb_02 (play position 5)");
        Assert.Matches("(?s)id = \"lb_07\"\\s*requires = \\[\"lb_02\"\\]", toml);
        Assert.Contains("open_after = [\"auth_02\", \"dir_02\"]", toml);   // D-341 Q8: the faction still opens after the same missions
    }

    [Fact]
    public void The_allow_list_is_lb_02_plus_its_unlocks_and_the_human_has_no_base_to_build_from()
    {
        MissionDef seven = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef two = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "lb_02"));
        Assert.Equal(two.StartsWith.Concat(two.UnlocksOnWin).OrderBy(x => x), seven.StartsWith.OrderBy(x => x));
        var human = seven.Players.Single(p => p.Role == "human").Tech!;
        Assert.All(human, t => Assert.Contains(t, seven.StartsWith));
        Assert.DoesNotContain("lb_tow", seven.StartsWith);   // the Tow is this mission's reward
        Assert.Equal(0, seven.Players.Single(p => p.Role == "human").Cash);
    }

    [Fact]
    public void The_war_band_starts_without_a_base_and_the_column_is_not_on_the_map_yet()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(0, bot.Count("lb_mother_rig"));
        Assert.Equal(0, bot.Count("lb_yard"));
        Assert.Equal(8, bot.Count("lb_slinger"));
        Assert.Equal(4, bot.Count("lb_buggy"));
        Assert.Equal(2, bot.Count("lb_harpoon_wagon"));
        Assert.Equal(1, bot.Count("lb_tinker"));
        Assert.Equal(0, Units(m.Sim, "auth_scraper", 1));
        Assert.Equal(0, Units(m.Sim, "auth_carrier", 2));
    }

    [Fact]
    public void The_escort_comes_first_then_the_trucks_with_the_envoy_and_the_tier_sets_the_counts()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(3);
        var bot = new MissionBot(m);
        bot.Idle(320);
        Assert.Equal(1, Units(m.Sim, "auth_jeep", 1));
        Assert.Equal(0, Units(m.Sim, "auth_scraper", 1));
        Assert.Equal(0, Units(m.Sim, "auth_carrier", 2));
        bot.Idle(500);
        Assert.Equal(4, Units(m.Sim, "auth_scraper", 1));
        Assert.Equal(1, Units(m.Sim, "auth_carrier", 2));
        Assert.Equal(0, Units(m.Sim, "auth_carrier", 1));   // the envoy belongs to its own neutral player, not to the road service
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(900);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l7.radio.wren");
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_fuel_reaches_the_west_line()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(320);
        KillEscort(m.Sim);   // test-only: the escort would wipe an idle war band first; only the trucks run the road
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 4000, every: 20), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "fuel").Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("reached the west line", StringComparison.Ordinal));
    }

    [Fact]
    public void Losing_the_whole_war_band_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillAll(m.Sim, 0);
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 10));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("war band is lost", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Tier_1_has_no_rear_guard_and_tier_3_does()
    {
        foreach ((int tier, bool rear) in new[] { (1, false), (3, true) })
        {
            MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
            m.Host.SetDifficulty(tier);
            var bot = new MissionBot(m);
            bot.Idle(320);
            KillEscort(m.Sim);   // test-only: keep the idle war band alive until the rear guard is due
            bot.Idle(1000);   // the rear guard is due 900 ticks after the escort; the trucks are still on the road
            Assert.True(rear == m.Host.Messages.Any(x => x.Text.Contains("second detachment", StringComparison.Ordinal)), bot.Diagnostics());
            Assert.Empty(m.Host.Errors);
        }
    }

    [Fact]
    public void Burning_the_trucks_with_the_envoy_alive_waits_for_the_carrier_then_pays_the_bonus_and_wins()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(800);
        KillEscort(m.Sim);
        KillUnits(m.Sim, "auth_scraper", 1);   // test-only direct kill
        Assert.True(bot.RunUntilObjective("fuel", 900), bot.Diagnostics());
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);   // the carrier is still driving out
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l7.radio.letgo");
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 3400, every: 10), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "envoy").Status);
        Assert.Contains(m.Host.VisibleObjectives, o => o.Id == "envoy");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l7.radio.envoyout");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Killing_the_envoy_fails_the_bonus_but_does_not_lose_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(800);
        KillEscort(m.Sim);
        KillUnits(m.Sim, "auth_carrier", 2);   // test-only direct kill
        bot.Idle(40);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "envoy").Status);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l7.radio.envoylost");
        KillUnits(m.Sim, "auth_scraper", 1);
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 1100, every: 10), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "envoy").Status);
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_burns_the_trucks_and_lets_the_carrier_go(int tier)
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

    private static int Units(Simulation s, string typeId, byte player)
    {
        int type = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, v => v.Id);
        int n = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Health[i] > 0 && s.Units.Player[i] == player && s.Units.TypeIndex[i] == type) n++;
        return n;
    }

    private static void KillUnits(Simulation s, string typeId, byte player)
    {
        int type = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == player && s.Units.TypeIndex[i] == type) s.Units.Health[i] = 0;
    }

    private static void KillEscort(Simulation s)
    {
        KillUnits(s, "auth_jeep", 1);
        for (int i = 1; i < s.Infantry.Capacity; i++) if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 1) s.Infantry.Health[i] = 0;
    }

    private static void KillAll(Simulation s, byte player)
    {
        for (int i = 1; i < s.Units.Capacity; i++) if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == player) s.Units.Health[i] = 0;
        for (int i = 1; i < s.Infantry.Capacity; i++) if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == player) s.Infantry.Health[i] = 0;
        for (int i = 1; i < s.Buildings.Capacity; i++) if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player) s.Buildings.Health[i] = 0;
    }
}
