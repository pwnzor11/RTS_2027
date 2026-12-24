// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Sim.Rules;

/// <summary>
/// Sim-side building type. Footprint in cells; Power: positive = produces, negative = drains.
/// Optional M2 fields (init-only): Category, Produces (null = none), BuildTime (0 = derive from cost), Storage,
/// Refinery, Dock (cell relative to the footprint's top-left), Exit (relative cell; default just below the footprint
/// middle), FreeUnit (vehicle index spawned with a refinery, -1 = none), Wall, NeedsPower.
/// </summary>
public sealed record BuildingType(string Id, int FootprintW, int FootprintH, int MaxHealth, ArmorClass Armor,
    int Sight, int PrimaryWeapon, int Cost, int Power, IReadOnlyList<string> Prerequisites,
    IReadOnlyList<string> Provides)
{
    private readonly CellCoord? _exit;

    /// <summary>Which build queue this structure is built from.</summary>
    public ProductionCategory Category { get; init; } = ProductionCategory.Structure;

    /// <summary>The unit category this building produces, or null.</summary>
    public ProductionCategory? Produces { get; init; }

    /// <summary>Build time in ticks; 0 = derive from cost (<see cref="SimRules.BuildTicks"/>).</summary>
    public int BuildTime { get; init; }

    /// <summary>Credits of storage this building adds.</summary>
    public int Storage { get; init; }

    /// <summary>True if harvesters unload here.</summary>
    public bool Refinery { get; init; }

    /// <summary>Unload cell relative to the footprint's top-left.</summary>
    public CellCoord Dock { get; init; }

    /// <summary>Unit exit cell relative to the footprint's top-left; default is (FootprintW/2, FootprintH).</summary>
    public CellCoord Exit { get => _exit ?? DefaultExit(); init => _exit = value; }

    /// <summary>Same as <see cref="Exit"/>: the explicit exit or the default just below the footprint middle.</summary>
    public CellCoord ExitOrDefault() => Exit;

    /// <summary>True if an exit was set explicitly (rather than defaulted).</summary>
    public bool HasExplicitExit => _exit.HasValue;

    /// <summary>Vehicle type index delivered free with this building, or -1.</summary>
    public int FreeUnit { get; init; } = -1;

    /// <summary>True for wall segments (1x1, cannot produce).</summary>
    public bool Wall { get; init; }

    /// <summary>True if this building stops working on low power (defences).</summary>
    public bool NeedsPower { get; init; }

    /// <summary>False for structures that can't be produced from a queue (e.g. the starting Construction Yard). Default true.</summary>
    public bool Buildable { get; init; } = true;

    // ---- schema v3 (M3-01, design 05 §1–§4). Defaults keep pre-M3 behaviour. -------------------------

    /// <summary>Owning faction (TOML <c>faction</c>; default from the id prefix <c>auth_</c>/<c>dir_</c>, else Authority).</summary>
    public Faction Faction { get; init; }

    /// <summary>Largest tunnel size this building admits as a network entrance (TOML <c>entrance</c> none|S|M); None = not an entrance.</summary>
    public TunnelSize Entrance { get; init; }

    /// <summary>Ticks to draw in one tunnel point at this entrance (Hatch class 20, Bore Head class 13). Default 20.</summary>
    public int TicksPerPoint { get; init; } = 20;

    /// <summary>Upgrades (ProductionCategory.Upgrade) are researched here.</summary>
    public bool Researches { get; init; }

    /// <summary>Gate wall piece (1×1, also a wall): passable for the owner's team, a wall for everyone else; always part of the seal.</summary>
    public bool Gate { get; init; }

    /// <summary>Seismograph radius in cells: reveals enemy burrowed units and in-progress telegraphs to the owner (0 = none).</summary>
    public int SeismicRadius { get; init; }

    /// <summary>s71 (M22): radius in cells in which this building reveals stealthed enemies (Listening Gallery; TOML <c>stealth_radius</c>, 0 = none).</summary>
    public int StealthRadius { get; init; }

    /// <summary>s71 (M22): an armed defence that packs into a vehicle (the Long Sling Rig). It is a gun, not a base: neither form keeps a player alive,
    /// it uses the supply of its vehicle in both forms, and a base that moves leaves it where it stands.</summary>
    public bool IsFieldGun => PacksInto >= 0 && Category == ProductionCategory.Defence;

    /// <summary>This building's sight reveals cells inside a Blackout cloud (Searchlight).</summary>
    public bool SeesThroughBlackout { get; init; }

    /// <summary>Static Broadcast radius in cells: hides those cells on enemy minimaps (view only; 0 = none).</summary>
    public int JamRadius { get; init; }

    /// <summary>Superweapon id fired with the Special command, or "" for none (M3-13 interprets it).</summary>
    public string Superweapon { get; init; } = "";

    /// <summary>Ticks for the superweapon to charge (0 with no superweapon).</summary>
    public int SuperweaponChargeTicks { get; init; }

    /// <summary>When positive, firing needs an own finished entrance within this many cells of the target (Sunrise Device: 8).</summary>
    public int SuperweaponEntranceRange { get; init; }

    /// <summary>Building type index this building upgrades in place into with the Upgrade command (TOML <c>morphs_into</c>, a
    /// building id; Hatch to Bore Head), or -1 for none (M3-03).</summary>
    public int MorphsInto { get; init; } = -1;

    /// <summary>Ticks the in-place upgrade takes (TOML <c>morph_ticks</c>); 0 = derive from the cost difference (M3-03).</summary>
    public int MorphTicks { get; init; }

    // ---- schema v4 (M4-01, design 08 §3–§4). Defaults keep M3 behaviour. ------------------------------

    /// <summary>Tech tier 1..3 (TOML <c>tier</c>, default 1).</summary>
    public int Tier { get; init; } = 1;

    /// <summary>Soldiers this building can hold (TOML <c>garrison</c> 0..10, default 0 = not garrisonable).</summary>
    public int Garrison { get; init; }

    /// <summary>Leptons added to an occupant's weapon range (TOML <c>garrison_range_bonus</c>, default 256 = one cell).</summary>
    public int GarrisonRangeBonus { get; init; } = 256;

    /// <summary>Occupant reload multiplier per mille (TOML <c>garrison_rof_permille</c>, default 750).</summary>
    public int GarrisonRofPermille { get; init; } = 750;

    private CellCoord DefaultExit() => new(FootprintW / 2, FootprintH);

    // ---- schema v5 (M6-02, docs/design/10_m6_plan.md §3.2). Every default is "off". -------------------

    /// <summary>Rig: vehicle type index the Pack command turns this building into, or -1 (TOML <c>packs_into</c>, a vehicle id).</summary>
    public int PacksInto { get; init; } = -1;

    /// <summary>Ticks the packing takes (TOML <c>pack_ticks</c>, 0 = off).</summary>
    public int PackTicks { get; init; }

    // ---- schema v7 (SUP-1, docs/design/13_supply_cap.md §4). ---------------------------------------------

    /// <summary>Supply cap this building adds while completed, unpacked and alive (TOML <c>supply_provided</c>, default 0).</summary>
    public int SupplyProvided { get; init; }

    /// <summary>Cap contribution of an unstocked Expedition store (TOML <c>supply_unstocked</c>); -1 = same as <see cref="SupplyProvided"/>.
    /// Parsed only: no behaviour until the Expedition lands.</summary>
    public int SupplyUnstocked { get; init; } = -1;

    // ---- schema v8 (M7-02, docs/design/11_m7_plan.md §2.3). Every default is "off". ----------------------

    /// <summary>Quay, shipyard, anchorage or drydock: stands on the shoreline, so some footprint cells must be water (TOML <c>water_building</c>).
    /// Every other structure may not stand on Water or Shallow.</summary>
    public bool WaterBuilding { get; init; }

    /// <summary>Row-major footprint mask, <c>FootprintW * FootprintH</c> entries, true = this cell must be water (deep or shallow) and false =
    /// it must be land (TOML <c>water</c>, 0/1 per cell). Empty when the building has no mask: a <see cref="WaterBuilding"/> then needs every
    /// cell on water.</summary>
    public IReadOnlyList<bool> WaterMask { get; init; } = Array.Empty<bool>();

    /// <summary>M-03: a Drydock: a vehicle producer that builds only the ships naming it in <see cref="VehicleType.BuiltAt"/>, and is no general
    /// vehicle factory (TOML <c>heavy_yard</c>, default false; needs <c>produces = "vehicle"</c>).</summary>
    public bool HeavyYard { get; init; }

    /// <summary>M-03: friendly ships within <see cref="ShipRepairRadius"/> cells of the footprint heal this many permille of their max HP per
    /// 10 ticks, at the economy's repair cost (TOML <c>ship_repair_permille</c>, default 0 = none).</summary>
    public int ShipRepairPermille { get; init; }

    /// <summary>M-03: reach in cells beyond the footprint of the ship repair (TOML <c>ship_repair_radius</c>, default 2).</summary>
    public int ShipRepairRadius { get; init; } = 2;

    /// <summary>Counts as a beachhead source: Expedition structures may be placed within <see cref="BeachheadRadius"/> cells of a live one
    /// (TOML <c>beachhead_source</c>).</summary>
    public bool BeachheadSource { get; init; }

    /// <summary>Beachhead zone radius in cells (TOML <c>beachhead_radius</c>, 0 = none; needs <see cref="BeachheadSource"/>).</summary>
    public int BeachheadRadius { get; init; }

    /// <summary>M7-06: receives home shipments (an Anchorage): supply tenders sail to it and pay out on arrival (TOML <c>shipment_dock</c>,
    /// default false; needs <see cref="WaterBuilding"/>).</summary>
    public bool ShipmentDock { get; init; }

    /// <summary>Simfu-4: radius in cells in which this building detects submerged vessels for its team (TOML <c>sonar_radius</c>,
    /// default 0 = none), like <see cref="VehicleType.SonarRadius"/>.</summary>
    public int SonarRadius { get; init; }
}
