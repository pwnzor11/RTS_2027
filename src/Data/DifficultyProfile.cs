// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Data;

/// <summary>
/// One difficulty tier's capability profile, loaded from data/ai/difficulty.toml (design 02 §7). Integers only.
/// Tier 1..5 = Recruit, Regular, Veteran, Elite, Commissar. Fields an AI does not use yet are reserved.
/// </summary>
public sealed record DifficultyProfile(
    string Id, int Tier, int DecisionIntervalTicks, int CommandDelayTicks, int ScoutInfoAgeTicks, int AttackThreshold,
    bool FocusFire, int RetreatHealthPct, int ExpansionTick, bool Superweapons, bool MultiFront,
    IReadOnlyList<string> BuildRepertoire)
{
    /// <summary>A neutral profile for tests and for AIs run without a data file.</summary>
    public static DifficultyProfile Default { get; } =
        new("regular", 2, 30, 1, 600, 12, false, 0, 0, false, false, Array.Empty<string>());

    // ---- M3-11 capability flags (all optional in the TOML; absent = off / 1). Each AI capability is gated on one of these, never on Tier. ----

    /// <summary>Repair damaged structures (Repair command) while cash allows.</summary>
    public bool Repair { get; init; }

    /// <summary>Build a new harvester when fewer than <see cref="HarvesterTarget"/> are alive or queued.</summary>
    public bool ReplaceHarvesters { get; init; }

    /// <summary>Send idle army units to defend when a structure takes damage.</summary>
    public bool RespondToAttacks { get; init; }

    /// <summary>Scatter units that are taking splash damage while standing still.</summary>
    public bool Scatter { get; init; }

    /// <summary>Choose units by their damage per credit against the armour the enemy has been seen to field.</summary>
    public bool EnemyAwareMix { get; init; }

    /// <summary>Split a large wave into two squads that hit two different targets.</summary>
    public bool TwoPronged { get; init; }

    /// <summary>Favour long-range units once the enemy is seen to hold several defensive structures.</summary>
    public bool CounterDefences { get; init; }

    /// <summary>Build and use aircraft where the faction can.</summary>
    public bool Air { get; init; }

    /// <summary>Keep a scout moving round the likely enemy positions.</summary>
    public bool ActiveScouting { get; init; }

    /// <summary>Send a small raiding party after remembered enemy harvesters and power structures.</summary>
    public bool Harass { get; init; }

    /// <summary>Research upgrades (builds the research structure and queues upgrades).</summary>
    public bool UseUpgrades { get; init; }

    /// <summary>Add production structures when cash piles up and defences when the enemy is armour-heavy.</summary>
    public bool AdaptBuild { get; init; }

    /// <summary>M4-16 s12: a wave leaves only when our army value is at least this percent of the biggest enemy army seen lately (0 = the default 100).</summary>
    public int AttackRatioPct { get; init; }

    /// <summary>M4-16 s12: a wave on the march turns back when the visible local fight is clearly lost (integer value comparison).</summary>
    public bool PredictedRetreat { get; init; }

    /// <summary>M4-16 s12: with <see cref="PredictedRetreat"/>, the wave turns back when its value is below this percent of the visible enemy value near it (0 = 70).</summary>
    public int RetreatRatioPct { get; init; }

    /// <summary>D-167: per-faction AI keys from the <c>[faction.*]</c> tables (the same on every tier of one file).</summary>
    public FactionAiKeys FactionKeys { get; init; } = FactionAiKeys.Default;

    /// <summary>S56 A-09: the named openers (data/ai/openers.toml) an LLM build plan picks from; <see cref="OpenerCatalog.Empty"/> when none were loaded. The tiered AI
    /// reads it only when its player has a build plan, so a profile without openers plays exactly as before.</summary>
    public OpenerCatalog Openers { get; init; } = OpenerCatalog.Empty;

    /// <summary>Harvesters wanted alive (1..6). With <see cref="ReplaceHarvesters"/> missing ones are built; expansion adds one.</summary>
    public int HarvesterTarget { get; init; } = 1;

    /// <summary>S22: the mop-up (finishing a beaten enemy) is allowed for this tier. Takes effect only with <see cref="RespondToAttacks"/>; on by default, off for measurement (<c>ai match --mopup off</c>) and in missions.</summary>
    public bool Mopup { get; init; } = true;

    /// <summary>S22: a copy with <see cref="Mopup"/> set, in the faction versions too.</summary>
    public DifficultyProfile WithMopup(bool on)
    {
        DifficultyProfile copy = this with { Mopup = on };
        copy._byFaction = (DifficultyProfile?[])_byFaction.Clone();
        for (int i = 0; i < copy._byFaction.Length; i++)
            if (copy._byFaction[i] is { } f) copy._byFaction[i] = f with { Mopup = on };
        return copy;
    }

    /// <summary>S55 (M16-A-06): a copy with <see cref="FactionKeys"/> replaced, in the faction versions too. A plain <c>with { FactionKeys = ... }</c> leaves the
    /// <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> versions (shared by the copy) on the old keys, so <see cref="ForFaction"/> would hand an AI of such a faction
    /// (Authority, Directorate and Left Behind at tier 3) the keys without the matchup / biome tables.</summary>
    public DifficultyProfile WithFactionKeys(FactionAiKeys keys)
    {
        DifficultyProfile copy = this with { FactionKeys = keys };
        copy._byFaction = (DifficultyProfile?[])_byFaction.Clone();
        for (int i = 0; i < copy._byFaction.Length; i++)
            if (copy._byFaction[i] is { } f) copy._byFaction[i] = f with { FactionKeys = keys };
        if (keys.TierPatches is { Count: > 0 } patches)   // S64: [matchup....<enemy>.tier<N>] on top of the faction's version of this tier (later rows win)
            foreach (MatchupTierPatch mp in patches)
                if (mp.Patch.Tier == Tier && mp.Faction >= 0 && mp.Faction < copy._byFaction.Length)
                {
                    DifficultyProfile p = mp.Patch.Apply(copy._byFaction[mp.Faction] ?? copy);
                    if (mp.Patch.Lists is { } lists) p = p with { FactionKeys = p.FactionKeys.WithFactionTuning(mp.Faction, lists) };   // s70: unit lists of this tier only
                    copy._byFaction[mp.Faction] = p;
                }
        return copy;
    }

    /// <summary>S15 lbknob: credits an AI keeps in hand before it buys a unit (added to the build-order reserve; 0 = none). Slows the army build-up only.</summary>
    public int UnitReserve { get; init; }

    /// <summary>S15 lbknob: army units (alive, harvesters excluded) at which unit production pauses until losses or a wave leave room (0 = no cap).</summary>
    public int ArmyCap { get; init; }

    /// <summary>S15 lbknob: with <see cref="ArmyCap"/>, the cap holds only before this tick (0 = for the whole game).</summary>
    public int ArmyCapUntilTick { get; init; }

    /// <summary>s40 (M4-16): -1 (key missing) = tier-2/3 unit types join the production bags only with <see cref="RespondToAttacks"/> (the M4-12 rule);
    /// 0/1 = off/on whatever that flag says. Why: D-287/D-291 switched respond_to_attacks off for the Authority (tiers 2-5) and the Expedition (tiers 4-5),
    /// and with it the bag growth, so those AIs fought the whole game with tier-1 units (s40 ledgers: no Authority Marksman, Mortar, Bulwark or Howitzer).</summary>
    public int GrowBags { get; init; } = -1;

    /// <summary>s40: true when tier-2/3 unit types join the production bags (<see cref="GrowBags"/>, else <see cref="RespondToAttacks"/>).</summary>
    public bool GrowsBags => GrowBags < 0 ? RespondToAttacks : GrowBags == 1;

    /// <summary>S68 (D-434) <c>roster_mix</c>: percent of the unit credits spent on the faction's whole combat roster instead of the bag's best pick (0 = none).
    /// Acts only while <see cref="RosterOn"/>.</summary>
    public int RosterMix { get; init; }

    /// <summary>S68 (D-434): set by the driver in games on a generator map (skirmish, LAN), never in campaign missions or on hand-made maps.</summary>
    public bool RosterOn { get; init; }

    /// <summary>S68: the roster mix in force (percent; 0 = off).</summary>
    public int RosterPct => RosterOn ? RosterMix : 0;

    /// <summary>S73 (D-451) <c>support_crews</c>: most percent of the unit credits spent on support crews (engineers, transports, scouts ...; 0 = none). Like
    /// <see cref="RosterMix"/> it acts only while <see cref="RosterOn"/>.</summary>
    public int SupportCrews { get; init; }

    /// <summary>S73: the support share in force (percent; 0 = off).</summary>
    public int SupportPct => RosterOn ? SupportCrews : 0;

    /// <summary>S73 (D-453): a tier with a roster share also climbs the tech there (tier 2 has no <c>use_upgrades</c> of its own, so the campaign keeps the simple opponent).</summary>
    private static DifficultyProfile Rostered(DifficultyProfile p) => p with { RosterOn = true, UseUpgrades = p.UseUpgrades || p.RosterMix > 0 };

    /// <summary>S68: a copy with <see cref="RosterOn"/> set, in the faction versions too.</summary>
    public DifficultyProfile WithRoster()
    {
        DifficultyProfile copy = Rostered(this);
        copy._byFaction = (DifficultyProfile?[])_byFaction.Clone();
        for (int i = 0; i < copy._byFaction.Length; i++)
            if (copy._byFaction[i] is { } f) copy._byFaction[i] = Rostered(f);
        return copy;
    }

    /// <summary>s41 (M13-45) <c>wave_reinforce_ticks</c> (0 = off, 1200 = 60 s suggested): while a wave is out, every this many ticks idle army units at home that are not in it join it and attack-move to its goal.</summary>
    public int WaveReinforceTicks { get; init; }

    /// <summary>s41 (M13-45) <c>wave_search</c>: a wave in assault that knows no enemy sweeps the map sector by sector instead of ending (false = off).</summary>
    public bool WaveSearch { get; init; }

    /// <summary>s44 (A-02) <c>supply_margin</c> 0..100: free supply the build order keeps before it adds a power / supply structure (0 = the built-in table 4, 5, 8, 10, 12 by tier). Higher = builds earlier.</summary>
    public int SupplyMargin { get; init; }

    // S15 lbknob: per-faction versions of this tier (index = Faction enum value), from the [faction.<id>.tier<N>] tables; null = the shared profile.
    private DifficultyProfile?[] _byFaction = new DifficultyProfile?[5];

    /// <summary>S15 lbknob: this tier as <paramref name="faction"/> (the <c>Faction</c> enum value) plays it: the shared profile, or the same
    /// instance every call when a <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> table overrides some numbers.</summary>
    public DifficultyProfile ForFaction(int faction) => faction >= 0 && faction < _byFaction.Length && _byFaction[faction] is { } p ? p : this;

    /// <summary>M4-16 s38: a copy of this profile without the <paramref name="faction"/> override (that faction plays the shared tier); the same instance when it has none.</summary>
    public DifficultyProfile WithoutFactionOverride(int faction)
    {
        if (faction < 0 || faction >= _byFaction.Length || _byFaction[faction] is null) return this;
        DifficultyProfile copy = this with { };
        copy._byFaction = (DifficultyProfile?[])_byFaction.Clone();
        copy._byFaction[faction] = null;
        return copy;
    }

    /// <summary>S15 lbknob: a copy of this profile that plays as <paramref name="over"/> for <paramref name="faction"/>.</summary>
    public DifficultyProfile WithFactionOverride(int faction, DifficultyProfile over)
    {
        DifficultyProfile copy = this with { };
        copy._byFaction = (DifficultyProfile?[])_byFaction.Clone();   // a record copy shares the field
        copy._byFaction[faction] = over;
        return copy;
    }
}
