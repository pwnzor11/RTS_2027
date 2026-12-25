// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Data;

/// <summary>
/// S29 (BAL-S29): optional per-faction AI build levers read from <c>[faction.&lt;id&gt;]</c> of data/ai/difficulty.toml. Profile values only (no AI state, nothing to save).
/// The defaults equal the former <c>TierPlanner</c> constants, so a faction without the keys plays exactly as before.
/// </summary>
/// <param name="ArmyBeforeTech">Army size before the research structure and the tier-2 gate are added (<c>army_before_tech</c>).</param>
/// <param name="ArmyBeforeAdapt">Army size before AdaptBuild adds production or defence (<c>army_before_adapt</c>).</param>
/// <param name="AdaptCash">Funds at which AdaptBuild adds a barracks / factory (<c>adapt_cash</c>).</param>
/// <param name="AdaptMaxProduction">Most barracks and most factories AdaptBuild grows to (<c>adapt_max_production</c>).</param>
/// <param name="Tier2GateTick">Tick from which the tier-2 gate is added (<c>tier2_gate_tick</c>).</param>
/// <param name="AdaptBuild">0 or 1 forces the AdaptBuild flag for this faction at every tier; -1 (key missing) keeps the tier's own flag (<c>adapt_build</c>; only the tier-5 table sets it).</param>
public sealed record FactionTuning(int ArmyBeforeTech, int ArmyBeforeAdapt, int AdaptCash, int AdaptMaxProduction, int Tier2GateTick, int AdaptBuild = -1)
{
    /// <summary>The former constants: 30, 30, 1500, 2, 3600.</summary>
    public static FactionTuning Default { get; } = new(30, 30, 1500, 2, 3600, -1);

    // s39 (M13-38): rich-side production growth (TierPlanner.AdaptBuild); 0 = off, so a missing key plays as before.
    /// <summary>Funds (cash + stored) at which AdaptBuild skips the army gate and grows production to <see cref="AdaptRichMax"/>; 0 = off (<c>adapt_rich_cash</c>).</summary>
    public int AdaptRichCash { get; init; } = 0;
    /// <summary>The most barracks and factories a rich AI grows to (<c>adapt_rich_max</c>; only read while <see cref="AdaptRichCash"/> is set).</summary>
    public int AdaptRichMax { get; init; } = 3;

    // s39 (M13-37): Directorate Bore levers (DirectorateTactics); the defaults are the former constants, so a missing key plays as before.
    /// <summary>Bores bought over a whole game; 0 = the AI never buys one (<c>bore_max</c>).</summary>
    public int BoreMax { get; init; } = 5;
    /// <summary>Army size before the first Bore is bought (<c>bore_army</c>).</summary>
    public int BoreArmy { get; init; } = 4;
    /// <summary>Ticks between Bore purchases (<c>bore_gap_ticks</c>).</summary>
    public int BoreGapTicks { get; init; } = 1500;
    /// <summary>Cells short of the enemy target at which a forward Hatch is dug (<c>bore_dig_short</c>).</summary>
    public int BoreDigShort { get; init; } = 15;
    /// <summary>Where Hatches go: 0 alternate enemy side / ore field, 1 ore field only, 2 enemy side only (<c>bore_sites</c>).</summary>
    public int BoreSites { get; init; } = 0;
    /// <summary>Funds (cash + stored) needed beyond the Bore's cost before one is bought (<c>bore_min_cash</c>; the built-in cushion is 200).</summary>
    public int BoreMinCash { get; init; } = 200;

