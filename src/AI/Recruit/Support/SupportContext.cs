// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>S73 (M23-01): what a support role may know besides <see cref="RecruitKnowledge"/> in one decision, and the way it borrows soldiers from the army.</summary>
internal sealed class SupportContext
{
    private readonly HashSet<ulong> _claimed;

    public SupportContext(HashSet<ulong> claimed, TierPlanner planner, IReadOnlyList<CellCoord> starts) { _claimed = claimed; Planner = planner; Starts = starts; }

    public TierPlanner Planner { get; }

    /// <summary>Where the army gathers (safe side of the base).</summary>
    public CellCoord Rally { get; set; }

    /// <summary>The middle of the wave that is out, or null while the army is at home.</summary>
    public CellCoord? Wave { get; set; }

    /// <summary>Enemy structures known (live or last seen).</summary>
    public List<ViewActor> Known { get; } = new();

    /// <summary>The places an enemy base can be, nearest first, then the corners and the centre.</summary>
    public IReadOnlyList<CellCoord> Starts { get; }

    /// <summary>Takes a soldier or vehicle out of the army for the role: from now on it is in <see cref="RecruitKnowledge.Crew"/> until <see cref="Release"/>.</summary>
    public void Claim(RecruitKnowledge k, ViewActor a)
    {
        _claimed.Add(RecruitKnowledge.KeyOf(a));
        if (k.Army.Remove(a)) k.Crew.Add(a);
    }

    /// <summary>Gives a claimed unit back to the army (at the next decision).</summary>
    public void Release(ulong key) => _claimed.Remove(key);

    public bool IsClaimed(ViewActor a) => _claimed.Contains(RecruitKnowledge.KeyOf(a));

    /// <summary>Larger of the two axis distances, in cells.</summary>
    public static int Cheb(CellCoord a, CellCoord b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Enemy units that can hurt and enemy armed structures in view within <paramref name="cells"/> of a place.</summary>
    public static int ArmedEnemies(RecruitKnowledge k, CellCoord at, int cells)
    {
        int n = 0;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || Cheb(e.Cell, at) > cells) continue;
            int w = e.Kind switch
            {
                ActorKind.Building => k.Rules.Buildings[e.TypeIndex].PrimaryWeapon,
                ActorKind.Vehicle => k.Rules.Vehicles[e.TypeIndex].PrimaryWeapon,
                _ => k.Rules.Infantry[e.TypeIndex].PrimaryWeapon,
            };
            if (w >= 0 && k.Rules.Weapons[w].Damage > 0) n++;
        }
        return n;
    }

    /// <summary>Own army units within <paramref name="cells"/> of a place.</summary>
    public static int Friends(RecruitKnowledge k, CellCoord at, int cells)
    {
        int n = 0;
        foreach (ViewActor a in k.Army) if (Cheb(a.Cell, at) <= cells) n++;
        return n;
    }

    /// <summary>Own units of a type alive plus those in the lane's queue.</summary>
    public static int Count(RecruitKnowledge k, Rts.Sim.Rules.ProductionCategory lane, int type)
    {
        ActorKind kind = lane == Rts.Sim.Rules.ProductionCategory.Infantry ? ActorKind.Infantry : ActorKind.Vehicle;
        int n = 0;
        foreach (ViewActor a in k.Own) if (a.Kind == kind && a.TypeIndex == type) n++;
        foreach (QueueItemView it in k.Queue(lane).Items) if (it.TypeIndex == type) n++;
        return n;
    }
}
