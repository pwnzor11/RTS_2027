// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Tomlyn;
using Tomlyn.Model;

namespace Rts.Data;

/// <summary>S56 A-09 (design 23): one named opener from data/ai/openers.toml. <see cref="Repertoire"/> is the structure order (building ids)
/// that replaces the tier's build_repertoire; the shares and multipliers are permille (1000 = the tier's own value).</summary>
public sealed record OpenerDef(
    string Id,                       // unique per faction, e.g. "fast_expand"
    Faction Faction,
    string Title,                    // short player-facing name, e.g. "a fast expansion" (used in the chat flavour line)
    string Summary,                  // one line for the LLM prompt
    IReadOnlyList<string> Repertoire,
    int ExpansionTickPermille,       // multiplies the tier's expansion_tick (500 = twice as early)
    int InfantrySharePermille,       // composition target shares (sum 1000 across the three)
    int VehicleSharePermille,
    int AirSharePermille,
    int ArmyBeforeLateTech = 0);         // S59 (D-383): late tech steps (tier-3 gate, superweapon) wait for this many army units; 0 = no hold

/// <summary>S56 A-09: the openers per faction, in file order (a <see cref="Rts.Sim.Core.BuildPlan.Opener"/> is an index into
/// <see cref="For"/>). A missing file gives an empty catalog (no plans; every tier plays as today).</summary>
public sealed class OpenerCatalog
{
    /// <summary>File name inside data/ai.</summary>
    public const string FileName = "openers.toml";

    /// <summary>Most openers one faction may list (the plan packs the index in one byte; the menu stays small).</summary>
    public const int MaxPerFaction = 8;

    /// <summary>The catalog with no openers.</summary>
    public static readonly OpenerCatalog Empty = new([]);

    /// <summary>Default of the slow tempo (multiplies timings; 1250 = 25 percent later).</summary>
    public const int DefaultSlowPermille = 1250;

    /// <summary>Default of the fast tempo (multiplies timings; 800 = 20 percent earlier).</summary>
    public const int DefaultFastPermille = 800;

    private readonly IReadOnlyList<OpenerDef> _all;
    private readonly Dictionary<Faction, IReadOnlyList<OpenerDef>> _byFaction = new();

    public OpenerCatalog(IReadOnlyList<OpenerDef> openers, int slowPermille = DefaultSlowPermille, int fastPermille = DefaultFastPermille)
    {
        _all = openers;
        SlowPermille = slowPermille; FastPermille = fastPermille;
        foreach (Faction f in Enum.GetValues<Faction>()) _byFaction[f] = openers.Where(o => o.Faction == f).ToList();
    }

    /// <summary>Every opener, file order.</summary>
    public IReadOnlyList<OpenerDef> All => _all;

    /// <summary>Multiplier (permille) on the timings for <see cref="BuildTempo.Slow"/>.</summary>
    public int SlowPermille { get; }

    /// <summary>Multiplier (permille) on the timings for <see cref="BuildTempo.Fast"/>.</summary>
    public int FastPermille { get; }

    /// <summary>The timing multiplier (permille; 1000 = as the tier) of a tempo.</summary>
    public int TempoPermille(BuildTempo tempo) => tempo switch { BuildTempo.Slow => SlowPermille, BuildTempo.Fast => FastPermille, _ => 1000 };

    /// <summary>The faction's openers in file order (empty when none).</summary>
    public IReadOnlyList<OpenerDef> For(Faction faction) => _byFaction.TryGetValue(faction, out var list) ? list : [];

    private static readonly string[] OpenerKeys =
        ["id", "faction", "title", "summary", "repertoire", "expansion_tick_permille", "infantry_share", "vehicle_share", "air_share", "army_before_late_tech"];

