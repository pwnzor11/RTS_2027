// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// S74 (D-456, the owner's choice for Q-s73-1): a beaten AI gives up instead of letting the winner hunt its last buildings. Beaten = for <see cref="HoldTicks"/> in a row
/// its army is a small fraction of the enemy army it has seen, it has no money to raise another, and it has lost a good part of its base. It judges only by what it
/// owns and what it has seen. Skirmish and LAN games at every tier, never in missions, and never while an ally fights on.
/// </summary>
internal sealed class SurrenderManager
{
    /// <summary>No surrender before this tick; ticks the side must stay beaten.</summary>
    internal const int MinTick = 9600, HoldTicks = 1200;   // (tune) s74: 8 min, 60 s
    /// <summary>Army at most this percent of the enemy army seen, which is worth at least <see cref="MinEnemy"/>; funds under <see cref="MaxFunds"/>; at most
    /// <see cref="BasePct"/> percent of the most structures it ever had still stand.</summary>
    internal const int ArmyPct = 12, MinEnemy = 3000, MaxFunds = 1200, BasePct = 60;   // (tune) s74

    private int _since = -1, _peak;

    /// <summary>Set by the host: the game's rules allow it and the side has no ally still in the game.</summary>
    public bool Allowed { get; set; }

    /// <summary>Structures other than wall pieces standing now, and the most there ever were.</summary>
    public (int Now, int Peak) Base { get; private set; }

    /// <summary>True once the order to surrender was given.</summary>
    public bool Given { get; private set; }

    public void Think(RecruitKnowledge k, ICommandSink sink, TierPlanner planner)
    {
        int standing = 0;
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType t = k.Rules.Buildings[b.TypeIndex];
            if (!t.Wall && !t.Gate && !t.IsFieldGun) standing++;
        }
        standing += k.PackedRigs.Count;   // a rig on the road is a structure too
        _peak = Math.Max(_peak, standing);
        Base = (standing, _peak);
        if (!Allowed || Given) return;
        int tick = k.View.Tick;
        if (!Beaten(planner.OwnArmyValue, planner.EnemyArmyLong, k.Hud.Cash + k.Hud.Stored, standing, _peak)) { _since = -1; return; }
        if (_since < 0) _since = tick;
        if (tick < MinTick || tick - _since < HoldTicks) return;
        Given = true;
        sink.Issue(CommandKind.Surrender, EntityId.None, default);
    }

    /// <summary>The test itself, pure.</summary>
    internal static bool Beaten(int ownArmy, int enemyArmy, int funds, int standing, int peak) =>
        enemyArmy >= MinEnemy && (long)ownArmy * 100 <= (long)enemyArmy * ArmyPct && funds < MaxFunds && standing * 100L <= peak * (long)BasePct;

    /// <summary>True when there is something to save.</summary>
    internal bool Dirty => Allowed && _peak > 0;

    internal void Snapshot(BinaryWriter w) { w.Write(_since); w.Write(_peak); w.Write(Given); }

    internal void Restore(BinaryReader r) { _since = r.ReadInt32(); _peak = r.ReadInt32(); Given = r.ReadBoolean(); }
}
