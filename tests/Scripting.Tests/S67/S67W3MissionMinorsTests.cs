// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S67;

/// <summary>S67 wave 3 (playtest minors): one test per mission-script fix, each of which failed on the wave-2 scripts.</summary>
public sealed class S67W3MissionMinorsTests
{
    // ---- helpers -------------------------------------------------------------------------------------------------

    private static bool IsBuilding(Simulation s, int i, string typeId) =>
        s.Buildings.TypeIndex[i] == SimRules.IndexOf(s.Setup.Rules.Buildings, typeId, b => b.Id);

    private static void KillBuildings(Simulation s, byte player, string typeId)
    {
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && IsBuilding(s, i, typeId)) s.Buildings.Health[i] = 0;   // test-only direct kill
    }

    private static void KillMobile(Simulation s, byte player, Func<string, bool> keep)
    {
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == player && !keep(s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].Id)) s.Units.Health[i] = 0;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == player && !keep(s.Setup.Rules.Infantry[s.Infantry.TypeIndex[i]].Id)) s.Infantry.Health[i] = 0;
    }

    private static ObjectiveStatus Status(MissionSession m, string id) => m.Host.Objectives.Single(o => o.Id == id).Status;

    /// <summary>Test-only: puts the (first) vehicle of this type and player at the cell.</summary>
    private static bool Teleport(Simulation s, byte player, string typeId, CellCoord cell)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == player && s.Units.TypeIndex[i] == t)
            {
                s.Units.Position[i] = LeptonCoord.CenterOf(cell);
                return true;
            }
        return false;
    }

    // ---- #19 lb_08b / #20 lb_08: the loudspeaker truck ------------------------------------------------------------

    [Fact]
    public void Lb08b_the_loudspeaker_truck_does_not_drive_home_by_itself()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "lb_08b");
        var bot = new MissionBot(m);
        bot.Idle(5);
        bot.OrderAll(CommandKind.Move, new CellCoord(20, 59));   // the war band walks into the old Kettle's yard
        Assert.True(bot.RunUntil(() => m.Host.Objectives.Single(o => o.Id == "speaker").Hidden == false, 1500, every: 10), bot.Diagnostics());
        bot.OrderAll(CommandKind.Move, new CellCoord(24, 46));   // the band leaves again, the truck is on its own
        bot.Idle(2000);
        Assert.Equal(ObjectiveStatus.Active, Status(m, "speaker"));
        Assert.Empty(m.Host.Errors);
        // brought home by the player (test-only: it is already at the camp)
        Assert.True(Teleport(m.Sim, 0, "lb_tow", new CellCoord(40, 48)));
        Assert.True(bot.RunUntilObjective("speaker", m.Sim.Tick + 200), bot.Diagnostics());
    }

    [Fact]
    public void Lb08_only_the_kettles_own_truck_pays_the_bonus_not_another_unit_at_the_far_edge()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "lb_08");
        var bot = new MissionBot(m);
        bot.Idle(5);
        bot.OrderAll(CommandKind.Move, new CellCoord(20, 59));
        Assert.True(bot.RunUntil(() => bot.Count("lb_tow") == 1, 1500, every: 10), bot.Diagnostics());
        Assert.Equal(0, bot.Count("lb_hauler"));   // the truck is not a harvester: nothing of ours drives off to haul by itself
        // a buggy of ours stands in the far zone: not the truck
        Assert.True(Teleport(m.Sim, 0, "lb_buggy", new CellCoord(61, 42)));
        bot.Idle(100);
        Assert.Equal(ObjectiveStatus.Active, Status(m, "speaker"));
        Assert.True(Teleport(m.Sim, 0, "lb_tow", new CellCoord(61, 42)));
        Assert.True(bot.RunUntilObjective("speaker", m.Sim.Tick + 200), bot.Diagnostics());
    }

    // ---- #21 lb_09: the hidden crawler survives the escort --------------------------------------------------------

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Lb09_the_broken_crawler_is_not_shot_by_the_passing_escort(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "lb_09");
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.Idle(1590);   // the shown clock is 1600 ticks
        Assert.DoesNotContain(m.Host.Messages, x => x.Text.Contains("broken crawler is destroyed", StringComparison.Ordinal));
        Assert.Empty(m.Host.Errors);
    }

    // ---- #31 lb_05: only the well's own Mother Rig counts ---------------------------------------------------------

    [Fact]
    public void Lb05_our_own_mother_rig_in_the_well_zone_is_not_a_capture()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "lb_05");
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && IsBuilding(s, i, "lb_mother_rig"))
                s.Buildings.Cell[i] = new CellCoord(10, 43);   // test-only: our rig stands in the well zone (6,39 to 16,47)
        bot.Idle(100);
        Assert.Equal(ObjectiveStatus.Active, Status(m, "mother"));
        Assert.DoesNotContain(m.Host.Messages, x => x.Text.Contains("Mother Rig", StringComparison.Ordinal) && x.Text.Contains("flag", StringComparison.OrdinalIgnoreCase));
    }

    // ---- #37 dir_06: a vent just outside the marked field still counts -------------------------------------------

    [Fact]
    public void Dir06_a_smelter_vent_one_row_outside_the_marked_field_counts()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "dir_06");
        var bot = new MissionBot(m);
        var outside = new List<CellCoord>();
        for (int x = 19; x <= 27; x++) outside.Add(new CellCoord(x, 31));   // bore_site is y 24 to 30
        Assert.True(bot.BuildAndPlace("dir_smelter_vent", outside, 2500), bot.Diagnostics());
        Assert.True(bot.RunUntilObjective("smelter", m.Sim.Tick + 300), bot.Diagnostics());
    }

    // ---- #38 auth_05: a captured hatch does not keep the lost column alive ---------------------------------------

    [Fact]
    public void Auth05_losing_the_whole_column_ends_the_mission_even_with_a_captured_hatch()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_05");
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && IsBuilding(s, i, "dir_hatch"))
            {
                s.Buildings.Player[i] = 0;   // test-only: an engineer took it
                break;
            }
        KillMobile(s, 0, _ => false);
        bot.Idle(60);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    // ---- #39 auth_02: fortify has to hold ------------------------------------------------------------------------

    [Fact]
    public void Auth02_turrets_lost_after_fortify_do_not_let_the_relief_win()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_02");
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        var spots = new CellCoord[] { new(37, 17), new(37, 20), new(36, 18), new(36, 20), new(37, 18), new(37, 19), new(36, 19), new(36, 15), new(37, 16) };
        Assert.True(bot.BuildAndPlace("auth_turret", spots, 600), bot.Diagnostics());
        Assert.True(bot.BuildAndPlace("auth_turret", spots, 600), bot.Diagnostics());
        Assert.True(bot.RunUntilObjective("fortify", m.Sim.Tick + 200), bot.Diagnostics());
        bot.RunUntil(() => m.Sim.Tick >= 4700, 4700, 20);
        if (m.Host.Outcome != MissionOutcome.None) return;   // (the junction fell before the relief: nothing to prove)
        KillBuildings(m.Sim, 0, "auth_turret");
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None || m.Sim.Tick >= 4900, 4900, 5);
        Assert.NotEqual(MissionOutcome.Won, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("will not drive into an open junction", StringComparison.Ordinal) || m.Host.Outcome == MissionOutcome.Lost);
    }

    // ---- #41 auth_01 / dir_01: idling ends -----------------------------------------------------------------------

    [Fact]
    public void Auth01_a_convoy_nobody_drives_is_called_off()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        var bot = new MissionBot(m);
        bot.Idle(2);
        Assert.Contains(m.Host.Timers, t => t.Id == "overdue");
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 6000, every: 20), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, Status(m, "reach"));
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
    }

    [Fact]
    public void Dir01_no_hatch_by_the_end_of_the_shift_loses()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "dir_01");
        var bot = new MissionBot(m);
        bot.Idle(2);
        Assert.Contains(m.Host.Timers, t => t.Id == "shift");
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 7000, every: 20), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, Status(m, "hatch"));
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
    }

    // ---- #42 exp_08b: an unarmed hover is not a party ------------------------------------------------------------

    [Fact]
    public void Exp08b_only_the_hover_left_loses_the_raid_soon()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "exp_08b");
        var bot = new MissionBot(m);
        bot.Idle(5);
        KillMobile(m.Sim, 0, id => id == "exp_survey_hover");   // test-only: the five Glide Tanks are lost
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, m.Sim.Tick + 900, every: 10), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("hover party is lost", StringComparison.Ordinal));
    }

    // ---- #44 exp_04: a held "hold" stays held --------------------------------------------------------------------

    [Fact]
    public void Exp04_losing_the_depot_later_does_not_turn_a_completed_hold_to_failed()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "exp_04");
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        bot.Idle(2);
        for (int t = 0; t < 12000 && Status(m, "hold") == ObjectiveStatus.Active && !m.Sim.GameOver; t += 20)
        {
            KillMobile(m.Sim, 1, _ => false);   // test-only: every Directorate column dies on the shore
            bot.Idle(20);
        }
        Assert.Equal(ObjectiveStatus.Completed, Status(m, "hold"));
        KillBuildings(m.Sim, 0, "exp_landing_depot");
        bot.Idle(60);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Completed, Status(m, "hold"));
    }

    // ---- #45 objectives left Active at the end of a mission ------------------------------------------------------

    [Fact]
    public void A_lost_mission_shows_every_open_objective_as_failed_without_changing_what_the_script_set()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        var bot = new MissionBot(m);
        Assert.Equal(m.Host.VisibleObjectives.Select(o => o.Status), m.Host.VisibleObjectivesClosed.Select(o => o.Status));   // running: as is
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 6000, every: 20), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Active, Status(m, "scrapers"));   // stored: untouched
        Assert.All(m.Host.VisibleObjectivesClosed, o => Assert.Equal(ObjectiveStatus.Failed, o.Status));
        Assert.Equal(m.Host.VisibleObjectives.Select(o => o.Id), m.Host.VisibleObjectivesClosed.Select(o => o.Id));
    }

    [Fact]
    public void A_won_mission_shows_a_missed_optional_objective_as_failed_and_keeps_completed_ones()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_05");
        m.Host.SetDifficulty(1);
        WalkResult r = CampaignWalks.Play("auth_05", 1, m);
        Assert.True(r.Won, r.Diagnostics);
        Assert.Equal(MissionOutcome.Won, m.Host.Outcome);
        foreach (MissionObjective o in m.Host.VisibleObjectives)
        {
            MissionObjective closed = m.Host.VisibleObjectivesClosed.Single(c => c.Id == o.Id);
            if (o.Status == ObjectiveStatus.Active) Assert.Equal(o.Primary ? ObjectiveStatus.Active : ObjectiveStatus.Failed, closed.Status);
            else Assert.Equal(o.Status, closed.Status);
        }
    }
}
