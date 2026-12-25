// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S68;

/// <summary>S68 (D-434): <c>roster_mix</c> makes the top tiers buy from their whole combat roster, in skirmish only.</summary>
public sealed class RosterMixTests
{
    private static SimRules R => TestWorld.Rules.Sim;

    [Fact]
    public void Tiers_2_to_5_have_a_roster_mix_and_it_waits_for_the_driver()
    {
        // S73 (D-452): tiers 2 and 3 have a small share too; tier 1 stays simple
        Assert.Equal(0, TestWorld.LoadedTiers[0].RosterMix);
        Assert.All(TestWorld.LoadedTiers.Skip(1), t => Assert.True(t.RosterMix > 0));
        Assert.False(TestWorld.LoadedTiers[1].UseUpgrades);                // the campaign's tier 2 does not climb the tech ...
        Assert.True(TestWorld.LoadedTiers[1].WithRoster().UseUpgrades);    // ... the skirmish one does
        foreach (DifficultyProfile t in TestWorld.LoadedTiers)
            foreach (Faction f in new[] { Faction.Authority, Faction.Directorate, Faction.LeftBehind, Faction.Expedition })
            {
                Assert.Equal(0, t.ForFaction((int)f).RosterPct);   // a mission, a hand-made map
                Assert.Equal(t.ForFaction((int)f).RosterMix, t.WithRoster().ForFaction((int)f).RosterPct);
                Assert.Equal(t.Tier >= 2, t.WithRoster().ForFaction((int)f).RosterPct > 0);   // reaches the [faction.<id>.tier<N>] versions
            }
    }

    [Theory]
    [InlineData(Faction.Authority)]
    [InlineData(Faction.Directorate)]
    [InlineData(Faction.LeftBehind)]
    [InlineData(Faction.Expedition)]
    public void Roster_lists_name_fighting_units_of_the_faction(Faction f)
    {
        RecruitFaction rf = RecruitFaction.For(f);
        Assert.NotEmpty(rf.RosterInfantry);
        Assert.NotEmpty(rf.RosterVehicles);
        foreach (string id in rf.RosterInfantry)
        {
            InfantryType t = R.Infantry[SimRules.IndexOf(R.Infantry, id, x => x.Id)];
            Assert.Equal(f, t.Faction);
            Assert.True(t.PrimaryWeapon >= 0 && !t.Engineer, id);
        }
        foreach (string id in rf.RosterVehicles)
        {
            VehicleType t = R.Vehicles[SimRules.IndexOf(R.Vehicles, id, x => x.Id)];
            Assert.Equal(f, t.Faction);
            Assert.True(t.PrimaryWeapon >= 0 && t.HarvestCapacity == 0 && t.Buildable, id);
        }
    }

    [Fact]
    public void A_purchase_keeps_its_roster_pick_and_all_picks_come_up()
    {
        // an Authority base with every gate, so the whole roster can be built
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(64, 64), 2, R, TestWorld.Rules.RulesHash));
        int x = 4;
        foreach (string id in new[] { "auth_conyard", "auth_power", "auth_refinery", "auth_barracks", "auth_factory", "auth_engineering", "auth_signals_hq" })
        {
            Assert.False(sim.PlaceBuilding(0, SimRules.IndexOf(R.Buildings, id, b => b.Id), new CellCoord(x, 20)).IsNone, id);
            x += 6;
        }
        Assert.False(sim.PlaceBuilding(1, SimRules.IndexOf(R.Buildings, "auth_conyard", b => b.Id), new CellCoord(40, 50)).IsNone);
        sim.Step(Array.Empty<Command>());
        var k = new RecruitKnowledge();
        k.Refresh(sim.ViewFor(0), "auth_conyard");
        RecruitFaction f = RecruitFaction.For(Faction.Authority);
        DifficultyProfile p = TestWorld.LoadedTiers[4].WithRoster().ForFaction((int)Faction.Authority);
        var prod = new ProductionManager(f, null, new TierPlanner(p, f));
        var seen = new HashSet<string>();
        int picked = 0;
        for (int n = 0; n < 1000; n++)
        {
            int t = prod.RosterPick(k, ProductionCategory.Vehicle, n);
            Assert.Equal(t, prod.RosterPick(k, ProductionCategory.Vehicle, n));   // the same while the lane saves up
            if (t < 0) continue;
            picked++;
            seen.Add(R.Vehicles[t].Id);
        }
        Assert.Equal(f.RosterVehicles.OrderBy(s => s, StringComparer.Ordinal), seen.OrderBy(s => s, StringComparer.Ordinal));
        // the roster_mix share counts credits: the picks cost 800-900, the tier-1 bag 687 on average
        Assert.InRange(picked, p.RosterPct * 6, p.RosterPct * 10);
    }
}