    /// <summary>Loads data/ai/openers.toml from <paramref name="aiDir"/>. Problems are collected and thrown as one <see cref="RulesException"/>;
    /// a missing file returns <see cref="Empty"/>.</summary>
    public static OpenerCatalog Load(string aiDir)
    {
        string path = Path.Combine(aiDir, FileName);
        if (!File.Exists(path)) return Empty;
        string file = FileName;
        TomlTable root;
        try { root = TomlSerializer.Deserialize<TomlTable>(File.ReadAllText(path))!; }
        catch (TomlException ex) { throw new RulesException(file, "<parse>", ex.Message); }

        var problems = new List<RulesProblem>();
        int slow = DefaultSlowPermille, fast = DefaultFastPermille;
        foreach (var kv in root)
            if (kv.Key != "tempo" && kv.Key != "opener") problems.Add(new RulesProblem(file, kv.Key, "unknown key (expected [tempo] and [[opener]])"));
        if (root.TryGetValue("tempo", out object? tr))
        {
            if (tr is not TomlTable tempo) problems.Add(new RulesProblem(file, "tempo", "expected a [table]"));
            else
            {
                foreach (var kv in tempo)
                    if (kv.Key != "slow_permille" && kv.Key != "fast_permille") problems.Add(new RulesProblem(file, "tempo." + kv.Key, "unknown key"));
                slow = Int(tempo, "tempo", "slow_permille", 500, 3000, DefaultSlowPermille, problems);
                fast = Int(tempo, "tempo", "fast_permille", 200, 1000, DefaultFastPermille, problems);
            }
        }

        var list = new List<OpenerDef>();
        if (root.TryGetValue("opener", out object? raw))
        {
            if (raw is not TomlTableArray blocks) problems.Add(new RulesProblem(file, "opener", "expected an array of tables ([[opener]])"));
            else
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var perFaction = new Dictionary<Faction, int>();
                for (int n = 0; n < blocks.Count; n++)
                {
                    OpenerDef? d = Parse(blocks[n], n, problems);
                    if (d is null) continue;
                    if (!seen.Add((int)d.Faction + ":" + d.Id)) problems.Add(new RulesProblem(file, $"opener[{n}].id", $"duplicate id '{d.Id}' for this faction"));
                    perFaction[d.Faction] = perFaction.GetValueOrDefault(d.Faction) + 1;
                    if (perFaction[d.Faction] > MaxPerFaction) problems.Add(new RulesProblem(file, $"opener[{n}]", $"more than {MaxPerFaction} openers for one faction"));
                    list.Add(d);
                }
            }
        }
        if (problems.Count > 0) throw new RulesException(problems);
        return new OpenerCatalog(list, slow, fast);
    }

    private static OpenerDef? Parse(TomlTable t, int n, List<RulesProblem> problems)
    {
        string where = $"opener[{n}]";
        int before = problems.Count;
        foreach (var kv in t)
            if (Array.IndexOf(OpenerKeys, kv.Key) < 0) problems.Add(new RulesProblem(FileName, where + "." + kv.Key, "unknown key"));
        string? id = Str(t, where, "id", problems), title = Str(t, where, "title", problems), summary = Str(t, where, "summary", problems);
        string? fs = Str(t, where, "faction", problems);
        Faction? faction = null;
        if (fs is not null)
        {
            faction = RulesEnums.ParseFaction(fs);
            if (faction is null || faction == Faction.Neutral) { problems.Add(new RulesProblem(FileName, where + ".faction", $"unknown faction '{fs}'")); faction = null; }
        }
        var rep = new List<string>();
        if (!t.TryGetValue("repertoire", out object? rr)) problems.Add(new RulesProblem(FileName, where + ".repertoire", "missing required key"));
        else if (rr is not TomlArray arr || arr.Count == 0) problems.Add(new RulesProblem(FileName, where + ".repertoire", "expected a non-empty array of structure ids"));
        else
            foreach (object? o in arr)
            {
                if (o is string s && s.Length > 0) rep.Add(s);
                else { problems.Add(new RulesProblem(FileName, where + ".repertoire", "expected structure id strings")); break; }
            }
        int exp = Int(t, where, "expansion_tick_permille", 100, 10000, -1, problems);
        int inf = Int(t, where, "infantry_share", 0, 1000, -1, problems), veh = Int(t, where, "vehicle_share", 0, 1000, -1, problems), air = Int(t, where, "air_share", 0, 1000, -1, problems);
        if (inf >= 0 && veh >= 0 && air >= 0 && inf + veh + air != 1000)
            problems.Add(new RulesProblem(FileName, where, $"infantry_share + vehicle_share + air_share must be 1000, got {inf + veh + air}"));
        int abt = Int(t, where, "army_before_late_tech", 0, 200, 0, problems);   // S59 (D-383): optional, 0 = off
        if (problems.Count > before || id is null || title is null || summary is null || faction is null) return null;
        return new OpenerDef(id, faction.Value, title, summary, rep, exp, inf, veh, air, abt);
    }

    private static string? Str(TomlTable t, string where, string key, List<RulesProblem> problems)
    {
        if (!t.TryGetValue(key, out object? raw)) { problems.Add(new RulesProblem(FileName, where + "." + key, "missing required key")); return null; }
        if (raw is not string s || s.Trim().Length == 0) { problems.Add(new RulesProblem(FileName, where + "." + key, "expected a non-empty string")); return null; }
        return s;
    }

    /// <summary>An integer in range; <paramref name="fallback"/> (when not -1 or the table lacks the key) is used for an absent key, else a missing key is a problem.</summary>
    private static int Int(TomlTable t, string where, string key, int min, int max, int fallback, List<RulesProblem> problems)
    {
        if (!t.TryGetValue(key, out object? raw))
        {
            if (fallback < 0) problems.Add(new RulesProblem(FileName, where + "." + key, "missing required key"));
            return fallback;
        }
        if (raw is not long v) { problems.Add(new RulesProblem(FileName, where + "." + key, "expected an integer")); return fallback; }
        if (v < min || v > max) { problems.Add(new RulesProblem(FileName, where + "." + key, $"must be between {min} and {max}, got {v}")); return fallback; }
        return (int)v;
    }
}
