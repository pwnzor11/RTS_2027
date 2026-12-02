// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Rules;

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
    int AirSharePermille);

/// <summary>S56 A-09: the openers per faction, in file order (a <see cref="Rts.Sim.Core.BuildPlan.Opener"/> is an index into
/// <see cref="For"/>). A missing file gives an empty catalog (no plans; every tier plays as today). STUB from the lead's contract:
/// package A-09a fills in the loader.</summary>
public sealed class OpenerCatalog
{
    /// <summary>File name inside data/ai.</summary>
    public const string FileName = "openers.toml";

    /// <summary>The catalog with no openers.</summary>
    public static readonly OpenerCatalog Empty = new([]);

    private readonly IReadOnlyList<OpenerDef> _all;

    public OpenerCatalog(IReadOnlyList<OpenerDef> openers) => _all = openers;

    /// <summary>Every opener, file order.</summary>
    public IReadOnlyList<OpenerDef> All => _all;

    /// <summary>The faction's openers in file order (empty when none).</summary>
    public IReadOnlyList<OpenerDef> For(Faction faction) => _all.Where(o => o.Faction == faction).ToList();

    /// <summary>Loads data/ai/openers.toml from <paramref name="aiDir"/>. Problems throw <see cref="RulesException"/> like the other loaders;
    /// a missing file returns <see cref="Empty"/>.</summary>
    public static OpenerCatalog Load(string aiDir) => Empty;   // A-09a
}
