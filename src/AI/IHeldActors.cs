// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.AI;

/// <summary>
/// S67 (D-419): what a mission script places or tags is the script's. The built-in AI asks this before it sells a building or orders a unit:
/// a held building is never sold, a held unit is never ordered (it still fights with its own auto-targeting, and scripted orders still work).
/// Read-only; the mission host owns the set and the script's <c>AI.Release</c> hands actors over. Skirmish has no script, so no set.
/// </summary>
public interface IHeldActors
{
    /// <summary>True while the script owns the actor.</summary>
    bool IsHeld(ActorKind kind, EntityId id);
}
