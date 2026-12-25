// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// S74 (D-456, the owner's choice for Q-s73-1): a beaten AI gives up instead of letting the winner hunt its last buildings. Beaten = for <see cref="HoldTicks"/> in a row most
/// of its base is gone with hardly an army and no money to come back, or it faces an army many times its own with half its base gone. Broke = for <see cref="BrokeHoldTicks"/> it has had no
/// army and no money at all, however many buildings stand. It judges only by what it owns and what it has seen. Skirmish and LAN games at every tier, never in missions, and never
/// while an ally fights on. Measured on 640 games played to the end without it (s74): no side that gave up would have won, and 10 of the 14 games that never ended do end.
/// </summary>
internal sealed class SurrenderManager
{
    /// <summary>No surrender before these ticks; ticks the side must stay beaten or broke.</summary>
    internal const int MinTick = 7200, HoldTicks = 1200, BrokeMinTick = 12000, BrokeHoldTicks = 3600;   // (tune) s74: 6 min, 60 s; 10 min, 3 min
    /// <summary>The base test needs a side that once had this many structures.</summary>
    internal const int MinPeak = 8;

    private int _since = -1, _brokeSince = -1, _peak;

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
        int army = planner.OwnArmyValue, funds = k.Hud.Cash + k.Hud.Stored;
        if (!Beaten(army, planner.EnemyArmyLong, funds, standing, _peak)) _since = -1;
        else if (_since < 0) _since = tick;
        if (!Broke(army, funds)) _brokeSince = -1;
        else if (_brokeSince < 0) _brokeSince = tick;
        bool over = tick >= MinTick && _since >= 0 && tick - _since >= HoldTicks || tick >= BrokeMinTick && _brokeSince >= 0 && tick - _brokeSince >= BrokeHoldTicks;
        if (!over) return;
        Given = true;
        sink.Issue(CommandKind.Surrender, EntityId.None, default);
    }

    /// <summary>The first test, pure: three quarters of the base gone with next to no army and money; all but a corner of it gone; or an army twelve times its own seen with two fifths gone.</summary>
    internal static bool Beaten(int army, int enemyArmy, int funds, int standing, int peak) =>   // (tune) s74
        peak >= MinPeak && standing * 100L <= peak * 25L && army <= 1500 && funds < 1500
        || peak >= MinPeak && standing * 100L <= peak * 15L && army <= 3000 && funds < 3000
        || enemyArmy >= 3000 && army * 100L <= enemyArmy * 8L && funds < 800 && standing * 100L <= peak * 60L;

    /// <summary>The second test, pure: not one real unit and not the price of a harvester.</summary>
    internal static bool Broke(int army, int funds) => army <= 300 && funds < 500;   // (tune) s74

    /// <summary>True when there is something to save.</summary>
    internal bool Dirty => Allowed && _peak > 0;

    internal void Snapshot(BinaryWriter w) { w.Write(_since); w.Write(_brokeSince); w.Write(_peak); w.Write(Given); }

    internal void Restore(BinaryReader r) { _since = r.ReadInt32(); _brokeSince = r.ReadInt32(); _peak = r.ReadInt32(); Given = r.ReadBoolean(); }
}
