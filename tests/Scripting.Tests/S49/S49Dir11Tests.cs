// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave B: dir_11 "Fuel for the Fleet" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, has a visible fleet timer and a
/// hidden SAM bonus, loses explicitly when the carrier group arrives (or the shaft falls), keeps its allow-list, has no audio table, and its scripted bot walk wins.
/// </summary>
public sealed class S49Dir11Tests
{
    private const string Mission = "dir_11";

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void The_script_runs_for_a_thousand_ticks_at_every_tier_without_errors(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.Idle(1000);
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Equal(new[] { "dredge", "beach" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the SAM bonus is hidden
        Assert.Equal(3, m.Host.Objectives.Count);
        Assert.Contains(m.Host.Timers, t => t.Id == "fleet");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("directorate", m.Def.Faction);
        Assert.Equal(4, m.Def.Act);
        Assert.Equal("dir_12", m.Def.Next[0]);
        Assert.Equal("ash_reckoning.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "dir_delver", "dir_ash_sower", "dir_up_hot_cores" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(1, bot.Count("dir_shaft"));
        Assert.Equal(2, bot.Count("dir_dirigible"));
    }

    [Fact]
    public void The_allow_list_is_the_dir_03_kit_plus_its_unlocks_and_dir_10_s_and_the_rewards_are_not_in_it()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "dir_isotope_works", "dir_mole", "dir_rocket_truck", "dir_commissar", "dir_rad_mortar", "dir_mast", "dir_mooring", "dir_dirigible", "dir_redoubt", "dir_bunker" })
            Assert.Contains(id, allow);
        foreach (string id in new[] { "dir_delver", "dir_ash_sower" }) Assert.DoesNotContain(id, allow);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(1800);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "d11.radio.lund");   // Lund asks what the fuel is for
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_carrier_group_arrives_or_the_shaft_falls()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        new MissionBot(m).RunUntil(() => m.Host.Outcome != MissionOutcome.None, 12000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_raises_a_force_breaks_the_beachhead_and_wins(int tier)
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

public sealed class S49Dir11Probe
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Probe(int tier)
    {
        var log = new System.Text.StringBuilder();
        MissionSession m = MissionSession.Create(TestData.DataDir, "dir_11");
        WalkResult r = CampaignWalks.Play("dir_11", tier, m, bot =>
        {
            Simulation s = bot.Sim;
            if (s.Tick % 500 != 0) return;
            int[] inf = new int[2], veh = new int[2], bld = new int[2];
            for (int i = 1; i < s.Infantry.Capacity; i++) if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] < 2) inf[s.Infantry.Player[i]]++;
            for (int i = 1; i < s.Units.Capacity; i++) if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] < 2) veh[s.Units.Player[i]]++;
            for (int i = 1; i < s.Buildings.Capacity; i++) if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] < 2) bld[s.Buildings.Player[i]]++;
            log.Append("t" + s.Tick + " me inf " + inf[0] + " veh " + veh[0] + " bld " + bld[0] + " | foe inf " + inf[1] + " veh " + veh[1] + " bld " + bld[1] + " cash " + bot.Cash + "\n");
        });
        Assert.Fail("PROBE tier " + tier + " won=" + r.Won + "\n" + log + r.Diagnostics);
    }
}
