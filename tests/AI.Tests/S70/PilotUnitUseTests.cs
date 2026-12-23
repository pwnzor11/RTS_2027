// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace AI.Tests.S70;

/// <summary>s70 (D-440, D-441): the shipped tables give each AI its new unit where it counters the enemy, on generator maps only, and every id in a list is a real unit.</summary>
public class PilotUnitUseTests
{
    private const int Auth = (int)Faction.Authority, Dir = (int)Faction.Directorate, Lb = (int)Faction.LeftBehind, Exp = (int)Faction.Expedition;

    private static FactionTuning T(int tier, int self, int enemy, int layout = 1)
    {
        DifficultyProfile p = TestWorld.LoadedTiers[tier - 1];
        return p.WithFactionKeys(p.FactionKeys.ForMatch(layout, self, new[] { enemy })).ForFaction(self).FactionKeys.TuningOf(self);
    }

    [Theory]
    [InlineData(3, Auth, Lb, "auth_autocannon_car", true)]
    [InlineData(3, Auth, Exp, "auth_autocannon_car", true)]
    [InlineData(3, Auth, Dir, "auth_autocannon_car", false)]   // rockets kill it
    [InlineData(3, Dir, Lb, "dir_flail_crawler", true)]
    [InlineData(3, Dir, Auth, "dir_flail_crawler", false)]     // tanks kill it
    [InlineData(1, Lb, Auth, "lb_pike_crew", true)]
    [InlineData(1, Lb, Exp, "lb_pike_crew", false)]
    [InlineData(5, Lb, Auth, "lb_pike_crew", false)]           // overran the Authority at tier 5
    [InlineData(5, Lb, Exp, "lb_pike_crew", true)]
    [InlineData(1, Exp, Dir, "exp_lance_team", true)]
    [InlineData(5, Exp, Auth, "exp_lance_team", true)]
    public void EachAiBuysItsNewUnitOnlyWhereItCounters(int tier, int self, int enemy, string unit, bool buys)
    {
        foreach (int layout in new[] { 1, 2 })
        {
            FactionTuning t = T(tier, self, enemy, layout);
            bool listed = (t.InfantryBag?.Contains(unit) ?? false) || (t.VehicleBag?.Contains(unit) ?? false);
            Assert.Equal(buys, listed);
        }
    }

    [Fact]
    public void MissionsAndHandMadeMapsKeepTheBuiltInLists()
    {
        foreach (DifficultyProfile p in TestWorld.LoadedTiers)
            foreach (int f in new[] { Auth, Dir, Lb, Exp })
            {
                FactionTuning t = p.ForFaction(f).FactionKeys.TuningOf(f);
                Assert.Null(t.InfantryBag); Assert.Null(t.VehicleBag); Assert.Null(t.RosterInfantry); Assert.Null(t.RosterVehicles);
            }
    }

    [Fact]
    public void EveryListedIdIsAUnit()
    {
        SimRules r = TestWorld.Rules.Sim;
        var inf = r.Infantry.Select(x => x.Id).ToHashSet(); var veh = r.Vehicles.Select(x => x.Id).ToHashSet();
        foreach (MatchupOverride m in TestWorld.LoadedTiers[0].FactionKeys.Matchups)
            foreach (TuningPatch? t in new[] { m.Tuning }.Concat((m.Tiers ?? []).Select(x => x.Lists)))
            {
                foreach (string id in (t?.InfantryBag ?? []).Concat(t?.RosterInfantry ?? [])) Assert.Contains(id, inf);
                foreach (string id in (t?.VehicleBag ?? []).Concat(t?.RosterVehicles ?? [])) Assert.Contains(id, veh);
            }
    }
}
