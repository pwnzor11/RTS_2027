// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Tomlyn;
using Tomlyn.Model;

namespace Rts.Data;

/// <summary>
/// Loads data/ai/difficulty.toml into the five <see cref="DifficultyProfile"/> tiers. Same style as
/// <see cref="RulesLoader"/>: integers only (flags are 0/1), unknown keys are problems, all problems are collected
/// and thrown together as a <see cref="RulesException"/>. All five tiers are required.
/// </summary>
public static class DifficultyLoader
{
    /// <summary>File name inside data/ai.</summary>
    public const string FileName = "difficulty.toml";

    /// <summary>Tier ids in tier order (tier = index + 1).</summary>
    public static readonly IReadOnlyList<string> TierIds = ["recruit", "regular", "veteran", "elite", "commissar"];

    private static readonly string[] Keys =
    [
        "tier", "decision_interval_ticks", "command_delay_ticks", "scout_info_age_ticks", "attack_threshold",
        "focus_fire", "retreat_health_pct", "expansion_tick", "superweapons", "multi_front", "build_repertoire",
        // M3-11 capability flags and numbers (optional)
        "repair", "replace_harvesters", "respond_to_attacks", "scatter", "enemy_aware_mix", "two_pronged", "counter_defences",
        "air", "scouting", "harass", "use_upgrades", "adapt_build", "harvester_target",
        // M4-16 s12 ladder
        "attack_ratio_pct", "predicted_retreat", "retreat_ratio_pct",
        // S15 lbknob: credits kept in hand before a unit is bought (pacing)
        "unit_reserve", "army_cap", "army_cap_until_tick",
        // s40 (M4-16): tier-2/3 unit types join the bags without respond_to_attacks
        "grow_bags",
        // s41 (M13-45): committed waves call up idle troops and search the map
        "wave_reinforce_ticks", "wave_search",
        // s44 (A-02): supply margin moved from a code table to data
        "supply_margin",
        // s68 (D-434): share of the unit credits spent on the whole combat roster
        "roster_mix",
        // S73 (D-451): most percent of the unit credits spent on support crews
        "support_crews",
    ];

    /// <summary>S15 lbknob: the profile keys a <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> table may override (numbers the AI reads at run time; the driver's
    /// decision interval / command delay and the capability flags stay with the shared tier).</summary>
    public static readonly IReadOnlyList<string> OverrideKeys =
    [
        "attack_threshold", "attack_ratio_pct", "expansion_tick", "harvester_target", "retreat_health_pct", "retreat_ratio_pct", "unit_reserve", "army_cap", "army_cap_until_tick",
        "respond_to_attacks",   // M4-16 s38: Authority tiers 2+ do better without the defence-response code path
        "grow_bags",   // s40: tier-2/3 unit types without respond_to_attacks
        "roster_mix",   // s68 (D-434)
        "support_crews",   // S73 (D-451)
        "wave_reinforce_ticks", "wave_search",   // s41 (M13-45)
        "build_repertoire",   // s62 (B-04): a faction's own fixed build order at one tier (ids of that faction; the shared tier's list is another faction's)
    ];

    /// <summary>The data/ai/difficulty.toml beside the nearest data/rules above <paramref name="startDirectory"/>, or null.</summary>
    public static string? FindFile(string startDirectory)
    {
        string? rules = RulesLocator.FindRulesDir(startDirectory);
        return rules is null ? null : PathBesideRules(rules);
    }

