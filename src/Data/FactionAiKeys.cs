// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Data;

/// <summary>
/// D-167: AI settings that depend on the faction, read from the optional <c>[faction.&lt;id&gt;]</c> tables of data/ai/difficulty.toml.
/// A missing table or key falls back to <see cref="DefaultHarassMinArmy"/>.
/// </summary>
/// <param name="HarassDirectorate">Army size before a Directorate raiding party is formed.</param>
/// <param name="HarassAuthority">Same for Authority.</param>
/// <param name="HarassLeftBehind">Same for LeftBehind.</param>
/// <param name="HarassExpedition">Same for Expedition.</param>
/// <param name="CommitDirectorate">s29: <c>siege_commit_ratio</c> for Directorate (0 = off).</param>
/// <param name="CommitAuthority">Same for Authority.</param>
/// <param name="CommitLeftBehind">Same for LeftBehind.</param>
/// <param name="CommitExpedition">Same for Expedition.</param>
/// <param name="AaDirectorate">s29: <c>aa_needs_air</c> for Directorate (0 = off, 1 = no anti-air-only unit before enemy aircraft were seen).</param>
/// <param name="AaAuthority">Same for Authority.</param>
/// <param name="AaLeftBehind">Same for LeftBehind.</param>
/// <param name="AaExpedition">Same for Expedition.</param>
/// <param name="RetreatFloorDirectorate">s30: <c>retreat_floor_pct</c> for Directorate (-1 = built-in: 40 for the Expedition, none for the others).</param>
/// <param name="RetreatFloorAuthority">Same for Authority.</param>
/// <param name="RetreatFloorLeftBehind">Same for LeftBehind.</param>
/// <param name="RetreatFloorExpedition">Same for Expedition.</param>
/// <param name="AaCapDirectorate">s30: <c>aa_cap_before_air</c> for Directorate (0 = off).</param>
/// <param name="AaCapAuthority">Same for Authority.</param>
/// <param name="AaCapLeftBehind">Same for LeftBehind.</param>
/// <param name="AaCapExpedition">Same for Expedition.</param>
/// <param name="HuntDirectorate">s30: <c>mopup_hunt</c> for Directorate (0 = off, 1 = the mop-up hunts a relocating base).</param>
/// <param name="HuntAuthority">Same for Authority.</param>
/// <param name="HuntLeftBehind">Same for LeftBehind.</param>
/// <param name="HuntExpedition">Same for Expedition.</param>
public sealed record FactionAiKeys(int HarassDirectorate, int HarassAuthority, int HarassLeftBehind, int HarassExpedition,
    int CommitDirectorate = 0, int CommitAuthority = 0, int CommitLeftBehind = 0, int CommitExpedition = 0,
    int AaDirectorate = 0, int AaAuthority = 0, int AaLeftBehind = 0, int AaExpedition = 0,
    int RetreatFloorDirectorate = -1, int RetreatFloorAuthority = -1, int RetreatFloorLeftBehind = -1, int RetreatFloorExpedition = -1,
    int AaCapDirectorate = 0, int AaCapAuthority = 0, int AaCapLeftBehind = 0, int AaCapExpedition = 0,
    int HuntDirectorate = 0, int HuntAuthority = 0, int HuntLeftBehind = 0, int HuntExpedition = 0)
{
    /// <summary>Fallback for <c>harass_min_army</c>.</summary>
    public const int DefaultHarassMinArmy = 30;

    /// <summary>All keys at their fallback.</summary>
    public static FactionAiKeys Default { get; } = new(DefaultHarassMinArmy, DefaultHarassMinArmy, DefaultHarassMinArmy, DefaultHarassMinArmy);

    /// <summary>S29 (BAL-S29): the optional per-faction build levers, indexed like <c>DifficultyLoader.FactionIds</c> (authority, directorate, left_behind, expedition); null = all defaults.</summary>
    public FactionTuning[]? Tuning { get; init; }

    /// <summary>S51 (Q-102 a, D-353): the optional <c>[matchup.layout&lt;n&gt;.&lt;faction&gt;.&lt;enemy&gt;]</c> overrides of difficulty.toml; empty = none.
    /// They change nothing until a host calls <see cref="ForMatch"/> with the game's map layout and the factions a slot plays against.</summary>
    public IReadOnlyList<MatchupOverride> Matchups { get; init; } = Array.Empty<MatchupOverride>();

    /// <summary>S51 (D-353): these keys with every matchup override applied that names <paramref name="layout"/>, <paramref name="faction"/> and
    /// one of <paramref name="enemies"/> (Faction enum values, like <see cref="HarassMinArmy"/>). Later table rows win over earlier ones;
    /// with no matching row the same instance comes back, so games outside the override play exactly as before.</summary>
    public FactionAiKeys ForMatch(int layout, int faction, IReadOnlyCollection<int> enemies, Biome? biome = null)
    {
        FactionAiKeys k = this;
        List<MatchupTierPatch>? tierPatches = null;   // S64: [matchup....<enemy>.tier<N>] subtables, in application order
        // S55 (M16-A-06): layout-only rows first, then the rows scoped to this map's biome, so a biome table wins over the layout table; keys a table
        // does not set fall through. Rows scoped to another biome (or any biome row when the biome is unknown) never apply.
        for (int pass = 0; pass < 2; pass++)
        foreach (MatchupOverride m in Matchups)
        {
            if (pass == 0 ? m.Biome is not null : m.Biome is null || m.Biome != biome) continue;
            if (m.Layout != layout || m.Faction != faction || !enemies.Contains(m.Enemy)) continue;
            if (m.HarassMinArmy is int h) k = faction switch { 0 => k with { HarassAuthority = h }, 1 => k with { HarassDirectorate = h }, 3 => k with { HarassLeftBehind = h }, 4 => k with { HarassExpedition = h }, _ => k };
            if (m.SiegeCommit is int c) k = faction switch { 0 => k with { CommitAuthority = c }, 1 => k with { CommitDirectorate = c }, 3 => k with { CommitLeftBehind = c }, 4 => k with { CommitExpedition = c }, _ => k };
            if (m.AaNeedsAir is int a) k = faction switch { 0 => k with { AaAuthority = a }, 1 => k with { AaDirectorate = a }, 3 => k with { AaLeftBehind = a }, 4 => k with { AaExpedition = a }, _ => k };
            if (m.RetreatFloor is int r) k = faction switch { 0 => k with { RetreatFloorAuthority = r }, 1 => k with { RetreatFloorDirectorate = r }, 3 => k with { RetreatFloorLeftBehind = r }, 4 => k with { RetreatFloorExpedition = r }, _ => k };
            if (m.AaCapBeforeAir is int ac) k = faction switch { 0 => k with { AaCapAuthority = ac }, 1 => k with { AaCapDirectorate = ac }, 3 => k with { AaCapLeftBehind = ac }, 4 => k with { AaCapExpedition = ac }, _ => k };
            if (m.MopupHunt is int mh) k = faction switch { 0 => k with { HuntAuthority = mh }, 1 => k with { HuntDirectorate = mh }, 3 => k with { HuntLeftBehind = mh }, 4 => k with { HuntExpedition = mh }, _ => k };
            if (m.Tiers is { Count: > 0 } tiers) { tierPatches ??= []; foreach (TierPatch tpatch in tiers) tierPatches.Add(new MatchupTierPatch(faction, tpatch)); }
            if (m.Tuning is { IsEmpty: false } tp && FactionIndex(faction) is int ti and >= 0)   // S55: the faction build levers (army_before_*, adapt_*, bore_*, ...)
            {
                k = k.WithTuning(ti, tp);
            }
        }
        if (tierPatches is not null)
        {
            if (k.TierPatches is { Count: > 0 } prior) tierPatches.InsertRange(0, prior);
            k = k with { TierPatches = tierPatches };
        }
        return k;
    }

    /// <summary>S64 (Q-s63-1 a): the per-tier patches the matching <c>[matchup....&lt;enemy&gt;.tier&lt;N&gt;]</c> subtables left in <see cref="ForMatch"/>'s result, layout rows
    /// first, then biome rows, later ones win; null = none. <see cref="DifficultyProfile.WithFactionKeys"/> applies those of its own tier on top of the faction's version of that tier.</summary>
    public IReadOnlyList<MatchupTierPatch>? TierPatches { get; init; }

    /// <summary>s70: a copy with <paramref name="patch"/> on top of the levers of faction <paramref name="faction"/> (the <c>Faction</c> enum value).</summary>
    internal FactionAiKeys WithFactionTuning(int faction, TuningPatch patch) => FactionIndex(faction) is int i and >= 0 ? WithTuning(i, patch) : this;

    private FactionAiKeys WithTuning(int index, TuningPatch patch)
    {
        var all = new FactionTuning[4];
        for (int j = 0; j < 4; j++) all[j] = Tuning is { } cur && j < cur.Length ? cur[j] : FactionTuning.Default;
        all[index] = patch.Apply(all[index]);
        return this with { Tuning = all };
    }

    private static int FactionIndex(int faction) => faction switch { 0 => 0, 1 => 1, 3 => 2, 4 => 3, _ => -1 };

    /// <summary>S29: the build levers of a faction (<paramref name="faction"/> is the <c>Faction</c> enum value: 0 Authority, 1 Directorate, 3 LeftBehind, 4 Expedition).</summary>
    public FactionTuning TuningOf(int faction)
    {
        int i = faction switch { 0 => 0, 1 => 1, 3 => 2, 4 => 3, _ => -1 };
        return i >= 0 && Tuning is { } t && i < t.Length ? t[i] : FactionTuning.Default;
    }

    /// <summary>The raiding-party army threshold for a faction (<paramref name="faction"/> is the <c>Faction</c> enum value: 0 Authority, 1 Directorate, 3 LeftBehind, 4 Expedition).</summary>
    public int HarassMinArmy(int faction) => faction switch
    {
        0 => HarassAuthority, 1 => HarassDirectorate, 3 => HarassLeftBehind, 4 => HarassExpedition, _ => DefaultHarassMinArmy,
    };

    /// <summary>s29 <c>siege_commit_ratio</c> (percent, 0 = off): a wave whose army is worth at least this percent of the enemy's seen army plus known defences is never called off by the health or predicted-loss retreat (<paramref name="faction"/> as in <see cref="HarassMinArmy"/>).</summary>
    public int CommitRatio(int faction) => faction switch
    {
        0 => CommitAuthority, 1 => CommitDirectorate, 3 => CommitLeftBehind, 4 => CommitExpedition, _ => 0,
    };

    /// <summary>s29 <c>aa_needs_air</c> (0/1): when 1 the faction's unit bags skip vehicles whose gun only hits aircraft until an enemy aircraft has been seen.</summary>
    public bool AaNeedsAir(int faction) => faction switch
    {
        0 => AaAuthority, 1 => AaDirectorate, 3 => AaLeftBehind, 4 => AaExpedition, _ => 0,
    } == 1;

    /// <summary>s30 <c>aa_cap_before_air</c> (0 = off): until an enemy aircraft has been seen, at most this many vehicles whose gun only hits aircraft
    /// may be alive or queued (a softer <c>aa_needs_air</c>, which wins when both are set).</summary>
    public int AaCapBeforeAir(int faction) => faction switch
    {
        0 => AaCapAuthority, 1 => AaCapDirectorate, 3 => AaCapLeftBehind, 4 => AaCapExpedition, _ => 0,
    };

    /// <summary>s30 <c>retreat_floor_pct</c>: the health percent below which the faction's waves never fight, or -1 for the built-in floor
    /// (<c>ExpeditionTactics.RetreatPct</c> for the Expedition, none for the others).</summary>
    public int RetreatFloor(int faction) => faction switch
    {
        0 => RetreatFloorAuthority, 1 => RetreatFloorDirectorate, 3 => RetreatFloorLeftBehind, 4 => RetreatFloorExpedition, _ => -1,
    };

    /// <summary>s30 <c>mopup_hunt</c> (0/1): when 1 the faction's mop-up also hunts a relocating base (a Mother Rig that packs and unpacks elsewhere):
    /// packed rigs no longer count as an enemy army, former enemy structure sites and the last-seen rig cell are swept first, and stale blocks are revisited sooner.</summary>
    public bool MopupHunt(int faction) => faction switch
    {
        0 => HuntAuthority, 1 => HuntDirectorate, 3 => HuntLeftBehind, 4 => HuntExpedition, _ => 0,
    } == 1;
}

