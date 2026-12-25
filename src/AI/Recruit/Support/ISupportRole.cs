// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-01): one job done by unarmed or special units (engineers, transports, scouts, clean-up trucks ...). A role says when it has work for a unit and drives the
/// units of its types; <see cref="SupportManager"/> decides whether there is money for it. Rules for a role: fog-honest (only what <see cref="RecruitKnowledge"/> shows),
/// integers only, no random numbers (take a hash of ids or the tick), lists walked in their given order, at most a few orders per decision, and no order that repeats the
/// one the unit is already carrying out.
/// </summary>
internal interface ISupportRole
{
    /// <summary>The name used by the data key <c>support_roles</c> and in saves.</summary>
    string Id { get; }

    /// <summary>Finds the role's unit types of the faction and adds them to <paramref name="crew"/>: from then on they are never army. Called once.</summary>
    void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew);

    /// <summary>The type this lane (Infantry, Vehicle or Aircraft) should build for the role now, or -1. Return a type only when it is buildable and there is work for it now.</summary>
    int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane);

    /// <summary>Orders for the role's units (in <see cref="RecruitKnowledge.Crew"/>), once per decision and before the army is counted.</summary>
    void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c);

    /// <summary>Jobs done so far (captures, landings, cleaned places ...), for tests and statistics.</summary>
    int Jobs { get; }

    /// <summary>Writes the role's memory; the format is private to the matching <see cref="Restore"/>.</summary>
    void Snapshot(BinaryWriter w);

    void Restore(BinaryReader r);
}
