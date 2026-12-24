// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit.Support;

/// <summary>
/// S73 (M23-02): the structures no AI ever built, each when the game calls for it: a Seismograph once the enemy digs, a Searchlight once something hides, a Sonar Picket
/// once a submarine or a diver was seen, a coast gun once ships were seen, a garrison and a second defence once the base has been attacked, a silo when the storage is
/// full, a Refinery Rig as the Left Behind's third refinery, a jamming mast late. Always out of surplus: the army stands and its own money stays untouched.
/// Walls and gates stay out (they block the AI's own traffic), and tunnel hatches come only with a Bore.
/// </summary>
internal sealed class SituationalStructures
{
    /// <summary>Army units before the first one, credits left over after paying it, ticks between two.</summary>
    internal const int MinArmy = 14, Spare = 1200, GapTicks = 900;   // (tune) s73
    private const int HomeCells = 16, FullPct = 85, MastTick = 9000;   // (tune) s73

    private readonly HashSet<string> _asked = new();
    private bool _digs, _hides, _dives, _ships, _raided;
    private int _last = -GapTicks;

    /// <summary>Structures asked for so far.</summary>
    public int Count => _asked.Count;

    /// <summary>Per decision: remembers what the enemy has shown.</summary>
    public void Observe(RecruitKnowledge k, SupportContext c)
    {
        SimRules r = k.Rules;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy) continue;
            if (e.Kind == ActorKind.Vehicle)
            {
                VehicleType v = r.Vehicles[e.TypeIndex];
                _digs |= v.Locomotion == Locomotion.Burrow;
                _hides |= v.Stealth || e.Stealthed;
                _ships |= v.Locomotion == Locomotion.Naval;
                _dives |= v.Submerges || e.Submerged;
            }
            else if (e.Kind == ActorKind.Infantry)
            {
                _hides |= r.Infantry[e.TypeIndex].Stealth;
                _dives |= r.Infantry[e.TypeIndex].Swims;
            }
            if (!_raided && k.HaveYard && e.Kind != ActorKind.Building && !e.Ghost && SupportContext.Cheb(e.Cell, k.Yard) <= HomeCells)
                foreach (ViewActor b in k.Buildings) if (b.Health < b.MaxHealth) { _raided = true; break; }
        }
        foreach (ViewActor b in c.Known) _digs |= r.Buildings[b.TypeIndex].Entrance != TunnelSize.None;
    }

    /// <summary>Asks the build order for the next structure the situation calls for.</summary>
    public void ExtendBuild(RecruitKnowledge k, SupportContext c, Faction faction, BuildOrderManager build)
    {
        int tick = k.View.Tick, funds = k.Hud.Cash + k.Hud.Stored;
        if (tick - _last < GapTicks || k.Army.Count < MinArmy || c.Planner.CommandBehind) return;
        IReadOnlyList<BuildingType> all = k.Rules.Buildings;
        for (int t = 0; t < all.Count; t++)
        {
            BuildingType b = all[t];
            if (b.Faction != faction || b.Wall || b.Gate || _asked.Contains(b.Id) || k.BuildingCount[t] > 0 || build.StepsOf(b.Id) > 0) continue;
            if (funds < b.Cost + Spare || !Calls(k, b, tick) || !k.Buildable(b.Category, t)) continue;
            _asked.Add(b.Id);
            _last = tick;
            build.Extend(b.Id);
            return;
        }
    }

    private bool Calls(RecruitKnowledge k, BuildingType b, int tick)
    {
        if (b.Garrison > 0) return _raided;
        if (b.SeismicRadius > 0) return _digs;
        if (b.SonarRadius > 0) return _dives;
        if (b.SeesThroughBlackout) return _hides;
        if (b.JamRadius > 0) return tick >= MastTick;
        if (b.Refinery) return b.PacksInto >= 0 && k.Harvesters.Count >= 3;   // the Refinery Rig, for a third field
        if (b.Storage > 0 && b.Produces == null) return k.Hud.StorageCap > 0 && (long)k.Hud.Stored * 100 >= (long)k.Hud.StorageCap * FullPct;
        if (b.PrimaryWeapon < 0 || b.Category != ProductionCategory.Defence || b.IsFieldGun || b.SuperweaponChargeTicks > 0) return false;
        WeaponTargets aim = k.Rules.Weapons[b.PrimaryWeapon].Targets;
        if (aim is WeaponTargets.Ground or WeaponTargets.Both) return _raided || _ships && k.Rules.Weapons[b.PrimaryWeapon].Range >= 8 * 256;
        return false;   // anti-air and anti-ship structures have their own rules (TierPlanner, SpecialistManager)
    }

    internal void Snapshot(BinaryWriter w)
    {
        w.Write(_digs); w.Write(_hides); w.Write(_dives); w.Write(_ships); w.Write(_raided); w.Write(_last);
        w.Write(_asked.Count);
        foreach (string id in _asked.OrderBy(s => s, StringComparer.Ordinal)) w.Write(id);
    }

    internal void Restore(BinaryReader r)
    {
        _digs = r.ReadBoolean(); _hides = r.ReadBoolean(); _dives = r.ReadBoolean(); _ships = r.ReadBoolean(); _raided = r.ReadBoolean(); _last = r.ReadInt32();
        _asked.Clear();
        for (int i = AiSnapshot.Count(r); i > 0; i--) _asked.Add(r.ReadString());
    }
}
