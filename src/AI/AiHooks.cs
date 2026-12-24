// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.AI;

/// <summary>S73: one scripted wave: its AI.Wave sequence number and the centre cell of its zone (null = no usable zone).</summary>
public readonly record struct AiWave(int Seq, CellCoord? Cell);

/// <summary>
/// M8-06: what a mission script has asked of one AI slot (<c>AI.*</c>), with zones already resolved to centre cells by the host adapter.
/// A plain value read once per tick by <see cref="AiDriver"/>; the AI never writes it (D-051).
/// </summary>
/// <param name="AttackCell">Centre cell waves go to until cleared, or null.</param>
/// <param name="DefendCell">Centre cell of the zone to defend (rally point, waves held), or null.</param>
/// <param name="Tier">Difficulty tier 1..5 forced by the script, or 0 for none.</param>
/// <param name="WaveSeq">Counts AI.Wave calls; the AI launches one scripted wave each time this rises above what it served.</param>
/// <param name="WaveId">Script-chosen id of the latest scripted wave (informational).</param>
/// <param name="WaveCell">Centre cell the latest scripted wave attacks, or null.</param>
/// <param name="Held">S67 (D-419): which actors belong to the mission script (the AI never sells or orders them), or null when there is no script.</param>
/// <param name="PendingWaves">S73: the latest AI.Wave calls, oldest first (empty after AI.Clear), or null when every call goes to <paramref name="WaveCell"/>.</param>
public readonly record struct AiHooks(CellCoord? AttackCell, CellCoord? DefendCell, int Tier, int WaveSeq, string WaveId, CellCoord? WaveCell, IHeldActors? Held = null,
    IReadOnlyList<AiWave>? PendingWaves = null)
{
    /// <summary>No hooks set.</summary>
    public static AiHooks None { get; } = new(null, null, 0, 0, "", null);

    /// <summary>True when the mission script owns the actor (S67, D-419).</summary>
    public bool IsHeld(ActorKind kind, EntityId id) => Held is not null && Held.IsHeld(kind, id);
}
