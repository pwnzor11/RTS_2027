// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim.Core;

namespace Rts.Scripting;

/// <summary>
/// M8-06: adapts the mission host's hashed <see cref="AiHookState"/> to the AI's <see cref="IMissionAiHooks"/> (src/AI cannot see src/Scripting).
/// Read-only: it resolves zone names to centre cells and tiers to profiles, and never writes the host (D-051).
/// </summary>
public sealed class MissionAiHooks : IMissionAiHooks, IHeldActors
{
    private readonly MissionHost _host;
    private readonly IReadOnlyList<DifficultyProfile> _tiers;

    /// <summary>Creates the adapter over <paramref name="host"/> with the tier profiles (index 0 = tier 1; empty = SetTier is ignored).</summary>
    public MissionAiHooks(MissionHost host, IReadOnlyList<DifficultyProfile> tiers)
    {
        _host = host;
        _tiers = tiers;
    }

    /// <summary>Loads data/ai/difficulty.toml beside <paramref name="rulesDir"/>.</summary>
    /// <exception cref="RulesException">The file is missing or invalid (the message names the file and key).</exception>
    public static IReadOnlyList<DifficultyProfile> LoadTiers(string rulesDir) =>
        DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir));

    /// <inheritdoc />
    public AiHooks Read(byte player)
    {
        AiHookState s = _host.AiHookOf(player);
        if (s == AiHookState.None) return AiHooks.None with { Held = this };
        IReadOnlyList<AiWaveCall> calls = _host.AiWavesOf(player);
        var waves = new AiWave[calls.Count];
        for (int i = 0; i < waves.Length; i++) waves[i] = new AiWave(calls[i].Seq, Centre(calls[i].Zone));
        return new AiHooks(Centre(s.AttackZone), Centre(s.DefendZone), s.Tier, s.WaveSeq, s.WaveId, Centre(s.WaveZone), this, waves);
    }

    /// <inheritdoc />
    public IHeldActors? Held => this;

    /// <summary>S67 (D-419): script-owned actors (see <see cref="MissionHost.IsHeld"/>).</summary>
    public bool IsHeld(ActorKind kind, EntityId id) => _host.IsHeld(kind, id);

    /// <inheritdoc />
    public bool Ready => _host.Initialised;

    /// <inheritdoc />
    public DifficultyProfile? ProfileForTier(int tier) => tier >= 1 && tier <= _tiers.Count ? _tiers[tier - 1] : null;

    private CellCoord? Centre(string zone) =>
        zone.Length > 0 && _host.Def.ZoneNamed(zone) is { } z ? new CellCoord((z.X0 + z.X1) / 2, (z.Y0 + z.Y1) / 2) : null;
}
