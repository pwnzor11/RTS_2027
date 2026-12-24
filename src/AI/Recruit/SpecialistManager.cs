// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// s71 (M22, D-443): the units and structures that are only worth their price against something particular, for every faction: extra structures (detectors, the
/// Shore Battery), mobile anti-air, airships that hunt a fleet, and siege guns that fire only while unpacked. Each is switched on by a data key of
/// <c>[faction.&lt;id&gt;]</c> or a matchup table (<c>extra_structures</c>, <c>mobile_aa_max</c>, <c>fleet_hunter_max</c>, <c>field_gun_max</c>); all are off by default, so an AI
/// without the keys plays exactly as before. Fog-honest: only what the player's view shows. No random numbers are drawn.
/// </summary>
internal sealed class SpecialistManager
{
    /// <summary>Army units before the first extra structure, the first siege gun and the first anti-air car: the core army comes first.</summary>
    internal const int ArmyBeforeExtras = 8, ArmyBeforeGun = 10, ArmyBeforeAa = 5;   // (tune) s71
    private const int FollowCells = 4, HomeCells = 5, UnpackSearch = 4;

    private readonly RecruitFaction _faction;
    private readonly TierPlanner _planner;
    private int _aa = -2, _hunter = -2, _gun = -2, _gunBuilding = -1;
    private readonly List<ViewActor> _known = new();
    private CellCoord? _wave;

    public SpecialistManager(RecruitFaction faction, TierPlanner planner) { _faction = faction; _planner = planner; }

    /// <summary>True once an enemy ship (or a structure that stands in water) was in view.</summary>
    public bool SeenShips { get; private set; }

    /// <summary>Where an enemy ship was last seen.</summary>
    public CellCoord ShipCell { get; private set; }

    public int Unpacks { get; private set; }

    private FactionTuning Tune => _planner.Profile.FactionKeys.TuningOf((int)_faction.Faction);

    /// <summary>A weapon that can hit ships or dived boats and nothing else.</summary>
    internal static bool ShipsOnly(SimRules rules, int weapon) =>
        weapon >= 0 && rules.Weapons[weapon].Targets is WeaponTargets.Naval or WeaponTargets.Submerged or WeaponTargets.NavalAndSubmerged;

    private void Resolve(SimRules rules)
    {
        if (_aa != -2) return;
        _aa = _hunter = _gun = -1;
        for (int i = 0; i < rules.Vehicles.Count; i++)
        {
            VehicleType v = rules.Vehicles[i];
            if (v.Faction != _faction.Faction || !v.Buildable) continue;
            if (v.UnpacksInto >= 0 && rules.Buildings[v.UnpacksInto].IsFieldGun) { _gun = i; _gunBuilding = v.UnpacksInto; }
            else if (v.PrimaryWeapon < 0) continue;
            else if (v.Locomotion == Locomotion.Air && ShipsOnly(rules, v.PrimaryWeapon)) _hunter = i;
            else if (v.Locomotion is not (Locomotion.Air or Locomotion.Naval) && rules.Weapons[v.PrimaryWeapon].Targets == WeaponTargets.Air) _aa = i;
        }
    }

    /// <summary>Per decision, before the build order: remembers ships.</summary>
    public void Observe(RecruitKnowledge k, List<ViewActor> knownEnemy, CellCoord? waveCentre)
    {
        Resolve(k.Rules);
        _known.Clear(); _known.AddRange(knownEnemy);
        _wave = waveCentre;
        foreach (ViewActor e in k.Visible)
            if (e.Relation == Relation.Enemy && e.Kind == ActorKind.Vehicle && k.Rules.Vehicles[e.TypeIndex].Locomotion == Locomotion.Naval) { SeenShips = true; ShipCell = e.Cell; }
        if (SeenShips) return;
        foreach (ViewActor b in knownEnemy)
            if (k.Rules.Buildings[b.TypeIndex].WaterBuilding) { SeenShips = true; ShipCell = b.Cell; return; }
    }

