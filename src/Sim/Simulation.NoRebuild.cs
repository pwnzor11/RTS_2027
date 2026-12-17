// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Garrison;
using Rts.Sim.Rules;

namespace Rts.Sim;

// M4-17 (D-173): skirmish "no way to rebuild" defeat. A player who owns no production structure, no unit that can found one and no
// harvester for SimConstants.NoRebuildDefeatTicks consecutive ticks is defeated, whatever else is left. The clock is ProductionState.NoRebuildTicks.
// Only runs when SimSetup.NoRebuildDefeat is on (skirmish and AI matches; missions leave it off). Everything is derived from the rules:
//  * production structure: a building type with Produces set (infantry/vehicle/aircraft lanes), or a tech-tree root (no prerequisites
//    itself, and another building type lists its id or provides name as a prerequisite): the conyard-type building that opens the
//    structure queue (auth_conyard, dir_shaft, lb_mother_rig, exp_landing_depot in the shipped data);
//  * founder: a vehicle whose DeploysInto / UnpacksInto (a packed rig: the type it was packed from) is such a building type;
//  * harvester: a vehicle with HarvestCapacity > 0.
public sealed partial class Simulation
{
    private bool[]? _lifelineBuilding;   // lazy rules-derived cache, not state
    private bool[]? _lifelineVehicle;    // lazy rules-derived cache (founder or harvester), not state

    private void EnsureLifelineTypes()
    {
        if (_lifelineBuilding != null) return;
        SimRules rules = Setup.Rules;
        int nb = rules.Buildings.Count;
        var root = new bool[nb];
        for (int b = 0; b < nb; b++)
        {
            BuildingType bt = rules.Buildings[b];
            if (bt.Produces != null) { root[b] = true; continue; }
            if (bt.Prerequisites.Count != 0) continue;
            for (int o = 0; o < nb && !root[b]; o++)
            {
                if (o == b) continue;
                IReadOnlyList<string> pre = rules.Buildings[o].Prerequisites;
                for (int k = 0; k < pre.Count; k++)
                {
                    if (string.Equals(pre[k], bt.Id, StringComparison.Ordinal)) { root[b] = true; break; }
                    bool provided = false;
                    for (int q = 0; q < bt.Provides.Count; q++)
                        if (string.Equals(pre[k], bt.Provides[q], StringComparison.Ordinal)) { provided = true; break; }
                    if (provided) { root[b] = true; break; }
                }
            }
        }
        int nv = rules.Vehicles.Count;
        var veh = new bool[nv];
        for (int v = 0; v < nv; v++)
        {
            VehicleType vt = rules.Vehicles[v];
            veh[v] = vt.HarvestCapacity > 0
                || (vt.DeploysInto >= 0 && vt.DeploysInto < nb && root[vt.DeploysInto])
                || (vt.UnpacksInto >= 0 && vt.UnpacksInto < nb && root[vt.UnpacksInto]);
        }
        _lifelineVehicle = veh;
        _lifelineBuilding = root;
    }

    /// <summary>True if <paramref name="player"/> owns a production structure, a founder or a harvester (alive; a flipped ruin does not count).</summary>
    private bool HasRebuildLifeline(byte player)
    {
        EnsureLifelineTypes();
        bool[] bld = _lifelineBuilding!, veh = _lifelineVehicle!;
        for (int i = _buildings.Slots.NextAlive(1); i < _buildings.Capacity; i = _buildings.Slots.NextAlive(i + 1))
            if (_buildings.Player[i] == player && _buildings.Health[i] > 0
                && _garrison.HomeOwner[i] == GarrisonState.NoOwner && bld[_buildings.TypeIndex[i]]) return true;
        for (int v = _units.Slots.NextAlive(1); v < _units.Capacity; v = _units.Slots.NextAlive(v + 1))
        {
            if (_units.Player[v] != player || _units.Health[v] <= 0) continue;
            int t = _units.TypeIndex[v];
            if (_rigs.IsPackedRig(v))
            {
                int into = UnpackTypeOf(v);   // a packed rig founds the type it was packed from
                if (into >= 0 && into < bld.Length && bld[into]) return true;
            }
            else if (veh[t] && !(Tick >= SimConstants.CommandShipBaseTicks && IsSeaFounder(_units.Player[v], t))) return true;   // PT-8 (D-423): an unlanded Command Ship is a lifeline for 5 minutes only
        }
        return false;
    }

    /// <summary>PT-8 (D-423): a founder that sails (the Expedition Command Ship): it lands later, but a ship that never lands is no base after 5 minutes.</summary>
    private bool IsSeaFounder(byte owner, int vehicleType)
    {
        VehicleType vt = RulesOf(owner).Vehicles[vehicleType];
        return vt.Locomotion == Locomotion.Naval && vt.DeploysInto >= 0;
    }

    /// <summary>PT-47 (D-426): whole seconds left on the player's no-rebuild clock while it runs (it is above 0 only then), else 0. Read-only view data.</summary>
    public int NoRebuildSecondsLeft(byte player)
    {
        if (!Setup.NoRebuildDefeat || _players.Defeated[player]) return 0;
        int ticks = _production.NoRebuildTicks[player];
        if (ticks <= 0) return 0;
        return Math.Max(1, (SimConstants.NoRebuildDefeatTicks - ticks + SimConstants.TicksPerSecond - 1) / SimConstants.TicksPerSecond);
    }

    /// <summary>Per tick, after the old defeat rule: advances or resets each live player's clock and defeats at the limit.</summary>
    private void UpdateNoRebuildDefeat()
    {
        if (!Setup.NoRebuildDefeat) return;
        for (int p = 0; p < _players.Count; p++)
        {
            if (_players.IsNeutral((byte)p) || _players.Defeated[p] || !_production.EverHadBase[p] || _players.KeepAlive[p]) continue;   // S47 C-06
            if (HasRebuildLifeline((byte)p)) { _production.NoRebuildTicks[p] = 0; continue; }
            if (++_production.NoRebuildTicks[p] >= SimConstants.NoRebuildDefeatTicks) _players.Defeated[p] = true;
        }
    }
}