/// <summary>S51 (Q-102 a, D-353): one <c>[matchup.layout&lt;n&gt;.&lt;faction&gt;.&lt;enemy&gt;]</c> table: per-faction AI keys that apply only on maps of
/// generator layout <paramref name="Layout"/> when <paramref name="Faction"/> plays against <paramref name="Enemy"/> (Faction enum values:
/// 0 Authority, 1 Directorate, 3 Left Behind, 4 Expedition). A null key leaves the faction's own value. S55 (M16-A-06): a non-null
/// <paramref name="Biome"/> (<c>[matchup.layout&lt;n&gt;.&lt;biome&gt;.&lt;faction&gt;.&lt;enemy&gt;]</c>) limits the table to maps of that biome and beats the layout-only table.
/// S64: <paramref name="Tiers"/> holds the <c>.tier&lt;N&gt;</c> subtables (per-tier profile keys); null = none.
/// S55: <paramref name="Tuning"/> names the faction build levers (<c>army_before_tech</c> ... <c>naval_return_pct</c>) the table sets; null = none.</summary>
public sealed record MatchupOverride(int Layout, int Faction, int Enemy, int? HarassMinArmy = null, int? SiegeCommit = null, int? AaNeedsAir = null,
    int? RetreatFloor = null, int? AaCapBeforeAir = null, int? MopupHunt = null, Biome? Biome = null, TuningPatch? Tuning = null,
    IReadOnlyList<TierPatch>? Tiers = null);