    /// <summary>Adds the extra structures to the build order once the army stands (a gun that hits only ships waits for a ship).</summary>
    public void ExtendBuild(RecruitKnowledge k, BuildOrderManager build)
    {
        if (Tune.ExtraStructures is not { Count: > 0 } extra || _planner.Behind || k.Army.Count < ArmyBeforeExtras) return;
        for (int i = 0; i < extra.Count; i++)
        {
            int t = SimRules.IndexOf(k.Rules.Buildings, extra[i], b => b.Id);
            if (t < 0 || !k.Buildable(k.Rules.Buildings[t].Category, t)) continue;
            if (ShipsOnly(k.Rules, k.Rules.Buildings[t].PrimaryWeapon) && !SeenShips) continue;
            int want = 1;
            for (int j = 0; j < i; j++) if (extra[j] == extra[i]) want++;
            if (build.StepsOf(extra[i]) < want) { build.Extend(extra[i]); return; }   // one at a time
        }
    }

    private static int Count(RecruitKnowledge k, ProductionCategory lane, int type)
    {
        int n = 0;
        foreach (ViewActor a in k.Own) if (a.Kind == ActorKind.Vehicle && a.TypeIndex == type) n++;
        foreach (QueueItemView it in k.Queue(lane).Items) if (it.TypeIndex == type) n++;
        return n;
    }

    /// <summary>A vehicle the lane should build ahead of its bag, or -1. A siege gun only while the army is ahead: bought as soon as the tech allowed it, two of them cost
    /// the tier-5 Left Behind 20 points against the Authority (s71, 52 -> 32 % on the same seeds).</summary>
    public int WantedVehicle(RecruitKnowledge k)
    {
        FactionTuning tune = Tune;
        if (_aa >= 0 && tune.MobileAaMax > 0 && _planner.SeenEnemyAir && k.Army.Count >= ArmyBeforeAa && k.Buildable(ProductionCategory.Vehicle, _aa)
            && Count(k, ProductionCategory.Vehicle, _aa) < tune.MobileAaMax) return _aa;
        if (_gun >= 0 && tune.FieldGunMax > 0 && _known.Count > 0 && _planner.Ahead && k.Army.Count >= ArmyBeforeGun && k.Buildable(ProductionCategory.Vehicle, _gun)
            && Count(k, ProductionCategory.Vehicle, _gun) + k.BuildingCount[_gunBuilding] < tune.FieldGunMax) return _gun;
        return -1;
    }

    /// <summary>An airship against ships, or -1.</summary>
    public int WantedAircraft(RecruitKnowledge k)
    {
        int max = Tune.FleetHunterMax;
        return _hunter >= 0 && max > 0 && SeenShips && _planner.Ahead &&   // it hits nothing on land: only money the army does not need
             k.Buildable(ProductionCategory.Aircraft, _hunter) && Count(k, ProductionCategory.Aircraft, _hunter) < max ? _hunter : -1;
    }

    /// <summary>Orders for the siege guns and the fleet hunters.</summary>
    public void Think(RecruitKnowledge k, ICommandSink sink, CellCoord rally)
    {
        foreach (ViewActor h in k.FleetHunters) Hunt(k, sink, h, rally);
        if (_gunBuilding < 0) return;
        WeaponType w = k.Rules.Weapons[k.Rules.Buildings[_gunBuilding].PrimaryWeapon];
        int reach = w.Range / 256 - 1, near = (w.MinRange + 255) / 256;   // one cell of slack: the range counts from the middle of the gun
        foreach (ViewActor g in k.FieldGuns) Packed(k, sink, g, reach, near, rally);
        foreach (ViewActor b in k.Buildings)
            if (b.TypeIndex == _gunBuilding && k.View.PackProgressPermille(b.Ref) == 0 && !AnyTarget(k, b.Cell, reach + 1) && (_wave is not null || Cheb(b.Cell, rally) > HomeCells + 3))
                sink.Issue(CommandKind.Pack, b.Id, ActorKind.Building);
    }

