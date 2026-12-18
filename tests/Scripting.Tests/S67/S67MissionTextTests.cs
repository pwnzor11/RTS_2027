// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Scripting.Tests.S67;

/// <summary>Session 67 mission text checked against the mission data (PT-113 onwards). Each test fails on the pre-session text.</summary>
public sealed class S67MissionTextTests
{
    private static string Text(string mission, string key) => MissionSession.Create(TestData.DataDir, mission).Def.Locale.Resolve(key);

    [Fact]
    public void Lb_12_says_the_drift_charges_in_four_minutes_as_its_data_does()   // PT-113
    {
        // lb_second_drift: superweapon_charge_ticks = 4800 at 20 ticks a second = 240 seconds.
        Assert.Equal(240, 4800 / 20);
        Assert.Contains("about four minutes", Text("lb_12", "l12.radio.hint"));
        Assert.Contains("about four minutes", Text("lb_12", "l12.radio.wasted"));
        Assert.DoesNotContain("six minutes", Text("lb_12", "l12.radio.hint"));
        Assert.DoesNotContain("six minutes", Text("lb_12", "l12.radio.wasted"));
    }

    [Fact]
    public void Exp_03_hold_objective_does_not_promise_an_air_raid_that_only_tiers_4_and_5_send()   // PT-114
    {
        // exp_03 AirRaid: Pick({ 0, 0, 0, 2, 2 }) by tier, so bombers come only at tiers 4 and 5.
        string hold = Text("exp_03", "e3.obj.hold");
        Assert.DoesNotContain("the air raid", hold);
        Assert.Contains("any bombers that come", hold);
    }