    // s41 (M13-42): unit lists as data. null (key missing) keeps the faction's built-in list (RecruitFaction), so a faction without the keys plays as before.
    /// <summary>Tier-1 infantry bag (<c>infantry_bag</c>); null = built-in.</summary>
    public IReadOnlyList<string>? InfantryBag { get; init; }
    /// <summary>Tier-1 vehicle bag (<c>vehicle_bag</c>); null = built-in.</summary>
    public IReadOnlyList<string>? VehicleBag { get; init; }
    /// <summary>Infantry added at tech tier 2 (<c>infantry_tier2</c>); null = built-in.</summary>
    public IReadOnlyList<string>? InfantryTier2 { get; init; }
    /// <summary>Vehicles added at tech tier 2 (<c>vehicle_tier2</c>); null = built-in.</summary>
    public IReadOnlyList<string>? VehicleTier2 { get; init; }
    /// <summary>Vehicles added at tech tier 3 (<c>vehicle_tier3</c>); null = built-in.</summary>
    public IReadOnlyList<string>? VehicleTier3 { get; init; }
    /// <summary>s70 (M21-01): infantry the <c>roster_mix</c> share picks from (<c>roster_infantry</c>); null = built-in.</summary>
    public IReadOnlyList<string>? RosterInfantry { get; init; }
    /// <summary>s70 (M21-01): vehicles the <c>roster_mix</c> share picks from (<c>roster_vehicles</c>); null = built-in.</summary>
    public IReadOnlyList<string>? RosterVehicles { get; init; }

    // s44 (M16-M-03): Expedition naval levers (ExpeditionTactics, TierPlanner). All default to 0 = the old behaviour; see data/ai/difficulty.toml [faction.expedition].
    /// <summary>First profile tier that uses the Drydock, heavy ships and the Minelayer (<c>naval_min_tier</c>; 0 = never).</summary>
    public int NavalMinTier { get; init; } = 0;
    /// <summary>Cruisers wanted once a Drydock stands (<c>naval_cruisers</c>); raises the tier's own plan, never lowers it.</summary>
    public int NavalCruisers { get; init; } = 0;
    /// <summary>Carriers wanted once a Drydock stands (<c>naval_carriers</c>); raises the tier's own plan, never lowers it.</summary>
    public int NavalCarriers { get; init; } = 0;
    /// <summary>Minelayers wanted at most (<c>naval_minelayers</c>; built only while a Shipyard stands).</summary>
    public int NavalMinelayers { get; init; } = 0;
    /// <summary>An idle ship below this health percent sails to an own Drydock and returns repaired (<c>naval_return_pct</c>; 0 = off).</summary>
    public int NavalReturnPct { get; init; } = 0;

    // s71 (M22, D-443): specialists (SpecialistManager). All off by default.
    /// <summary>Structures added once the army stands, one at a time; an id listed twice is built twice (<c>extra_structures</c>).</summary>
    public IReadOnlyList<string>? ExtraStructures { get; init; }
    /// <summary>Most mobile anti-air vehicles alive once enemy aircraft were seen (<c>mobile_aa_max</c>).</summary>
    public int MobileAaMax { get; init; }
    /// <summary>Most airships that hunt ships alive once an enemy ship was seen (<c>fleet_hunter_max</c>).</summary>
    public int FleetHunterMax { get; init; }
    /// <summary>Most siege guns alive, packed or not, once an enemy defence is known (<c>field_gun_max</c>).</summary>
    public int FieldGunMax { get; init; }
    /// <summary>S73 (D-451): the support roles this side may use (<c>support_roles</c>: engineer, transport, recon, cleanup, tow, diver); null = all.</summary>
    public IReadOnlyList<string>? SupportRoles { get; init; }
    /// <summary>S73 (M23-07): 1 = a wave does not turn back on its losses while the enemy counts as beaten (no army left to speak of); 0 = it does (<c>finish_beaten</c>).</summary>
    public int FinishBeaten { get; init; }

    /// <summary>S74 (D-456): 1 = a beaten AI of this faction surrenders in skirmish and LAN games (the default); 0 = it plays to its last structure (<c>surrender</c>).</summary>
    public int Surrender { get; init; } = 1;
}