    /// <summary>The difficulty file path for a rules directory (data/ai/difficulty.toml next to data/rules).</summary>
    public static string PathBesideRules(string rulesDir) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(rulesDir)) ?? ".", "ai", FileName);

    /// <summary>Loads the five tiers from <paramref name="path"/>, ordered by tier.</summary>
    /// <exception cref="RulesException">The file is missing, unparseable or invalid.</exception>
    public static IReadOnlyList<DifficultyProfile> Load(string path)
    {
        string file = FileName;
        if (!File.Exists(path)) throw new RulesException(file, "<file>", "file not found");
        TomlTable root;
        try
        {
            root = TomlSerializer.Deserialize<TomlTable>(File.ReadAllText(path))!;
        }
        catch (TomlException ex)
        {
            throw new RulesException(file, "<parse>", ex.Message);
        }

        var problems = new List<RulesProblem>();
        foreach (var kv in root)
            if (kv.Key != FactionTable && kv.Key != MatchupTable && Array.IndexOf(TierIds.ToArray(), kv.Key) < 0)
                problems.Add(new RulesProblem(file, kv.Key, "unknown tier id (expected recruit, regular, veteran, elite or commissar)"));

        var overrides = new List<(int Faction, int Tier, TomlTable Table, string Id)>();
        FactionAiKeys factionKeys = ParseFactions(root, file, problems, overrides);
        factionKeys = factionKeys with { Matchups = ParseMatchups(root, file, problems) };   // S51 D-353
        OpenerCatalog openers = OpenerCatalog.Empty;   // S56 A-09: data/ai/openers.toml beside this file (a missing file = none)
        try { openers = OpenerCatalog.Load(Path.GetDirectoryName(Path.GetFullPath(path)) ?? "."); }
        catch (RulesException ex) { problems.AddRange(ex.Problems); }
        var result = new List<DifficultyProfile>();
        for (int t = 0; t < TierIds.Count; t++)
        {
            string id = TierIds[t];
            if (!root.TryGetValue(id, out object? raw)) { problems.Add(new RulesProblem(file, id, "tier is required")); continue; }
            if (raw is not TomlTable table) { problems.Add(new RulesProblem(file, id, "expected a [table]")); continue; }
            DifficultyProfile? p = Parse(id, t + 1, table, file, problems);
            if (p is not null) result.Add(p with { FactionKeys = factionKeys, Openers = openers });
        }

        result = ApplyOverrides(result, overrides, file, problems);
        if (problems.Count > 0) throw new RulesException(problems);
        return result;
    }

    /// <summary>Name of the optional per-faction table group: <c>[faction.directorate]</c> etc.</summary>
    public const string FactionTable = "faction";

    /// <summary>S51 (D-353): name of the optional matchup table group: <c>[matchup.layout2.expedition.directorate]</c> etc.</summary>
    public const string MatchupTable = "matchup";

    /// <summary>S51 (D-353): the per-faction keys a matchup table may set.</summary>
    public static readonly IReadOnlyList<string> MatchupKeys = ["harass_min_army", "siege_commit_ratio", "aa_needs_air", "retreat_floor_pct", "aa_cap_before_air", "mopup_hunt"];

    private static IReadOnlyList<MatchupOverride> ParseMatchups(TomlTable root, string file, List<RulesProblem> problems)
    {
        var list = new List<MatchupOverride>();
        if (!root.TryGetValue(MatchupTable, out object? raw)) return list;
        if (raw is not TomlTable group) { problems.Add(new RulesProblem(file, MatchupTable, "expected a [table]")); return list; }
        foreach (var lk in group)
        {
            string lid = MatchupTable + "." + lk.Key;
            int layout = lk.Key switch { "layout1" => 1, "layout2" => 2, _ => 0 };
            if (layout == 0) { problems.Add(new RulesProblem(file, lid, "unknown layout (expected layout1 or layout2)")); continue; }
            if (lk.Value is not TomlTable byFaction) { problems.Add(new RulesProblem(file, lid, "expected a [table]")); continue; }
            foreach (var fk in byFaction)
            {
                string fid = lid + "." + fk.Key;
                int bi = Array.IndexOf(MapFile.BiomeKeys, fk.Key);
                if (bi >= 0)   // S55 (M16-A-06): [matchup.layout<n>.<biome>.<faction>.<enemy>]
                {
                    if (fk.Value is not TomlTable byFac) { problems.Add(new RulesProblem(file, fid, "expected a [table]")); continue; }
                    foreach (var fk2 in byFac) ParseMatchupFaction(fid, fk2, layout, (Biome)bi, file, problems, list);
                    continue;
                }
                ParseMatchupFaction(lid, fk, layout, null, file, problems, list);
            }
        }
        return list;
    }

    private static void ParseMatchupFaction(string parentId, KeyValuePair<string, object> fk, int layout, Biome? biome, string file, List<RulesProblem> problems, List<MatchupOverride> list)
    {
        string fid = parentId + "." + fk.Key;
        int f = Array.IndexOf(FactionIds.ToArray(), fk.Key);
        if (f < 0) { problems.Add(new RulesProblem(file, fid, biome is null ? "unknown faction id (expected authority, directorate, left_behind or expedition, or a biome: " + string.Join(", ", MapFile.BiomeKeys) + ")" : "unknown faction id (expected authority, directorate, left_behind or expedition)")); return; }
        if (fk.Value is not TomlTable byEnemy) { problems.Add(new RulesProblem(file, fid, "expected a [table]")); return; }
        foreach (var ek in byEnemy)
        {
            string id = fid + "." + ek.Key;
            int e = Array.IndexOf(FactionIds.ToArray(), ek.Key);
            if (e < 0) { problems.Add(new RulesProblem(file, id, "unknown enemy faction id (expected authority, directorate, left_behind or expedition)")); continue; }
            if (ek.Value is not TomlTable t) { problems.Add(new RulesProblem(file, id, "expected a [table]")); continue; }
            var tiers = new List<TierPatch>();
            foreach (var key in t)
            {
                if (key.Value is TomlTable sub && key.Key.StartsWith("tier", StringComparison.Ordinal))   // S64: [matchup....<enemy>.tier<N>]
                {
                    int tier = TierOf(key.Key);
                    if (tier == 0) problems.Add(new RulesProblem(file, id + "." + key.Key, "unknown tier id (expected tier1, tier2, tier3, tier4 or tier5)"));
                    else if (ParseTierPatch(sub, tier, f, id + "." + key.Key, file, problems) is { } patch) tiers.Add(patch);
                    continue;
                }
                if (Array.IndexOf(MatchupKeys.ToArray(), key.Key) < 0 && Array.IndexOf(TuningKeys, key.Key) < 0) problems.Add(new RulesProblem(file, id + "." + key.Key, "unknown key (a matchup table may set: " + string.Join(", ", MatchupKeys) + ", " + string.Join(", ", TuningKeys) + ", or a tier1..tier5 subtable)"));
            }
            list.Add(new MatchupOverride(layout, FactionEnum[f], FactionEnum[e],
                HarassMinArmy: OptN(t, id, "harass_min_army", 1, 1000, file, problems),
                SiegeCommit: OptN(t, id, "siege_commit_ratio", 0, 10000, file, problems),
                AaNeedsAir: OptN(t, id, "aa_needs_air", 0, 1, file, problems),
                RetreatFloor: OptN(t, id, "retreat_floor_pct", 0, 100, file, problems),
                AaCapBeforeAir: OptN(t, id, "aa_cap_before_air", 0, 100, file, problems),
                MopupHunt: OptN(t, id, "mopup_hunt", 0, 1, file, problems),
                Biome: biome, Tuning: ParseTuningPatch(t, id, file, problems) is { IsEmpty: false } tp ? tp : null, Tiers: tiers.Count > 0 ? tiers : null));
        }
    }

    /// <summary>s70 (M21-02): the unit-list keys a matchup tier subtable may set besides <see cref="OverrideKeys"/>.</summary>
    public static readonly IReadOnlyList<string> UnitListKeys = ["infantry_bag", "vehicle_bag", "infantry_tier2", "vehicle_tier2", "vehicle_tier3", "roster_infantry", "roster_vehicles",
        "extra_structures", "mobile_aa_max", "fleet_hunter_max", "field_gun_max",   // s71 M22
        "support_roles", "finish_beaten", "surrender"];   // S73 (D-451)

    /// <summary>S64 (Q-s63-1 a): one <c>[matchup....&lt;enemy&gt;.tier&lt;N&gt;]</c> subtable: the <see cref="OverrideKeys"/> it names, with the
    /// same ranges and errors as a <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> table; keys it does not name stay null. <paramref name="f"/> indexes <see cref="FactionIds"/>.</summary>
    private static TierPatch? ParseTierPatch(TomlTable table, int tier, int f, string id, string file, List<RulesProblem> problems)
    {
        int before = problems.Count;
        foreach (var ok in table)
            if (Array.IndexOf(OverrideKeys.ToArray(), ok.Key) < 0 && Array.IndexOf(UnitListKeys.ToArray(), ok.Key) < 0) problems.Add(new RulesProblem(file, id + "." + ok.Key, "unknown key (a tier subtable may set: " + string.Join(", ", OverrideKeys) + ", " + string.Join(", ", UnitListKeys) + ")"));
        IReadOnlyList<string>? order = Ids(table, id, "build_repertoire", file, problems);
        if (order is not null)
            foreach (string s in order)
                if (!s.StartsWith(FactionPrefix[f], StringComparison.Ordinal))
                    problems.Add(new RulesProblem(file, id + ".build_repertoire", $"'{s}' is not a {FactionIds[f]} structure (ids start with '{FactionPrefix[f]}')"));
        var lists = new TuningPatch   // s70
        {
            InfantryBag = Ids(table, id, "infantry_bag", file, problems), VehicleBag = Ids(table, id, "vehicle_bag", file, problems),
            InfantryTier2 = Ids(table, id, "infantry_tier2", file, problems), VehicleTier2 = Ids(table, id, "vehicle_tier2", file, problems),
            VehicleTier3 = Ids(table, id, "vehicle_tier3", file, problems),
            RosterInfantry = Ids(table, id, "roster_infantry", file, problems), RosterVehicles = Ids(table, id, "roster_vehicles", file, problems),
            ExtraStructures = Ids(table, id, "extra_structures", file, problems), MobileAaMax = OptN(table, id, "mobile_aa_max", 0, 6, file, problems),   // s71
            FleetHunterMax = OptN(table, id, "fleet_hunter_max", 0, 6, file, problems), FieldGunMax = OptN(table, id, "field_gun_max", 0, 6, file, problems), SupportRoles = Ids(table, id, "support_roles", file, problems), FinishBeaten = OptN(table, id, "finish_beaten", 0, 1, file, problems), Surrender = OptN(table, id, "surrender", 0, 1, file, problems),   // S73
        };
        var patch = new TierPatch(tier)
        {
            AttackThreshold = OptN(table, id, "attack_threshold", 0, 10000, file, problems),
            AttackRatioPct = OptN(table, id, "attack_ratio_pct", 0, 1000, file, problems),
            ExpansionTick = OptN(table, id, "expansion_tick", 0, 10000000, file, problems),
            HarvesterTarget = OptN(table, id, "harvester_target", 1, 6, file, problems),
            RetreatHealthPct = OptN(table, id, "retreat_health_pct", 0, 100, file, problems),
            RetreatRatioPct = OptN(table, id, "retreat_ratio_pct", 0, 1000, file, problems),
            UnitReserve = OptN(table, id, "unit_reserve", 0, 100000, file, problems),
            ArmyCap = OptN(table, id, "army_cap", 0, 1000, file, problems),
            ArmyCapUntilTick = OptN(table, id, "army_cap_until_tick", 0, 10000000, file, problems),
            RespondToAttacks = OptN(table, id, "respond_to_attacks", 0, 1, file, problems),
            GrowBags = OptN(table, id, "grow_bags", -1, 1, file, problems),
            RosterMix = OptN(table, id, "roster_mix", 0, 100, file, problems), SupportCrews = OptN(table, id, "support_crews", 0, 50, file, problems),
            WaveReinforceTicks = OptN(table, id, "wave_reinforce_ticks", 0, 100000, file, problems),
            WaveSearch = OptN(table, id, "wave_search", 0, 1, file, problems),
            BuildRepertoire = order, Lists = lists.IsEmpty ? null : lists,
        };
        return problems.Count > before ? null : patch;
    }

    /// <summary>Faction ids allowed under <c>[faction.*]</c>.</summary>
    public static readonly IReadOnlyList<string> FactionIds = ["authority", "directorate", "left_behind", "expedition"];

    /// <summary>S29: the per-faction build lever keys allowed besides <c>harass_min_army</c>.</summary>
    private static readonly string[] TuningKeys = ["army_before_tech", "army_before_adapt", "adapt_cash", "adapt_max_production", "tier2_gate_tick", "adapt_build",
        "bore_max", "bore_army", "bore_gap_ticks", "bore_dig_short", "bore_sites", "bore_min_cash", "adapt_rich_cash", "adapt_rich_max",   // s39: Directorate Bore levers
        "infantry_bag", "vehicle_bag", "infantry_tier2", "vehicle_tier2", "vehicle_tier3",   // s41 M13-42: unit lists
        "roster_infantry", "roster_vehicles",   // s70 M21-01: the roster_mix lists
        "naval_min_tier", "naval_cruisers", "naval_carriers", "naval_minelayers", "naval_return_pct",
        "extra_structures", "mobile_aa_max", "fleet_hunter_max", "field_gun_max",   // s71 M22: specialists
        "support_roles", "finish_beaten", "surrender"];   // S73 (D-451)
      // s44 M16-M-03: Expedition naval use

    /// <summary>S55 (M16-A-06): the <see cref="FactionTuning"/> keys present in <paramref name="t"/> (a <c>[faction.&lt;id&gt;]</c> or a matchup table), each null when missing
    /// or invalid (an invalid one is a problem). One parser for both table kinds, so names, ranges and errors cannot drift apart.</summary>
    private static TuningPatch ParseTuningPatch(TomlTable t, string id, string file, List<RulesProblem> problems) => new()
    {
        ArmyBeforeTech = OptN(t, id, "army_before_tech", 1, 1000, file, problems),
        ArmyBeforeAdapt = OptN(t, id, "army_before_adapt", 0, 1000, file, problems),
        AdaptCash = OptN(t, id, "adapt_cash", 0, 100000, file, problems),
        AdaptMaxProduction = OptN(t, id, "adapt_max_production", 2, 6, file, problems),
        Tier2GateTick = OptN(t, id, "tier2_gate_tick", 0, 100000, file, problems),
        AdaptBuild = OptN(t, id, "adapt_build", 0, 1, file, problems),
        AdaptRichCash = OptN(t, id, "adapt_rich_cash", 0, 100000, file, problems),
        AdaptRichMax = OptN(t, id, "adapt_rich_max", 2, 6, file, problems),
        BoreMax = OptN(t, id, "bore_max", 0, 20, file, problems),
        BoreArmy = OptN(t, id, "bore_army", 0, 1000, file, problems),
        BoreGapTicks = OptN(t, id, "bore_gap_ticks", 0, 100000, file, problems),
        BoreDigShort = OptN(t, id, "bore_dig_short", 0, 60, file, problems),
        BoreSites = OptN(t, id, "bore_sites", 0, 2, file, problems),
        BoreMinCash = OptN(t, id, "bore_min_cash", 0, 100000, file, problems),
        InfantryBag = Ids(t, id, "infantry_bag", file, problems),
        VehicleBag = Ids(t, id, "vehicle_bag", file, problems),
        InfantryTier2 = Ids(t, id, "infantry_tier2", file, problems),
        VehicleTier2 = Ids(t, id, "vehicle_tier2", file, problems),
        VehicleTier3 = Ids(t, id, "vehicle_tier3", file, problems),
        RosterInfantry = Ids(t, id, "roster_infantry", file, problems),
        RosterVehicles = Ids(t, id, "roster_vehicles", file, problems),
        NavalMinTier = OptN(t, id, "naval_min_tier", 0, 5, file, problems),
        NavalCruisers = OptN(t, id, "naval_cruisers", 0, 6, file, problems),
        NavalCarriers = OptN(t, id, "naval_carriers", 0, 4, file, problems),
        NavalMinelayers = OptN(t, id, "naval_minelayers", 0, 3, file, problems),
        NavalReturnPct = OptN(t, id, "naval_return_pct", 0, 100, file, problems),
        ExtraStructures = Ids(t, id, "extra_structures", file, problems),
        MobileAaMax = OptN(t, id, "mobile_aa_max", 0, 6, file, problems),
        FleetHunterMax = OptN(t, id, "fleet_hunter_max", 0, 6, file, problems),
        FieldGunMax = OptN(t, id, "field_gun_max", 0, 6, file, problems), SupportRoles = Ids(t, id, "support_roles", file, problems), FinishBeaten = OptN(t, id, "finish_beaten", 0, 1, file, problems), Surrender = OptN(t, id, "surrender", 0, 1, file, problems),   // S73
    };

    private static FactionAiKeys ParseFactions(TomlTable root, string file, List<RulesProblem> problems, List<(int Faction, int Tier, TomlTable Table, string Id)> overrides)
    {
        if (!root.TryGetValue(FactionTable, out object? raw)) return FactionAiKeys.Default;
        if (raw is not TomlTable group) { problems.Add(new RulesProblem(file, FactionTable, "expected a [table]")); return FactionAiKeys.Default; }
        var tuning = new FactionTuning[FactionIds.Count];
        Array.Fill(tuning, FactionTuning.Default);
        int[] harass = [FactionAiKeys.DefaultHarassMinArmy, FactionAiKeys.DefaultHarassMinArmy, FactionAiKeys.DefaultHarassMinArmy, FactionAiKeys.DefaultHarassMinArmy];
        int[] commit = [0, 0, 0, 0], aa = [0, 0, 0, 0], floor = [-1, -1, -1, -1], aacap = [0, 0, 0, 0], hunt = [0, 0, 0, 0];   // s29 siege_commit_ratio, aa_needs_air; s30 retreat_floor_pct, aa_cap_before_air, mopup_hunt
        foreach (var kv in group)
        {
            int i = Array.IndexOf(FactionIds.ToArray(), kv.Key);
            string id = FactionTable + "." + kv.Key;
            if (i < 0) { problems.Add(new RulesProblem(file, id, "unknown faction id (expected authority, directorate, left_behind or expedition)")); continue; }
            if (kv.Value is not TomlTable t) { problems.Add(new RulesProblem(file, id, "expected a [table]")); continue; }
            foreach (var key in t)
                if (Array.IndexOf(TuningKeys, key.Key) < 0 && key.Key != "harass_min_army" && key.Key != "siege_commit_ratio" && key.Key != "aa_needs_air" && key.Key != "retreat_floor_pct" && key.Key != "aa_cap_before_air" && key.Key != "mopup_hunt" && !(key.Value is TomlTable && TierOf(key.Key) > 0)) problems.Add(new RulesProblem(file, id + "." + key.Key, "unknown key"));
            int? v = Opt(t, id, "harass_min_army", 1, 1000, FactionAiKeys.DefaultHarassMinArmy, file, problems);
            if (v is int x) harass[i] = x;
            tuning[i] = ParseTuningPatch(t, id, file, problems).Apply(FactionTuning.Default);   // S55: the same parser the matchup tables use
            int? cr = Opt(t, id, "siege_commit_ratio", 0, 10000, 0, file, problems);   // s29
            if (cr is int cx) commit[i] = cx;
            int? an = Opt(t, id, "aa_needs_air", 0, 1, 0, file, problems);   // s29
            if (an is int ax) aa[i] = ax;
            int? rf = Opt(t, id, "retreat_floor_pct", 0, 100, -1, file, problems);   // s30
            if (rf is int fx) floor[i] = fx;
            int? ac = Opt(t, id, "aa_cap_before_air", 0, 100, 0, file, problems);   // s30
            if (ac is int acx) aacap[i] = acx;
            int? mh = Opt(t, id, "mopup_hunt", 0, 1, 0, file, problems);   // s30
            if (mh is int hx) hunt[i] = hx;
            foreach (var key in t)
            {
                int tier = TierOf(key.Key);
                if (tier <= 0 || key.Value is not TomlTable over) continue;
                string oid = id + "." + key.Key;
                foreach (var ok in over)
                    if (Array.IndexOf(OverrideKeys.ToArray(), ok.Key) < 0) problems.Add(new RulesProblem(file, oid + "." + ok.Key, "unknown key (a tier override may set: " + string.Join(", ", OverrideKeys) + ")"));
                overrides.Add((i, tier, over, oid));
            }
        }
        return new FactionAiKeys(harass[1], harass[0], harass[2], harass[3], commit[1], commit[0], commit[2], commit[3], aa[1], aa[0], aa[2], aa[3], floor[1], floor[0], floor[2], floor[3], aacap[1], aacap[0], aacap[2], aacap[3], hunt[1], hunt[0], hunt[2], hunt[3]) { Tuning = tuning };
    }

    /// <summary>1..5 for "tier1".."tier5", else 0.</summary>
    private static int TierOf(string key) => key.Length == 5 && key.StartsWith("tier", StringComparison.Ordinal) && key[4] >= '1' && key[4] <= '5' ? key[4] - '0' : 0;

    /// <summary>The faction index (0 authority, 1 directorate, 2 left_behind, 3 expedition: the order of <see cref="FactionIds"/>) to <c>Faction</c> enum value.</summary>
    private static readonly int[] FactionEnum = [0, 1, 3, 4];

    /// <summary>s62 (B-04): the structure id prefix of each faction in <see cref="FactionIds"/> order.</summary>
    private static readonly string[] FactionPrefix = ["auth_", "dir_", "lb_", "exp_"];

    /// <summary>S15 lbknob: applies the <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> tables to the loaded tiers.</summary>
    private static List<DifficultyProfile> ApplyOverrides(List<DifficultyProfile> tiers, List<(int Faction, int Tier, TomlTable Table, string Id)> overrides, string file, List<RulesProblem> problems)
    {
        if (overrides.Count == 0) return tiers;
        var result = new List<DifficultyProfile>(tiers);
        foreach (var (f, tier, table, id) in overrides)
        {
            int idx = result.FindIndex(p => p.Tier == tier);
            if (idx < 0) continue;
            DifficultyProfile b = result[idx];
            int before = problems.Count;
            int? thr = Opt(table, id, "attack_threshold", 0, 10000, b.AttackThreshold, file, problems);
            int? ratio = Opt(table, id, "attack_ratio_pct", 0, 1000, b.AttackRatioPct, file, problems);
            int? exp = Opt(table, id, "expansion_tick", 0, 10000000, b.ExpansionTick, file, problems);
            int? harv = Opt(table, id, "harvester_target", 1, 6, b.HarvesterTarget, file, problems);
            int? ret = Opt(table, id, "retreat_health_pct", 0, 100, b.RetreatHealthPct, file, problems);
            int? rr = Opt(table, id, "retreat_ratio_pct", 0, 1000, b.RetreatRatioPct, file, problems);
            int? res = Opt(table, id, "unit_reserve", 0, 100000, b.UnitReserve, file, problems);
            int? cap = Opt(table, id, "army_cap", 0, 1000, b.ArmyCap, file, problems);
            int? capUntil = Opt(table, id, "army_cap_until_tick", 0, 10000000, b.ArmyCapUntilTick, file, problems);
            int? respond = Opt(table, id, "respond_to_attacks", 0, 1, b.RespondToAttacks ? 1 : 0, file, problems);
            int? grow = Opt(table, id, "grow_bags", -1, 1, b.GrowBags, file, problems);
            int? roster = Opt(table, id, "roster_mix", 0, 100, b.RosterMix, file, problems);   // s68
            int? support = Opt(table, id, "support_crews", 0, 50, b.SupportCrews, file, problems);   // S73
            int? reinforce = Opt(table, id, "wave_reinforce_ticks", 0, 100000, b.WaveReinforceTicks, file, problems);   // s41
            int? search = Opt(table, id, "wave_search", 0, 1, b.WaveSearch ? 1 : 0, file, problems);   // s41
            IReadOnlyList<string>? order = Ids(table, id, "build_repertoire", file, problems);   // s62 (B-04)
            if (order is not null)
                foreach (string s in order)
                    if (!s.StartsWith(FactionPrefix[f], StringComparison.Ordinal))
                        problems.Add(new RulesProblem(file, id + ".build_repertoire", $"'{s}' is not a {FactionIds[f]} structure (ids start with '{FactionPrefix[f]}')"));
            if (problems.Count > before) continue;
            DifficultyProfile o = b with
            {
                AttackThreshold = thr!.Value, AttackRatioPct = ratio!.Value, ExpansionTick = exp!.Value, HarvesterTarget = harv!.Value,
                RetreatHealthPct = ret!.Value, RetreatRatioPct = rr!.Value, UnitReserve = res!.Value, ArmyCap = cap!.Value, ArmyCapUntilTick = capUntil!.Value,
                RespondToAttacks = respond!.Value == 1, GrowBags = grow!.Value, RosterMix = roster!.Value, SupportCrews = support!.Value,
                WaveReinforceTicks = reinforce!.Value, WaveSearch = search!.Value == 1,
                BuildRepertoire = order ?? b.BuildRepertoire,
            };
            result[idx] = b.WithFactionOverride(FactionEnum[f], o);
        }
        return result;
    }

    private static DifficultyProfile? Parse(string id, int expectedTier, TomlTable table, string file, List<RulesProblem> problems)
    {
        int before = problems.Count;
        foreach (var kv in table)
            if (Array.IndexOf(Keys, kv.Key) < 0) problems.Add(new RulesProblem(file, id + "." + kv.Key, "unknown key"));

        int? tier = Int(table, id, "tier", 1, 5, file, problems);
        if (tier is int tv && tv != expectedTier) problems.Add(new RulesProblem(file, id + ".tier", $"must be {expectedTier} for '{id}', got {tv}"));
        int? interval = Int(table, id, "decision_interval_ticks", 1, 6000, file, problems);
        int? delay = Int(table, id, "command_delay_ticks", 1, 200, file, problems);
        int? infoAge = Int(table, id, "scout_info_age_ticks", 0, 100000, file, problems);
        int? threshold = Int(table, id, "attack_threshold", 0, 10000, file, problems);
        int? focus = Int(table, id, "focus_fire", 0, 1, file, problems);
        int? retreat = Int(table, id, "retreat_health_pct", 0, 100, file, problems);
        int? expansion = Int(table, id, "expansion_tick", 0, 10000000, file, problems);
        int? supers = Int(table, id, "superweapons", 0, 1, file, problems);
        int? multi = Int(table, id, "multi_front", 0, 1, file, problems);
        List<string>? repertoire = StrList(table, id, "build_repertoire", file, problems);
        int? repair = Opt(table, id, "repair", 0, 1, 0, file, problems);
        int? replace = Opt(table, id, "replace_harvesters", 0, 1, 0, file, problems);
        int? respond = Opt(table, id, "respond_to_attacks", 0, 1, 0, file, problems);
        int? scatter = Opt(table, id, "scatter", 0, 1, 0, file, problems);
        int? aware = Opt(table, id, "enemy_aware_mix", 0, 1, 0, file, problems);
        int? twoPronged = Opt(table, id, "two_pronged", 0, 1, 0, file, problems);
        int? counter = Opt(table, id, "counter_defences", 0, 1, 0, file, problems);
        int? air = Opt(table, id, "air", 0, 1, 0, file, problems);
        int? scouting = Opt(table, id, "scouting", 0, 1, 0, file, problems);
        int? harass = Opt(table, id, "harass", 0, 1, 0, file, problems);
        int? upgrades = Opt(table, id, "use_upgrades", 0, 1, 0, file, problems);
        int? adapt = Opt(table, id, "adapt_build", 0, 1, 0, file, problems);
        int? harvesters = Opt(table, id, "harvester_target", 1, 6, 1, file, problems);
        int? ratio = Opt(table, id, "attack_ratio_pct", 0, 1000, 0, file, problems);
        int? predicted = Opt(table, id, "predicted_retreat", 0, 1, 0, file, problems);
        int? retreatRatio = Opt(table, id, "retreat_ratio_pct", 0, 1000, 0, file, problems);
        int? reserve = Opt(table, id, "unit_reserve", 0, 100000, 0, file, problems);
        int? armyCap = Opt(table, id, "army_cap", 0, 1000, 0, file, problems);
        int? armyCapUntil = Opt(table, id, "army_cap_until_tick", 0, 10000000, 0, file, problems);
        int? growBags = Opt(table, id, "grow_bags", -1, 1, -1, file, problems);
        int? rosterMix = Opt(table, id, "roster_mix", 0, 100, 0, file, problems);   // s68
        int? supportCrews = Opt(table, id, "support_crews", 0, 50, 0, file, problems);   // S73
        int? waveReinforce = Opt(table, id, "wave_reinforce_ticks", 0, 100000, 0, file, problems);   // s41
        int? waveSearch = Opt(table, id, "wave_search", 0, 1, 0, file, problems);   // s41
        int? supplyMargin = Opt(table, id, "supply_margin", 0, 100, 0, file, problems);   // s44 A-02

        if (problems.Count > before) return null;
        return new DifficultyProfile(id, tier!.Value, interval!.Value, delay!.Value, infoAge!.Value, threshold!.Value,
            focus!.Value == 1, retreat!.Value, expansion!.Value, supers!.Value == 1, multi!.Value == 1, repertoire!)
        {
            Repair = repair == 1, ReplaceHarvesters = replace == 1, RespondToAttacks = respond == 1, Scatter = scatter == 1,
            EnemyAwareMix = aware == 1, TwoPronged = twoPronged == 1, CounterDefences = counter == 1, Air = air == 1,
            ActiveScouting = scouting == 1, Harass = harass == 1, UseUpgrades = upgrades == 1, AdaptBuild = adapt == 1,
            HarvesterTarget = harvesters!.Value,
            AttackRatioPct = ratio!.Value, PredictedRetreat = predicted == 1, RetreatRatioPct = retreatRatio!.Value,
            UnitReserve = reserve!.Value, ArmyCap = armyCap!.Value, ArmyCapUntilTick = armyCapUntil!.Value, GrowBags = growBags!.Value, RosterMix = rosterMix!.Value, SupportCrews = supportCrews!.Value,
            WaveReinforceTicks = waveReinforce!.Value, WaveSearch = waveSearch == 1, SupplyMargin = supplyMargin!.Value,
        };
    }

    /// <summary>s41: an optional non-empty array of unit ids (the AI checks them against the rules when it builds its bags); null when the key is missing.</summary>
    private static IReadOnlyList<string>? Ids(TomlTable t, string id, string key, string file, List<RulesProblem> problems)
    {
        if (!t.TryGetValue(key, out object? raw)) return null;
        if (raw is not TomlArray arr || arr.Count == 0) { problems.Add(new RulesProblem(file, id + "." + key, "expected a non-empty array of unit ids")); return null; }
        var r = new List<string>();
        foreach (object? o in arr)
        {
            if (o is not string s || s.Length == 0) { problems.Add(new RulesProblem(file, id + "." + key, "expected unit id strings")); return null; }
            r.Add(s);
        }
        return r;
    }

    /// <summary>S51: an optional key that stays null when missing (a matchup table only overrides what it names).</summary>
    private static int? OptN(TomlTable t, string id, string key, int min, int max, string file, List<RulesProblem> problems) =>
        t.ContainsKey(key) ? Int(t, id, key, min, max, file, problems) : null;

    private static int? Opt(TomlTable t, string id, string key, int min, int max, int fallback, string file, List<RulesProblem> problems) =>
        t.ContainsKey(key) ? Int(t, id, key, min, max, file, problems) : fallback;

    private static int? Int(TomlTable t, string id, string key, int min, int max, string file, List<RulesProblem> problems)
    {
        if (!t.TryGetValue(key, out object? raw)) { problems.Add(new RulesProblem(file, id + "." + key, "missing required key")); return null; }
        if (raw is not long v) { problems.Add(new RulesProblem(file, id + "." + key, $"expected an integer, got {TypeName(raw)}")); return null; }
        if (v < min || v > max) { problems.Add(new RulesProblem(file, id + "." + key, $"must be between {min} and {max}, got {v}")); return null; }
        return (int)v;
    }

    private static List<string>? StrList(TomlTable t, string id, string key, string file, List<RulesProblem> problems)
    {
        if (!t.TryGetValue(key, out object? raw)) { problems.Add(new RulesProblem(file, id + "." + key, "missing required key")); return null; }
        if (raw is not TomlArray array) { problems.Add(new RulesProblem(file, id + "." + key, $"expected an array, got {TypeName(raw)}")); return null; }
        var list = new List<string>();
        foreach (object? item in array)
        {
            if (item is not string s) { problems.Add(new RulesProblem(file, id + "." + key, "expected an array of strings")); return null; }
            list.Add(s);
        }
        return list;
    }

    private static string TypeName(object? raw) => raw switch
    {
        null => "nothing", bool => "a boolean", double => "a float", string => "a string", TomlTable => "a table", TomlArray => "an array", _ => raw.GetType().Name,
    };
}