    [Fact]
    public void Drill_build_names_the_Vehicle_Factory_the_player_has_to_build()   // PT-115
    {
        // auth_factory is titled "Vehicle Factory" in data/archive/structures_authority.toml; drill_build waits for auth_factory.
        Assert.Equal("Build a Vehicle Factory", Text("drill_build", "db.obj.factory"));
        Assert.Contains("Vehicle Factory", Text("drill_build", "db.start"));
        string briefing = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "drill_build", "briefing.md"));
        Assert.DoesNotContain("War Factory", briefing);
        Assert.Contains("Vehicle Factory", briefing);
    }

    [Fact]
    public void Auth_05_logbook_line_matches_stepping_on_it_and_patrol_line_allows_for_tier_1()   // PT-116
    {
        // LogFound completes the log objective on the spot; nothing is carried home. Patrol() sends nothing at tier 1.
        Assert.DoesNotContain("home", Text("auth_05", "a5.radio.log"));
        Assert.DoesNotContain("Their patrols will come up", Text("auth_05", "a5.radio.hatch1"));
        Assert.Contains("may come up", Text("auth_05", "a5.radio.hatch1"));
    }

    [Fact]
    public void Auth_01_raiders_are_not_called_riflemen_because_the_script_fields_Authority_units()   // PT-117
    {
        // RaidOne and RaidTwo spawn auth_rifleman for player 1 (Authority). The Directorate has no such type, so the text says raiders.
        Assert.DoesNotContain("Riflemen", Text("auth_01", "a1.radio.raid1"));
        Assert.Contains("Raiders on the east road", Text("auth_01", "a1.radio.raid1"));
    }

    [Fact]
    public void Auth_12_dark_vents_line_does_not_invite_the_player_to_walk_past_nests_the_win_needs()   // PT-118
    {
        // The win is every one of the six nests destroyed (Trigger.OnDestroyed for n1..n6).
        string dark = Text("auth_12", "a12.radio.dark");
        Assert.DoesNotContain("Walk past", dark);
        Assert.Contains("Break them all", dark);
    }

    [Fact]
    public void Auth_10_brigadier_speaks_on_the_radio_and_is_not_on_the_beach()   // PT-119
    {
        Assert.DoesNotContain("going in with you", Text("auth_10", "a10.radio.start"));
        Assert.Contains("on the radio", Text("auth_10", "a10.radio.start"));
        string briefing = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "auth_10", "briefing.md"));
        Assert.DoesNotContain("GOES IN PERSON", briefing);
    }

    [Fact]
    public void Auth_07_Dray_names_the_culvert_only_while_the_log_is_still_there()   // PT-120
    {
        // The script guards the culvert line on state.logged, so a log recovered before Dray is found is not described as hidden.
        string script = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "auth_07", "mission.lua"));
        Assert.Contains("if not state.logged then Dialogue.Say(DRAY, DRAY, \"a7.radio.log\") end", script);
    }

    [Fact]
    public void Auth_02_north_raids_are_held_after_the_listening_mast_falls()   // PT-121
    {
        // The line "The raiders are blind on the north road" is made true: north raids go through NorthRaid, which holds them 1200 ticks (60 s) once state.mastDown is set.
        string script = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "auth_02", "mission.lua"));
        Assert.Contains("state.mastDown = true", script);
        Assert.Contains("Trigger.AfterDelay(1200, ReleaseHeld)", script);
        Assert.DoesNotContain("NorthEdge())\n", script.Replace("Raid(types, NorthEdge())", ""));
    }

    [Fact]
    public void Auth_04_vent_objective_is_revealed_before_it_completes()   // PT-122
    {
        string script = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "auth_04", "mission.lua"));
        int reveal = script.IndexOf("Objective.Reveal(\"vent\")   -- a vent", StringComparison.Ordinal);
        int complete = script.IndexOf("Objective.Complete(\"vent\")", StringComparison.Ordinal);
        Assert.True(reveal > 0 && reveal < complete, "the vent objective must be revealed before it is completed");
    }

    [Fact]
    public void Dir_02_first_reserve_is_announced_before_the_second_at_tiers_4_and_5()   // PT-123
    {
        string script = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "dir_02", "mission.lua"));
        int second = script.IndexOf("if state.postsDown == 2 and Mission.Difficulty() >= 4", StringComparison.Ordinal);
        int first = script.IndexOf("if not state.reserve then ReserveWave() end", StringComparison.Ordinal);
        Assert.True(first > second && second > 0, "the second-post branch must send the first reserve before its own line");
    }

    [Fact]
    public void Dir_08b_sighted_line_describes_a_timer_not_a_sighting_and_the_garrison_is_not_counted()   // PT-124, PT-125
    {
        // Sighted() fires on a timer (Pick 3000..2200 ticks). The garrison size varies by tier, so the text says "a garrison".
        Assert.DoesNotContain("sighted", Text("dir_08b", "d8b.sighted"));
        Assert.DoesNotContain("Ten conscripts", Text("dir_08b", "d8b.radio.sighted"));
        Assert.Contains("A garrison", Text("dir_08b", "d8b.radio.sighted"));
        string briefing = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "dir_08b", "briefing.md"));
        Assert.DoesNotContain("TEN CONSCRIPTS", briefing);
        Assert.Contains("A GARRISON", briefing);
    }

    [Fact]
    public void Exp_11b_fourth_flight_is_not_called_the_last_one_because_flights_two_and_three_come_later()   // PT-126
    {
        // RaidFour starts at 5400 ticks (tiers 4-5); RaidTwo and RaidThree start at 6600 and 6900.
        Assert.DoesNotContain("A last flight", Text("exp_11b", "e11b.raid4"));
        Assert.DoesNotContain("A last flight", Text("exp_11b", "e11b.radio.raid4"));
        Assert.Contains("One more flight", Text("exp_11b", "e11b.raid4"));
    }

    [Fact]
    public void Exp_02_win_line_says_the_dock_stands_only_while_an_Anchorage_does()   // PT-127
    {
        Assert.Contains("dock stands", Text("exp_02", "e2.win"));
        Assert.DoesNotContain("dock stands", Text("exp_02", "e2.win.gone"));
        string script = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "exp_02", "mission.lua"));
        Assert.Contains("Actor.Count(0, \"exp_anchorage\") >= 1", script);
        Assert.Contains("\"e2.win.gone\"", script);
    }

    [Fact]
    public void Exp_08b_mast_operators_slot_is_Directorate_so_the_mast_is_a_Directorate_building()   // PT-128
    {
        MissionDef def = MissionSession.Create(TestData.DataDir, "exp_08b").Def;
        Assert.Equal("directorate", def.Players[2].Faction);
        Assert.Equal("neutral", def.Players[2].Role);
    }

    [Fact]
    public void Tutorial_text_names_the_Structures_tab_and_drops_the_fixed_E_key()   // PT-94
    {
        Assert.DoesNotContain("Structure tab", Text("tut_01", "step.power"));
        Assert.Contains("Structures tab", Text("tut_01", "step.power"));
        Assert.DoesNotContain("(E)", Text("tut_01", "step.train"));
        Assert.DoesNotContain("(E)", Text("tut_01", "hint.train"));
        string briefing = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "tut_01", "briefing.md"));
        Assert.Contains("OBJECTIVE LIST ON THE LEFT", briefing);   // PT-103
        Assert.DoesNotContain("OBJECTIVE LIST ON THE RIGHT", briefing);
    }

    [Fact]
    public void Hold_drill_briefing_gives_the_player_two_power_plants()   // PT-94
    {
        // drill_hold/mission.toml places two player-0 auth_power actors (cells 11,17 and 17,18).
        string briefing = File.ReadAllText(Path.Combine(TestData.DataDir, "missions", "drill_hold", "briefing.md"));
        Assert.Contains("two power plants", briefing);
        Assert.DoesNotContain("and a power plant.", briefing);
    }
}