    private bool AnyTarget(RecruitKnowledge k, CellCoord from, int cells)
    {
        foreach (ViewActor b in _known) if (Cheb(b.Cell, from) <= cells && !k.Rules.Buildings[b.TypeIndex].Wall) return true;
        foreach (ViewActor e in k.Visible)
            if (e.Relation == Relation.Enemy && e.IsMobile && Cheb(e.Cell, from) <= cells && !(e.Kind == ActorKind.Vehicle && k.Rules.Vehicles[e.TypeIndex].Locomotion == Locomotion.Air)) return true;
        return false;
    }

    private void Packed(RecruitKnowledge k, ICommandSink sink, ViewActor g, int reach, int near, CellCoord rally)
    {
        if (g.Mission == MissionKind.Pack || k.View.PackProgressPermille(g.Ref) > 0) return;
        bool any = false; int best = int.MaxValue; CellCoord aim = default;
        foreach (ViewActor b in _known)
        {
            int d = Cheb(b.Cell, g.Cell);
            if (k.Rules.Buildings[b.TypeIndex].Wall || d >= best) continue;
            best = d; aim = b.Cell; any = true;
        }
        if (any && best <= reach && Site(k, g, aim, reach, near, out CellCoord site))
        {
            Unpacks++;
            sink.Issue(CommandKind.Pack, g.Id, ActorKind.Vehicle, site);
            return;
        }
        if (!g.Idle) return;
        if (_wave is CellCoord w)
        {   // goes with the wave; it does not lead it
            if (Cheb(g.Cell, w) > FollowCells) sink.Issue(CommandKind.Move, g.Id, ActorKind.Vehicle, w);
        }
        else if (Cheb(g.Cell, rally) > HomeCells) sink.Issue(CommandKind.Move, g.Id, ActorKind.Vehicle, rally);
    }

    /// <summary>The legal unpack site nearest to the gun from which <paramref name="aim"/> is in range.</summary>
    private static bool Site(RecruitKnowledge k, ViewActor g, CellCoord aim, int reach, int near, out CellCoord site)
    {
        site = default;
        int best = int.MaxValue;
        for (int y = g.Cell.Y - UnpackSearch; y <= g.Cell.Y + UnpackSearch; y++)
            for (int x = g.Cell.X - UnpackSearch; x <= g.Cell.X + UnpackSearch; x++)
            {
                var c = new CellCoord(x, y);
                int toAim = Cheb(c, aim), d = (x - g.Cell.X) * (x - g.Cell.X) + (y - g.Cell.Y) * (y - g.Cell.Y);
                if (d >= best || toAim > reach || toAim <= near || x < 1 || y < 1 || !k.View.CanUnpackAt(g.Id, c)) continue;
                best = d; site = c;
            }
        return best != int.MaxValue;
    }

    private void Hunt(RecruitKnowledge k, ICommandSink sink, ViewActor h, CellCoord rally)
    {
        ViewActor ship = default; int best = int.MaxValue;
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || e.Kind != ActorKind.Vehicle || k.Rules.Vehicles[e.TypeIndex].Locomotion != Locomotion.Naval) continue;
            int d = Cheb(e.Cell, h.Cell);
            if (d < best) { best = d; ship = e; }
        }
        if (best != int.MaxValue)
        {
            if (h.Idle || h.Target != ship.Id && best > 4) sink.Issue(CommandKind.Attack, h.Id, ActorKind.Vehicle, default, ship.Ref);
            return;
        }
        if (!h.Idle) return;
        CellCoord to = SeenShips && _wave is not null ? ShipCell : rally;   // with the army on the march it looks where the fleet was, else it waits at home
        if (Cheb(h.Cell, to) > HomeCells) sink.Issue(CommandKind.Move, h.Id, ActorKind.Vehicle, to);
    }

    private static int Cheb(CellCoord a, CellCoord b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>True when there is something to save; other saves keep their old layout.</summary>
    internal bool Dirty => SeenShips || Unpacks != 0;

    internal void Snapshot(BinaryWriter w) { w.Write(SeenShips); AiSnapshot.WriteCell(w, ShipCell); w.Write(Unpacks); }

    internal void Restore(BinaryReader r) { SeenShips = r.ReadBoolean(); ShipCell = AiSnapshot.ReadCell(r); Unpacks = r.ReadInt32(); }
}
