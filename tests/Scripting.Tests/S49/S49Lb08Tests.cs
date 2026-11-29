// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12: lb_08 "Kettle Flat" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the Left Behind campaign,
/// keeps its allow-list inside lb_02's end kit plus lb_tow, loses when the clock runs out or a rig is lost, wins by its bot walk, and pays the hidden
/// loudspeaker bonus when the truck reaches the east edge.
/// </summary>
public sealed class S49Lb08Tests
{
    private const string Mission = "lb_08";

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
        Assert.Equal(new[] { "pack", "evac" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the loudspeaker bonus is hidden
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Equal(2, m.Host.Timers.Count);
    }

    [Fact]
    public void The_mission_is_wired_into_the_Left_Behind_campaign()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("left_behind", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("lb_09", m.Def.Next[0]);
        Assert.Equal(new[] { "lb_scrap_wall", "lb_up_quick_pack" }, m.Def.UnlocksOnWin);   // Q5 (b): the reward upgrade is granted on win

        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "left_behind.toml"));
        var ids = Regex.Matches(toml, "(?m)^id = \"([a-z0-9_]+)\"").Select(x => x.Groups[1].Value).ToList();
        Assert.Equal(CampaignOrder.Of(TestData.DataDir, "left_behind"), ids);
        Assert.Equal("lb_09", CampaignOrder.Following(TestData.DataDir, Mission));   // design 22 play order
        string prevId = CampaignOrder.Previous(TestData.DataDir, Mission)!;
        Assert.Matches("(?s)id = \"lb_08\"[^\\[]*requires = \\[\"" + prevId + "\"\\]", toml);
        Assert.Contains("open_after = [\"auth_02\", \"dir_02\"]", toml);
    }

    [Fact]
    public void The_allow_list_is_the_previous_missions_end_kit_plus_the_tow_and_the_reward_is_not_granted_yet()
    {
        MissionDef eight = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, Mission));
        MissionDef two = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, CampaignOrder.Previous(TestData.DataDir, Mission)!));   // the previous mission in play order (design 22: lb_07)
        var ends = new HashSet<string>(two.StartsWith.Concat(two.UnlocksOnWin)) { "lb_tow" };
        Assert.All(eight.StartsWith, t => Assert.Contains(t, ends));
        Assert.DoesNotContain("lb_up_quick_pack", eight.StartsWith);   // Q5 (b): the reward upgrade is gated up to and including its own mission
        Assert.Contains("lb_up_quick_pack", eight.UnlocksOnWin);
        var human = eight.Players.Single(p => p.Role == "human").Tech!;
        Assert.All(human, t => Assert.Contains(t, eight.StartsWith));
        Assert.DoesNotContain("lb_scrap_wall", eight.StartsWith);   // this mission's reward
    }

    [Fact]
    public void The_camp_has_four_rigs_and_a_yard_and_the_war_band_is_the_same_at_every_tier()
    {
        foreach (int tier in new[] { 1, 5 })
        {
            MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
            m.Host.SetDifficulty(tier);
            var bot = new MissionBot(m);
            bot.Idle(5);
            Assert.Equal(800, m.Sim.Players.Cash[0]);
            foreach (string id in new[] { "lb_mother_rig", "lb_dynamo_rig", "lb_muster_rig", "lb_still_rig", "lb_yard" }) Assert.Equal(1, bot.Count(id));
            Assert.Equal(10, bot.Count("lb_slinger"));
            Assert.Equal(2, bot.Count("lb_harpoon_wagon"));
            Assert.Equal(0, bot.Count("lb_hauler"));   // the loudspeaker truck is not there until the Kettle's yard is reached
            Assert.Empty(m.Host.Errors);
        }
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
    public void Both_late_rigs_arrive_packed_by_tick_2600_and_wave_one_crosses_at_900()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Host.Messages.Any(x => x.Text.Contains("second late rig", StringComparison.Ordinal)), 2600, every: 10), bot.Diagnostics());
        Assert.Equal(2, bot.Count("lb_mother_rig_packed"));
        Assert.True(bot.RunUntil(() => m.Host.Messages.Any(x => x.Text.Contains("first Authority column", StringComparison.Ordinal)), 2000, every: 10), bot.Diagnostics());
        Assert.True(bot.Count("lb_mother_rig") == 1);   // nothing packed itself: the player packs
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_and_no_script_error_is_raised()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 12500, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "evac").Status);
    }

    [Fact]
    public void Losing_a_rig_loses_the_mission()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && IsType(s, i, "lb_still_rig")) s.Buildings.Health[i] = 0;   // test-only direct kill
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 10));
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("A rig is lost", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_packs_every_rig_and_drives_them_off_the_east_edge(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, tier, m);
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "pack").Status);
        Assert.Equal(6, new MissionBot(m).Count("lb_mother_rig_packed"));   // four own rigs and the two late ones
        Assert.Equal(1, new MissionBot(m).Count("lb_yard"));                // the yard stays (it cannot pack)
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
    public void Reaching_the_Kettles_yard_creates_the_truck_and_bringing_it_east_pays_the_hidden_bonus()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(5);
        Assert.Equal(ObjectiveStatus.Active, m.Host.Objectives.Single(o => o.Id == "speaker").Status);
        Assert.DoesNotContain(m.Host.VisibleObjectives, o => o.Id == "speaker");
        bot.OrderAll(CommandKind.Move, new CellCoord(20, 59));   // the war band walks into the old Kettle's yard
        Assert.True(bot.RunUntil(() => bot.Count("lb_hauler") == 1, 1500, every: 10), bot.Diagnostics());
        Assert.Contains(m.Host.VisibleObjectives, o => o.Id == "speaker");
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l8.radio.kettle");
        // test-only: the truck is already at the edge
        Simulation s = m.Sim;
        int hauler = SimRules.IndexOf(s.Setup.Rules.Vehicles, "lb_hauler", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == hauler)
                s.Units.Position[i] = LeptonCoord.CenterOf(new CellCoord(61, 42));
        Assert.True(bot.RunUntilObjective("speaker", s.Tick + 200), bot.Diagnostics());
        Assert.Contains(m.Host.Dialogue, d => d.Key == "l8.radio.speaker");
        Assert.Empty(m.Host.Errors);
    }

    private static bool IsType(Simulation s, int building, string typeId) =>
        s.Buildings.TypeIndex[building] == SimRules.IndexOf(s.Setup.Rules.Buildings, typeId, b => b.Id);
}
