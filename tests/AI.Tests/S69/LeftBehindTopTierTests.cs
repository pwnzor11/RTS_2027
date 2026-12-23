// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S69;

/// <summary>S69 (D-436): the Left Behind at tiers 4-5 buys one Dust Sail for a grown army and waits before it replaces a lost one, in skirmish only.</summary>
public sealed class LeftBehindTopTierTests
{
    private static SimRules R => TestWorld.Rules.Sim;
    private static int V(string id) => SimRules.IndexOf(R.Vehicles, id, v => v.Id);
    private static readonly int Sail = V("lb_dust_sail");

    private static DifficultyProfile Tier4(bool skirmish)
    {
        DifficultyProfile t = TestWorld.LoadedTiers[3];
        return (skirmish ? t.WithRoster() : t).ForFaction((int)Faction.LeftBehind);
    }

    /// <summary>A Left Behind base that can build Dust Sails (Still Rigs for the supply), with <paramref name="army"/> Buggies and no harvester (so no Hauler is wanted first).</summary>
    private static (Simulation Sim, List<EntityId> Army) World(int army)
    {
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(96, 96), 2, R, TestWorld.Rules.RulesHash) { AllowDebug = true });
        int x = 4;
        foreach (string id in new[] { "lb_mother_rig", "lb_dynamo_rig", "lb_dynamo_rig", "lb_garage_rig", "lb_lookout", "lb_still_rig", "lb_still_rig", "lb_still_rig", "lb_still_rig" })
        {
            Assert.False(sim.PlaceBuilding(0, SimRules.IndexOf(R.Buildings, id, b => b.Id), new CellCoord(x, 10)).IsNone, id);
            x += 6;
        }
        Assert.False(sim.PlaceBuilding(1, SimRules.IndexOf(R.Buildings, "auth_conyard", b => b.Id), new CellCoord(80, 80)).IsNone);
        var list = new List<EntityId>();
        for (int i = 0; i < army; i++) list.Add(sim.SpawnVehicle(0, V("lb_buggy"), new CellCoord(6 + i % 10 * 2, 24 + i / 10 * 2)));
        Assert.DoesNotContain(list, e => e.IsNone);
        sim.Step(Array.Empty<Command>());
        return (sim, list);
    }

    private static int Wanted(LeftBehindTactics t, Simulation sim)
    {
        var k = new RecruitKnowledge();
        k.Refresh(sim.ViewFor(0), "lb_mother_rig");
        return t.WantedVehicle(k);
    }

    [Fact]
    public void In_skirmish_a_sail_waits_for_a_grown_army_and_there_is_one_at_a_time()
    {
        (Simulation small, _) = World(LeftBehindTactics.RosterArmyBeforeSail - 1);
        (Simulation big, _) = World(LeftBehindTactics.RosterArmyBeforeSail);
        Assert.Equal(-1, Wanted(new LeftBehindTactics(Tier4(true)), small));
        Assert.Equal(Sail, Wanted(new LeftBehindTactics(Tier4(true)), big));
        Assert.False(TestWorld.LateVehicle(big, 0, Sail, new CellCoord(40, 40)).IsNone);
        Assert.Equal(-1, Wanted(new LeftBehindTactics(Tier4(true)), big));
    }

    [Fact]
    public void Without_the_skirmish_switch_the_old_rule_holds()
    {
        (Simulation sim, _) = World(LeftBehindTactics.ArmyBeforeSail);
        var t = new LeftBehindTactics(Tier4(false));
        Assert.Equal(Sail, Wanted(t, sim));
        Assert.False(TestWorld.LateVehicle(sim, 0, Sail, new CellCoord(40, 40)).IsNone);
        Assert.Equal(Sail, Wanted(t, sim));   // up to two
    }

    [Fact]
    public void A_lost_sail_is_not_replaced_at_once_and_a_loaded_game_remembers_it()
    {
        (Simulation without, _) = World(LeftBehindTactics.RosterArmyBeforeSail);
        (Simulation with, _) = World(LeftBehindTactics.RosterArmyBeforeSail);
        Assert.False(TestWorld.LateVehicle(with, 0, Sail, new CellCoord(40, 40)).IsNone);
        var t = new LeftBehindTactics(Tier4(true));
        Assert.Equal(-1, Wanted(t, with));       // sees its sail
        Assert.Equal(-1, Wanted(t, without));    // the sail is gone
        var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) t.Snapshot(w);
        ms.Position = 0;
        var loaded = new LeftBehindTactics(Tier4(true));
        using (var r = new BinaryReader(ms)) loaded.Restore(r);
        Assert.Equal(-1, Wanted(loaded, without));
        for (int i = 0; i < LeftBehindTactics.SailRebuildTicks + 10; i++) without.Step(Array.Empty<Command>());
        Assert.Equal(Sail, Wanted(loaded, without));
    }

    [Fact]
    public void Only_the_mirror_at_tier_5_drops_the_extra_production()
    {
        var tables = TestWorld.LoadedTiers[4].FactionKeys.Matchups.Where(m => m.Tuning is { AdaptBuild: not null }).ToList();
        Assert.Equal(new[] { 1, 2 }, tables.Select(m => m.Layout).Order());
        Assert.All(tables, m =>
        {
            Assert.Equal(0, m.Tuning!.AdaptBuild);
            Assert.Equal((int)Faction.LeftBehind, m.Faction);
            Assert.Equal((int)Faction.LeftBehind, m.Enemy);
            Assert.Null(m.Biome);
        });
        Assert.All(TestWorld.LoadedTiers, t => Assert.Equal(t.Tier == 5, t.AdaptBuild));   // the flag the tables take away is tier 5's alone
    }
}
