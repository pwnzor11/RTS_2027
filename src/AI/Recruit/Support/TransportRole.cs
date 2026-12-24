// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.AI.Recruit.Support;

/// <summary>S73 (M23-01): transports drop a squad behind the enemy.</summary>
internal sealed class TransportRole : ISupportRole
{
    public string Id => "transport";
    public int Jobs { get; private set; }

    public void Resolve(SimRules rules, Faction faction, HashSet<(ActorKind Kind, int Type)> crew) { }

    public int Wanted(RecruitKnowledge k, SupportContext c, ProductionCategory lane) => -1;

    public void Think(RecruitKnowledge k, ICommandSink sink, SupportContext c) { }

    public void Snapshot(BinaryWriter w) => w.Write(Jobs);

    public void Restore(BinaryReader r) => Jobs = r.ReadInt32();
}
