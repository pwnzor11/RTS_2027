// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.AI.Recruit;

/// <summary>
/// M3-11 (flag UseUpgrades): queues the cheapest researchable upgrade when the structure that researches it stands, the army has a body
/// and spare cash covers it, at most one order per <see cref="GapTicks"/>. The research structure itself comes from the build order
/// (see <see cref="TierPlanner.ExtendBuild"/>).
/// </summary>
internal sealed class UpgradeManager
{
    /// <summary>Army size before research is bought.</summary>
    public const int MinArmy = 12;   // (tune) M4-12: 6 -> 12, research drained the army of tier-3+ AIs
    /// <summary>Credits left in hand after paying for an upgrade.</summary>
    public const int Cushion = 300;
    /// <summary>Ticks between research orders.</summary>
    public const int GapTicks = 400;

    /// <summary>S74 (D-458): with the whole tech tree in play, a side whose funds exceed the price by this much researches again after
    /// <see cref="RichGapTicks"/>, so money that lies idle becomes upgrades until none are left; and an army worth <see cref="StrongArmy"/> counts as a body of troops
    /// whatever its head count (the Expedition fights with few dear units and ships, so it never reached the 12 and never researched anything).</summary>
    public const int RichSpare = 1500, RichGapTicks = 100, StrongArmy = 5000;   // (tune) s74

    private int _last = -GapTicks;

    /// <summary>M5-02: the commander's directive as knob values (army size before research, credits kept after it).</summary>
    public DirectiveBias Bias { get; set; } = DirectiveBias.Plain;

    /// <summary>Upgrades ordered.</summary>
    public int Ordered { get; private set; }

    /// <summary>A43 SIMECON-01: thinks the research front may stay paused (its prerequisite building lost) before the AI cancels it.</summary>
    public const int CancelAfterHeldThinks = 3;
    private int _heldThinks;

    public void Think(RecruitKnowledge k, ICommandSink sink, int reserve, bool hold = false, bool wholeTree = false, int armyValue = 0)
    {
        // The AI never holds research, so a held front item is one paused by a lost prerequisite: cancel it (refund) so research re-plans.
        QueueView uq = k.Queue(ProductionCategory.Upgrade);
        if (uq.Items.Count > 0 && uq.Items[0].Held)
        {
            if (++_heldThinks >= CancelAfterHeldThinks)
            {
                _heldThinks = 0;
                sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)ProductionCategory.Upgrade);
                return;
            }
        }
        else _heldThinks = 0;
        int tick = k.View.Tick;
        if (hold || k.Hud.BuildableUpgrades.Count == 0) return;
        int best = -1;
        foreach (int u in k.Hud.BuildableUpgrades)
            if (best < 0 || k.Rules.Upgrades[u].Cost < k.Rules.Upgrades[best].Cost) best = u;
        if (best < 0) return;
        bool rich = wholeTree && k.Hud.Cash + k.Hud.Stored >= k.Rules.Upgrades[best].Cost + RichSpare + reserve;
        if (tick - _last < (rich ? RichGapTicks : GapTicks) || k.Army.Count < Bias.UpgradeMinArmy && !(wholeTree && Bias.UpgradeMinArmy <= MinArmy && armyValue >= StrongArmy)) return;
        if (k.Hud.Cash + k.Hud.Stored < k.Rules.Upgrades[best].Cost + Bias.UpgradeCushion + reserve) return;
        _last = tick;
        Ordered++;
        sink.Build(ProductionCategory.Upgrade, best);
    }
    // ---- M3-21: AI save/restore. Appended at the end of the class; the format is private to the matching Restore. ----

    /// <summary>M3-21: writes the order timer and the counter.</summary>
    internal void Snapshot(BinaryWriter w) { w.Write(_last); w.Write(Ordered); }

    /// <summary>M3-21: reads what <see cref="Snapshot"/> wrote.</summary>
    internal void Restore(BinaryReader r) { _last = r.ReadInt32(); Ordered = r.ReadInt32(); }
}