/// <summary>
/// S55 (M16-A-06): the <see cref="FactionTuning"/> keys one <c>[matchup...]</c> table names; a null field leaves the faction's own value.
/// <see cref="DifficultyLoader"/> fills it with the same key names, ranges and errors as a <c>[faction.&lt;id&gt;]</c> table.
/// </summary>
public sealed record TuningPatch
{
    public int? ArmyBeforeTech { get; init; }
    public int? ArmyBeforeAdapt { get; init; }
    public int? AdaptCash { get; init; }
    public int? AdaptMaxProduction { get; init; }
    public int? Tier2GateTick { get; init; }
    public int? AdaptBuild { get; init; }
    public int? AdaptRichCash { get; init; }
    public int? AdaptRichMax { get; init; }
    public int? BoreMax { get; init; }
    public int? BoreArmy { get; init; }
    public int? BoreGapTicks { get; init; }
    public int? BoreDigShort { get; init; }
    public int? BoreSites { get; init; }
    public int? BoreMinCash { get; init; }
    public IReadOnlyList<string>? InfantryBag { get; init; }
    public IReadOnlyList<string>? VehicleBag { get; init; }
    public IReadOnlyList<string>? InfantryTier2 { get; init; }
    public IReadOnlyList<string>? VehicleTier2 { get; init; }
    public IReadOnlyList<string>? VehicleTier3 { get; init; }
    public IReadOnlyList<string>? RosterInfantry { get; init; }
    public IReadOnlyList<string>? RosterVehicles { get; init; }
    public int? NavalMinTier { get; init; }
    public int? NavalCruisers { get; init; }
    public int? NavalCarriers { get; init; }
    public int? NavalMinelayers { get; init; }
    public int? NavalReturnPct { get; init; }
    public IReadOnlyList<string>? ExtraStructures { get; init; }
    public int? MobileAaMax { get; init; }
    public int? FleetHunterMax { get; init; }
    public int? FieldGunMax { get; init; }
    public IReadOnlyList<string>? SupportRoles { get; init; }
    public int? FinishBeaten { get; init; }
    public int? Surrender { get; init; }

    /// <summary>True when no key is named.</summary>
    public bool IsEmpty => this == new TuningPatch();

    /// <summary><paramref name="t"/> with every named key replaced.</summary>
    public FactionTuning Apply(FactionTuning t) => t with
    {
        ArmyBeforeTech = ArmyBeforeTech ?? t.ArmyBeforeTech, ArmyBeforeAdapt = ArmyBeforeAdapt ?? t.ArmyBeforeAdapt, AdaptCash = AdaptCash ?? t.AdaptCash,
        AdaptMaxProduction = AdaptMaxProduction ?? t.AdaptMaxProduction, Tier2GateTick = Tier2GateTick ?? t.Tier2GateTick, AdaptBuild = AdaptBuild ?? t.AdaptBuild,
        AdaptRichCash = AdaptRichCash ?? t.AdaptRichCash, AdaptRichMax = AdaptRichMax ?? t.AdaptRichMax,
        BoreMax = BoreMax ?? t.BoreMax, BoreArmy = BoreArmy ?? t.BoreArmy, BoreGapTicks = BoreGapTicks ?? t.BoreGapTicks, BoreDigShort = BoreDigShort ?? t.BoreDigShort,
        BoreSites = BoreSites ?? t.BoreSites, BoreMinCash = BoreMinCash ?? t.BoreMinCash,
        InfantryBag = InfantryBag ?? t.InfantryBag, VehicleBag = VehicleBag ?? t.VehicleBag, InfantryTier2 = InfantryTier2 ?? t.InfantryTier2,
        VehicleTier2 = VehicleTier2 ?? t.VehicleTier2, VehicleTier3 = VehicleTier3 ?? t.VehicleTier3,
        RosterInfantry = RosterInfantry ?? t.RosterInfantry, RosterVehicles = RosterVehicles ?? t.RosterVehicles,
        NavalMinTier = NavalMinTier ?? t.NavalMinTier, NavalCruisers = NavalCruisers ?? t.NavalCruisers, NavalCarriers = NavalCarriers ?? t.NavalCarriers,
        NavalMinelayers = NavalMinelayers ?? t.NavalMinelayers, NavalReturnPct = NavalReturnPct ?? t.NavalReturnPct,
        ExtraStructures = ExtraStructures ?? t.ExtraStructures, MobileAaMax = MobileAaMax ?? t.MobileAaMax, FleetHunterMax = FleetHunterMax ?? t.FleetHunterMax,
        FieldGunMax = FieldGunMax ?? t.FieldGunMax, SupportRoles = SupportRoles ?? t.SupportRoles, FinishBeaten = FinishBeaten ?? t.FinishBeaten, Surrender = Surrender ?? t.Surrender,
    };
}
