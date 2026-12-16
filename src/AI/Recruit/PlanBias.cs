// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;

namespace Rts.AI.Recruit;

/// <summary>
/// S56 A-09 (design 23): a build plan's opener and tempo as knob values for the managers. A pure function of (opener, tempo), rebuilt every Think
/// and never stored. <see cref="Plain"/> (no plan) leaves every manager on the exact values it used before plans existed. Integer math only.
/// </summary>
internal readonly record struct PlanBias
{
    /// <summary>True when a plan is in force.</summary>
    public bool Set { get; init; }
    /// <summary>Multiplier (permille) on the tier's expansion tick.</summary>
    public int ExpansionPermille { get; init; }
    /// <summary>Multiplier (permille) on the timings (tempo): expansion and tier-gate ticks.</summary>
    public int TempoPermille { get; init; }
    /// <summary>Unit spending targets (permille, sum 1000).</summary>
    public int InfantryShare { get; init; }
    /// <summary>Vehicle spending target (permille).</summary>
    public int VehicleShare { get; init; }
    /// <summary>Aircraft spending target (permille).</summary>
    public int AirShare { get; init; }
    /// <summary>S59 (D-383): army units (field, home and detached) before the plan's late tech steps (tier-3 gate, superweapon) are built; 0 = no hold.</summary>
    public int ArmyBeforeLateTech { get; init; }

    /// <summary>The values with no plan.</summary>
    public static PlanBias Plain { get; } = new() { Set = false, ExpansionPermille = 1000, TempoPermille = 1000, InfantryShare = 0, VehicleShare = 0, AirShare = 0 };

    /// <summary>Air share from which aircraft are built even by a tier without the air flag, and the aircraft cap grows.</summary>
    public const int AirMinShare = 150;   // (tune)

    /// <summary>Expansion base tick for a tier whose own expansion_tick is 0 (never). Q-s56-1 confirmed by the owner (D-400).</summary>
    public const int DefaultExpansionBase = 4800;   // (tune)

    /// <summary>The knobs for an opener at a tempo.</summary>
    public static PlanBias For(OpenerDef o, BuildTempo tempo, OpenerCatalog catalog) => new()
    {
        Set = true, ExpansionPermille = o.ExpansionTickPermille, TempoPermille = catalog.TempoPermille(tempo),
        InfantryShare = o.InfantrySharePermille, VehicleShare = o.VehicleSharePermille, AirShare = o.AirSharePermille,
        ArmyBeforeLateTech = o.ArmyBeforeLateTech,
    };

    /// <summary>The expansion tick in force for a tier's own <paramref name="tierTick"/> (0 = never stays 0 without a plan).</summary>
    public int ExpansionTick(int tierTick)
    {
        if (!Set) return tierTick;
        long bas = tierTick > 0 ? tierTick : DefaultExpansionBase;
        return (int)Math.Max(1, bas * ExpansionPermille / 1000 * TempoPermille / 1000);
    }

    /// <summary>True when aircraft are wanted by the plan.</summary>
    public bool WantsAir => Set && AirShare >= AirMinShare;
}