/// <summary>S64: a <see cref="TierPatch"/> for one faction (the <c>Faction</c> enum value) that a game's matchup rows selected.</summary>
public sealed record MatchupTierPatch(int Faction, TierPatch Patch);

/// <summary>S64 (Q-s63-1 a): the <see cref="DifficultyLoader.OverrideKeys"/> one <c>[matchup....&lt;enemy&gt;.tier&lt;N&gt;]</c> subtable names for tier <paramref name="Tier"/>;
/// a null key keeps the value of the faction's version of that tier.</summary>
public sealed record TierPatch(int Tier)
{
    public int? AttackThreshold { get; init; }
    public int? AttackRatioPct { get; init; }
    public int? ExpansionTick { get; init; }
    public int? HarvesterTarget { get; init; }
    public int? RetreatHealthPct { get; init; }
    public int? RetreatRatioPct { get; init; }
    public int? UnitReserve { get; init; }
    public int? ArmyCap { get; init; }
    public int? ArmyCapUntilTick { get; init; }
    /// <summary>0/1.</summary>
    public int? RespondToAttacks { get; init; }
    public int? GrowBags { get; init; }
    /// <summary>S68: 0..100.</summary>
    public int? RosterMix { get; init; }
    /// <summary>S73: 0..50.</summary>
    public int? SupportCrews { get; init; }
    public int? WaveReinforceTicks { get; init; }
    /// <summary>0/1.</summary>
    public int? WaveSearch { get; init; }
    public IReadOnlyList<string>? BuildRepertoire { get; init; }
    /// <summary>s70 (M21-02): the unit lists (<see cref="DifficultyLoader.UnitListKeys"/>) this subtable names; null = none.
    /// <see cref="DifficultyProfile.WithFactionKeys"/> puts them on top of the faction's own lists for this tier only.</summary>
    public TuningPatch? Lists { get; init; }

    /// <summary><paramref name="b"/> with every named key replaced.</summary>
    public DifficultyProfile Apply(DifficultyProfile b) => b with
    {
        AttackThreshold = AttackThreshold ?? b.AttackThreshold, AttackRatioPct = AttackRatioPct ?? b.AttackRatioPct, ExpansionTick = ExpansionTick ?? b.ExpansionTick,
        HarvesterTarget = HarvesterTarget ?? b.HarvesterTarget, RetreatHealthPct = RetreatHealthPct ?? b.RetreatHealthPct, RetreatRatioPct = RetreatRatioPct ?? b.RetreatRatioPct,
        UnitReserve = UnitReserve ?? b.UnitReserve, ArmyCap = ArmyCap ?? b.ArmyCap, ArmyCapUntilTick = ArmyCapUntilTick ?? b.ArmyCapUntilTick,
        RespondToAttacks = RespondToAttacks is int r ? r == 1 : b.RespondToAttacks, GrowBags = GrowBags ?? b.GrowBags, RosterMix = RosterMix ?? b.RosterMix, SupportCrews = SupportCrews ?? b.SupportCrews,
        WaveReinforceTicks = WaveReinforceTicks ?? b.WaveReinforceTicks, WaveSearch = WaveSearch is int w ? w == 1 : b.WaveSearch,
        BuildRepertoire = BuildRepertoire ?? b.BuildRepertoire,
    };
}
