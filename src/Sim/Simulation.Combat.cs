// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Numerics;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Sim;

// Combat part of Simulation. OWNER: M1-09 (combat).
//
// Per-tick combat phase order (D-065, simultaneous damage):
//   1. RunMissions: mission handlers in slot order acquire targets, aim and Fire. Acquisition, range and validity checks
//      read health as it stood at the START of the tick, because nothing changes Health before phase 4.
//   2. RunMovement.
//   3. RunCombat: reload countdown, building turrets (acquire, Fire), then projectile stepping and detonation.
//      Fire (instant weapons) and Detonate (shells, splash) only append (target, amount, source) to the pending-damage
//      buffer via Hurt; no Health value changes in phases 1-3, so a unit that is killed this tick still fires this tick.
//   4. ApplyPendingDamage (end of RunCombat): subtracts every queued hit from its target (subtraction commutes, so the
//      outcome does not depend on which slot hit first), wakes hit guards, and empties the buffer.
//   5. RunCleanup (later in the tick) removes everything with Health <= 0 and releases attackers' targets
//      (OnCombatActorRemoving). All deaths of a tick therefore resolve together.
// The buffer (_pendingDamage) is empty between ticks, so it is not part of the saved or hashed state.
public sealed partial class Simulation
{
    /// <summary>Facing error (of 256) within which a weapon mount counts as aimed.</summary>
    internal const int AimTolerance = 8;
    /// <summary>Ticks between target scans of an idle guard (mobile units and buildings).</summary>
    internal const int ScanIntervalTicks = 15;

    private CombatState _combat = null!;
    private ProjectileStore _projectiles = null!;

    // Hits queued by Hurt during a tick and applied together by ApplyPendingDamage; empty between ticks (not state).
    // S44 (M-26): which mobile slots fired during this tick's RunMissions (index 0 = vehicle, 1 = infantry). Scratch, cleared every tick, not state.
    private bool[][] _firedThisTick = { Array.Empty<bool>(), Array.Empty<bool>() };

    private PendingHit[] _pendingDamage = new PendingHit[256];
    private int _pendingCount;

    // Positions of mobile actors as they were when RunMissions began (valid while _useTickPos). Handlers move units as they
    // run, so without this a later slot would aim at, and range-check against, positions an earlier slot has already
    // changed this tick: a slot-order bias. Scratch, rewritten every tick, not state.
    private LeptonCoord[] _tickPosVeh = Array.Empty<LeptonCoord>();
    private LeptonCoord[] _tickPosInf = Array.Empty<LeptonCoord>();
    private bool _useTickPos;

    // This tick's effects events (cleared at the start of every Step); a renderer hint, not state (never hashed or saved).
    private readonly List<FxEvent> _fx = new();

    // M10-14b: who landed the lethal hit this tick, by warhead index (FxEvent.RadiationCause for a radiation drain). A renderer hint like _fx:
    // cleared with it, never hashed or saved, and only searched (never iterated for sim logic).
    private readonly List<(ActorRef Target, int Warhead)> _killers = new();

    private int KillerWarhead(ActorRef target)
    {
        for (int n = 0; n < _killers.Count; n++) if (_killers[n].Target == target) return _killers[n].Warhead;
        return -1;
    }

    /// <summary>Detonations and deaths of the last Step (valid until the next Step). Not state.</summary>
    public IReadOnlyList<FxEvent> FxEvents => _fx;

    private readonly record struct PendingHit(ActorRef Target, int Amount, int Source, ActorRef Shooter, int Warhead = -1);   // VET-2: Shooter = the actor that fired (none for death weapons, superweapons, radiation, storms)

    /// <summary>Per-actor combat data (reload, turret facing, attack target, guard point). Never mutate outside Step.</summary>
    public CombatState CombatData => _combat;

    /// <summary>Shells in flight. Never mutate outside Step.</summary>
    public ProjectileStore Projectiles => _projectiles;

    /// <summary>Extra state parts owned by combat, appended after "vision" in this order: combat, projectiles.</summary>
    private ISimStatePart[] CombatParts()
    {
        _combat = new CombatState(_units.Capacity, _infantry.Capacity, _buildings.Capacity);
        _projectiles = new ProjectileStore(Setup.Limits.Projectiles);
        return new ISimStatePart[] { _combat, _projectiles };
    }

    /// <summary>Record start-of-tick positions of vehicles and infantry for combat decisions (called at the start of RunMissions).</summary>
    private void SnapshotTickPositions()
    {
        if (_tickPosVeh.Length != _units.Capacity) _tickPosVeh = new LeptonCoord[_units.Capacity];
        if (_tickPosInf.Length != _infantry.Capacity) _tickPosInf = new LeptonCoord[_infantry.Capacity];
        Array.Copy(_units.Position, _tickPosVeh, _tickPosVeh.Length);
        Array.Copy(_infantry.Position, _tickPosInf, _tickPosInf.Length);
        _useTickPos = true;
        _spatialBuilt[0] = _spatialBuilt[1] = false;   // M-28: the grids are rebuilt lazily from the new snapshot
    }

    // M-28 (D-314): bucket indexes over the start-of-tick positions of vehicles ([0]) and infantry ([1]). Derived scratch: never saved or hashed;
    // only used while _useTickPos is true, and rebuilt from the snapshot on first use each tick, so a load needs nothing. A spawn after the
    // build (SlotArray.AllocSerial moved) makes the index incomplete, so that query falls back to the old full walk.
    private SpatialIndex?[] _spatial = new SpatialIndex?[2];
    private readonly bool[] _spatialBuilt = new bool[2];

    /// <summary>Test hook (M-28): false forces the old full slot walk, to compare it with the index. Scratch, not state.</summary>
    internal bool SpatialIndexEnabled = true;

    /// <summary>The up-to-date spatial index of a mobile kind, or null when the full walk must be used (not in a tick, or slots were spawned since the build).</summary>
    private SpatialIndex? SpatialFor(ActorKind kind)
    {
        if (!_useTickPos || !SpatialIndexEnabled || kind == ActorKind.Building) return null;
        int k = (int)kind;
        MobileStore store = kind == ActorKind.Vehicle ? _units : _infantry;
        if (!_spatialBuilt[k]) return BuildSpatial(kind, store);
        SpatialIndex idx = _spatial[k]!;
        // M-28 (s66): a spawn since the build is re-indexed from the same start-of-tick snapshot instead of falling back to the full
        // walk. The walk reads exactly that snapshot (CombatPositionAt) for every live slot, new ones included, so the rebuilt grid
        // still holds every slot the walk could accept, in the same ascending order.
        return idx.BuiltSerial == store.Slots.AllocSerial ? idx : BuildSpatial(kind, store);
    }

    private SpatialIndex BuildSpatial(ActorKind kind, MobileStore store)
    {
        int k = (int)kind;
        SpatialIndex? idx = _spatial[k];
        if (idx == null) idx = _spatial[k] = new SpatialIndex(store.Capacity);
        idx.Build(store.Slots, kind == ActorKind.Vehicle ? _tickPosVeh : _tickPosInf, Setup.Map.Width, Setup.Map.Height);
        idx.BuiltSerial = store.Slots.AllocSerial;
        _spatialBuilt[k] = true;
        return idx;
    }

    // Where combat sees the actor: its start-of-tick position while a tick is running (buildings never move).
    private LeptonCoord CombatPositionAt(ActorKind kind, int i) =>
        !_useTickPos ? PositionAt(kind, i)
        : kind == ActorKind.Vehicle ? _tickPosVeh[i]
        : kind == ActorKind.Infantry ? _tickPosInf[i] : PositionAt(kind, i);

    // ---- lookups ------------------------------------------------------------------------------

    /// <summary>Facts about a live actor (vehicle, infantry or building). False if the reference is stale.</summary>
    public bool TryGetActorInfo(ActorRef actor, out ActorInfo info)
    {
        ActorKind k = actor.Kind;
        if (k > ActorKind.Building || !SlotsOf(k).IsAlive(actor.Id)) { info = default; return false; }
        int i = actor.Id.Index;
        info = new ActorInfo(k, PlayerAt(k, i), PositionAt(k, i), ArmorAt(k, i), HealthAt(k, i));
        return true;
    }

    /// <summary>True if the actor is alive and its owner is an Enemy of <paramref name="player"/> (not Self, Ally or Neutral).</summary>
    public bool IsEnemy(byte player, ActorRef actor) =>
        TryGetActorInfo(actor, out var info) && RelationOf(player, info.Owner) == Relation.Enemy;

    /// <summary>True if the target (buildings: nearest footprint cell centre) is within [minRange, range] leptons of <paramref name="from"/>.</summary>
    public bool InRange(LeptonCoord from, ActorRef target, int range, int minRange)
    {
        if (!TargetPoint(target, from, out LeptonCoord pt)) return false;
        int d = LeptonMath.Distance(from, pt);
        return d >= minRange && d <= range;
    }

    private LeptonCoord BuildingCentre(int i)
    {
        BuildingType bt = BuildingTypeAt(i);
        CellCoord c = _buildings.Cell[i];
        return new LeptonCoord((c.X << SimConstants.LeptonShift) + bt.FootprintW * (SimConstants.LeptonsPerCell / 2),
            (c.Y << SimConstants.LeptonShift) + bt.FootprintH * (SimConstants.LeptonsPerCell / 2));
    }

    /// <summary>Point shots at the actor aim for: its position, or for a building the footprint cell centre nearest <paramref name="from"/>.
    /// False if the actor is gone or already dead (health &lt;= 0).</summary>
    internal bool TargetPoint(ActorRef target, LeptonCoord from, out LeptonCoord point)
    {
        point = default;
        if (!TryGetActorInfo(target, out var info) || info.Health <= 0) return false;
        if (target.Kind != ActorKind.Building) { point = CombatPositionAt(target.Kind, target.Id.Index); return true; }
        int i = target.Id.Index;
        BuildingType bt = BuildingTypeAt(i);
        CellCoord tl = _buildings.Cell[i];
        long best = long.MaxValue;
        for (int y = 0; y < bt.FootprintH; y++)
            for (int x = 0; x < bt.FootprintW; x++)
            {
                LeptonCoord c = LeptonCoord.CenterOf(new CellCoord(tl.X + x, tl.Y + y));
                long d = LeptonMath.DistanceSquared(from, c);
                if (d < best) { best = d; point = c; }
            }
        return true;
    }

    /// <summary>Alive, health &gt; 0 and owned by an Enemy or Neutral player: what an explicit Attack order may target (D-054).</summary>
    internal bool IsValidTarget(byte player, ActorRef target) =>
        !target.Id.IsNone && TryGetActorInfo(target, out var info) && info.Health > 0 && CanAttackOwnedBy(player, info.Owner)
        && !IsUntargetableBy(player, target.Kind, target.Id.Index);   // M3-05: underground / hidden

    /// <summary>Alive, health &gt; 0 and owned by an Enemy: what auto-acquisition (Guard, AttackMove, turrets) may keep or pick.</summary>
    internal bool IsValidAutoTarget(byte player, ActorRef target) =>
        !target.Id.IsNone && TryGetActorInfo(target, out var info) && info.Health > 0 && RelationOf(player, info.Owner) == Relation.Enemy
        && !IsUntargetableBy(player, target.Kind, target.Id.Index);   // M3-05: underground / hidden

    /// <summary>True if the viewer currently sees the actor's cell (buildings: any footprint cell).</summary>
    internal bool IsTargetVisible(byte viewer, ActorRef target)
    {
        if (target.Kind > ActorKind.Building || !SlotsOf(target.Kind).IsAlive(target.Id)) return false;
        return IsTargetVisible(viewer, target.Kind, target.Id.Index);
    }

    private bool IsTargetVisible(byte viewer, ActorKind kind, int i)
    {
        if (kind != ActorKind.Building) return IsVisibleTo(viewer, CombatPositionAt(kind, i).ToCell());
        BuildingType bt = BuildingTypeAt(i);
        return FootprintVisible(viewer, _buildings.Cell[i], bt.FootprintW, bt.FootprintH);
    }

    /// <summary>Nearest visible enemy (vehicles, infantry, then buildings; equal distance: lower health, then slot order) whose distance from
    /// <paramref name="from"/> lies in the weapon's [MinRange, Range] (or [MinRange, <paramref name="searchRange"/>] when that is larger). Returns a ref with Id.IsNone if there is none.
    /// S21 (D-219): with <paramref name="mobilesOnlyBeyondRange"/> the larger search range applies to vehicles and infantry only; buildings
    /// are still taken only inside the weapon's own range (an Aggressive unit engages hostile units in sight, not every turret in sight).</summary>
    internal ActorRef AcquireTarget(byte player, LeptonCoord from, WeaponType w, int searchRange = 0, bool mobilesOnlyBeyondRange = false, bool threatsOnly = false)
    {
        ActorRef best = default;
        long bestD = long.MaxValue;
        int bestHp = int.MaxValue;
        int reach = Math.Max(w.Range, searchRange);   // M13-11 item 19: a melee unit searches out to its sight, not its reach
        long maxD2 = (long)reach * reach, minD2 = (long)w.MinRange * w.MinRange;
        long rangeD2 = (long)w.Range * w.Range;
        for (int k = 0; k < LiveKinds; k++)
        {
            var kind = (ActorKind)k;
            if (threatsOnly && kind == ActorKind.Building) continue;   // PT-46: look for an armed mobile enemy that can reach us only
            long kindMaxD2 = mobilesOnlyBeyondRange && kind == ActorKind.Building ? Math.Min(maxD2, rangeD2) : maxD2;
            SlotArray slots = SlotsOf(kind);
            SpatialIndex? grid = SpatialFor(kind);
            if (grid != null)
            {
                // M-28: only slots in the buckets the search square touches, in ascending slot order (the order of the full walk).
                ReadOnlySpan<int> cand = grid.Query(from, (int)Math.Min(int.MaxValue / 2, (long)reach));
                for (int c = 0; c < cand.Length; c++)
                    ConsiderTarget(player, kind, slots, cand[c], from, w, minD2, kindMaxD2, ref best, ref bestD, ref bestHp, threatsOnly);
                continue;
            }
            int cap = slots.Capacity;
            for (int i = slots.NextAlive(1); i < cap; i = slots.NextAlive(i + 1))   // M-28 (s66): ConsiderTarget skips a free slot first thing
                ConsiderTarget(player, kind, slots, i, from, w, minD2, kindMaxD2, ref best, ref bestD, ref bestHp, threatsOnly);
        }
        return best;
    }

    // One candidate of AcquireTarget's walk (the body of the old loop, unchanged).
    private void ConsiderTarget(byte player, ActorKind kind, SlotArray slots, int i, LeptonCoord from, WeaponType w, long minD2, long kindMaxD2,
        ref ActorRef best, ref long bestD, ref int bestHp, bool threatsOnly = false)
    {
        if (!slots.IsIndexAlive(i) || RelationOf(player, PlayerAt(kind, i)) != Relation.Enemy || HealthAt(kind, i) <= 0) return;
        LeptonCoord pt;
        if (kind == ActorKind.Building) { if (!TargetPoint(new ActorRef(kind, slots.IdOf(i)), from, out pt)) return; }
        else pt = CombatPositionAt(kind, i);
        long d = LeptonMath.DistanceSquared(from, pt);
        if (d > bestD || d > kindMaxD2 || d < minD2) return;
        if (threatsOnly && !CanReach(kind, i, d)) return;   // PT-46: an unarmed unit, or one whose weapon does not reach us, is no reason to drop a target
        // Equal distance: the weaker target (lower health) first, then kind and slot order. Health is the same for a
        // mirrored pair of targets, slot order is not.
        int hp = HealthAt(kind, i);
        if (d == bestD && hp >= bestHp) return;
        if (!IsTargetVisible(player, kind, i)) return;
        if (IsUntargetableBy(player, kind, i) || !WeaponCanTarget(w, kind, i)) return;   // M3-05
        bestD = d; bestHp = hp; best = new ActorRef(kind, slots.IdOf(i));
    }

    /// <summary>PT-46: true when the mobile actor has a weapon whose range covers <paramref name="distSquared"/> (it can shoot a unit at that distance).</summary>
    private bool CanReach(ActorKind kind, int i, long distSquared)
    {
        int w = WeaponOf(kind, i);
        if (w < 0) return false;
        long range = RulesOf(PlayerAt(kind, i)).Weapons[w].Range;
        return distSquared <= range * range;
    }

    // ---- aiming and firing --------------------------------------------------------------------

    /// <summary>
    /// Turn the weapon mount of a vehicle or infantry slot toward <paramref name="to"/> by one tick of turning.
    /// Turreted vehicles turn the turret (independent of the hull); hull-mounted vehicles turn the hull in place;
    /// infantry turn instantly. True when the mount faces the point within <see cref="AimTolerance"/>.
    /// </summary>
    internal bool Aim(MobileStore store, ActorKind kind, int i, LeptonCoord to)
    {
        LeptonCoord pos = store.Position[i];
        byte desired = Facing.FromDelta(to.X - pos.X, to.Y - pos.Y);
        if (kind == ActorKind.Infantry) { store.Facing[i] = desired; return true; }
        VehicleType vt = RulesOf(store.Player[i]).Vehicles[store.TypeIndex[i]];
        if (vt.HasTurret)
        {
            ref CombatEntry e = ref _combat.At(kind, i);
            if (!e.TurretInit) { e.TurretInit = true; e.TurretFacing = store.Facing[i]; }
            e.TurretFacing = Facing.TurnToward(e.TurretFacing, desired, vt.TurretTurnRate);
            return Math.Abs(Facing.Difference(e.TurretFacing, desired)) <= AimTolerance;
        }
        byte next = Facing.TurnToward(store.Facing[i], desired, vt.TurnRate);
        store.Facing[i] = next;
        bool aimed = Math.Abs(Facing.Difference(next, desired)) <= AimTolerance;
        store.Status[i] = aimed ? MissionStatus.Waiting : MissionStatus.Turning;
        return aimed;
    }

    /// <summary>Fire the weapon if its reload is over. Instant weapons apply damage now; others spawn a projectile
    /// aimed at <paramref name="targetPoint"/>. Returns true if a shot was fired.</summary>
    internal bool Fire(ActorKind kind, int i, int weapon, ActorRef target, LeptonCoord targetPoint) =>
        FireSlot(kind, i, weapon, target, targetPoint, 0);

    /// <summary>S44 (M-04): <see cref="Fire"/> for weapon slot 0 (primary, reload in ReloadTicks), 1 (secondary, Reload2) or 2 (tertiary,
    /// Reload3). Only the primary slot uses ammo and the one-use rule; every slot breaks stealth and reveals a dived sub.</summary>
    internal bool FireSlot(ActorKind kind, int i, int weapon, ActorRef target, LeptonCoord targetPoint, int slot)
    {
        if (kind != ActorKind.Building && HealthAt(kind, i) <= 0) return false;   // S44 (M-26, SIMCOMBAT-04): a 0-HP actor awaiting cleanup does not shoot
        ActorLayer layer = _tunnels.LayerOf(kind, i);   // M3-03: diving and underground units cannot fire
        if (layer == ActorLayer.Diving || ActorLayers.IsUnderground(layer)) return false;
        ref CombatEntry e = ref _combat.At(kind, i);
        ref int reload = ref (slot == 0 ? ref e.ReloadTicks : ref (slot == 1 ? ref e.Reload2 : ref e.Reload3));
        if (reload > 0) return false;
        byte owner = PlayerAt(kind, i);
        WeaponType w = RulesOf(owner).Weapons[weapon];
        bool ammoBound = slot == 0 && kind == ActorKind.Vehicle && RulesOf(owner).Vehicles[_units.TypeIndex[i]].Ammo > 0;   // D-156
        if (ammoBound && _naval.AmmoLeft[i] <= 0) return false;
        if (kind != ActorKind.Building && IsUnderground(kind, i)) return false;                       // M3-05: underground cannot fire
        if (!target.Id.IsNone && target.Kind <= ActorKind.Building && !WeaponCanTarget(w, target.Kind, target.Id.Index)) return false;   // M3-05: air vs ground
        // VET-2: the shooter rides along with the shot so the kill can be credited (mobile actors only: buildings never rank; none when veterancy is off)
        ActorRef shooter = kind != ActorKind.Building && VetRules.Enabled ? new ActorRef(kind, IdAt(kind, i)) : default;
        int rank = shooter.Id.IsNone ? 0 : RankOf(kind, i);   // VET-3: the shooter's rank at the moment of firing
        int damage = rank == 0 ? w.Damage : ScaleByRank(VetRules.DamagePermille, rank, w.Damage);
        if (w.ProjectileSpeed <= 0)
            Detonate(owner, damage, w.Warhead, targetPoint, target, true, shooter, w.Targets);
        else
        {
            if (!_projectiles.HasFree) return false;
            _projectiles.Spawn(PositionAt(kind, i), target, targetPoint, w.ProjectileSpeed, damage, w.Warhead, owner, weapon, shooter);
        }
        if (ammoBound) _naval.AmmoLeft[i]--;   // D-156: one round per shot
        reload = w.RateOfFire < 1 ? 1 : w.RateOfFire;
        if (kind != ActorKind.Building) reload = Math.Max(1, (int)((long)reload * _effects.RofPermille(kind, i) / 1000));   // M3-06: aura rate of fire
        if (rank > 0) reload = Math.Max(1, ScaleByRank(VetRules.ReloadPermille, rank, reload));   // VET-3: faster reload
        if (!shooter.Id.IsNone) MarkCombat(kind, i);   // VET-3: self-heal waits after a shot
        if (kind != ActorKind.Building) _firedThisTick[(int)kind][i] = true;   // S44 (M-26, SIMCOMBAT-06): RunStealth reads this, not the reload value
        if (kind == ActorKind.Vehicle) { _effects.VehicleStill[i] = 0; if (_naval.Submerged[i]) _naval.RevealLeft[i] = SubRevealTicks; }   // D-205 (SIM-RULES-04): firing always breaks stealth, whatever the reload; (LE-05): a dived sub that fires is seen
        else if (kind == ActorKind.Infantry) _effects.InfantryStill[i] = 0;
        if (slot == 0 && kind == ActorKind.Vehicle && RulesOf(owner).Vehicles[_units.TypeIndex[i]].OneUse) RemoveMobileQuietly(kind, i);   // D-205 (LE-14): the Kite is spent by its bomb
        return true;
    }

    // ---- damage -------------------------------------------------------------------------------

    /// <summary>Base damage after the warhead's armour table: damage × versus% / 100, minimum 1.</summary>
    public static int ComputeDamage(int damage, WarheadType warhead, ArmorClass armor)
    {
        int pct = (int)armor < warhead.VersusPercent.Count ? warhead.VersusPercent[(int)armor] : 100;
        if (damage <= 0) return 0;   // D-205 (FAD-13): a damage-0 warhead deals 0, not the minimum 1
        int d = (int)((long)damage * pct / 100);
        return d < 1 ? 1 : d;
    }

    // Queue the hit; Health is untouched until ApplyPendingDamage (D-065). source = owner player, for diagnostics.
    private void Hurt(ActorKind kind, int i, int damage, WarheadType wh, bool half, byte source, ActorRef shooter = default)
    {
        int d = ComputeDamage(damage, wh, ArmorAt(kind, i));
        if (d <= 0) return;   // D-205 (FAD-13)
        if (kind == ActorKind.Building && wh.BonusVsEntrancePercent != 100 && BuildingTypeAt(i).Entrance != TunnelSize.None)
            d = Math.Max(1, (int)((long)d * wh.BonusVsEntrancePercent / 100));   // M4-05: bonus vs tunnel entrances
        if (half) { d /= 2; if (d < 1) d = 1; }
        if (kind == ActorKind.Vehicle)
        {
            int taken = RulesOf(PlayerAt(kind, i)).Vehicles[_units.TypeIndex[i]].DamageTakenPermille;   // S45 Q-89 (Scrap Plate)
            if (taken != 1000) d = Math.Max(1, (int)((long)d * taken / 1000));
        }
        if (kind != ActorKind.Building)
        {
            int rank = RankOf(kind, i);   // VET-3: a ranked target takes less damage
            if (rank > 0) d = Math.Max(1, ScaleByRank(VetRules.TakenPermille, rank, d));
        }
        int whIndex = WarheadIndexOf(wh, source);
        QueueHit(new ActorRef(kind, IdAt(kind, i)), d, source, shooter, whIndex);
        if (kind == ActorKind.Building && wh.GarrisonDamagePercent > 0 && BuildingTypeAt(i).Garrison > 0)
        {
            // M4-05: a % of each hit on a garrisoned building also reaches every occupant (infantry in layer Garrisoned whose carrier
            // is this building). Slot order; the summed result does not depend on it.
            EntityId bid = _buildings.Slots.IdOf(i);
            int share = Math.Max(1, (int)((long)d * wh.GarrisonDamagePercent / 100));
            for (int s = _infantry.Slots.NextAlive(1); s < _infantry.Capacity; s = _infantry.Slots.NextAlive(s + 1))
                if (_infantry.Health[s] > 0 && _tunnels.InfantryLayer[s] == ActorLayer.Garrisoned && _tunnels.InfantryCarrier[s] == bid)
                    QueueHit(new ActorRef(ActorKind.Infantry, _infantry.Slots.IdOf(s)), share, source, shooter, whIndex);
        }
    }

    private int WarheadIndexOf(WarheadType wh, byte source)
    {
        IReadOnlyList<WarheadType> list = RulesOf(source).Warheads;
        for (int n = 0; n < list.Count; n++) if (ReferenceEquals(list[n], wh) || string.Equals(list[n].Id, wh.Id, StringComparison.Ordinal)) return n;
        return -1;
    }

    private void QueueHit(ActorRef target, int d, byte source, ActorRef shooter, int warhead = -1)
    {
        if (_pendingCount == _pendingDamage.Length) Array.Resize(ref _pendingDamage, _pendingCount * 2);
        _pendingDamage[_pendingCount++] = new PendingHit(target, d, source, shooter, warhead);
    }

    /// <summary>Apply every queued hit and empty the buffer. Health only ever decreases by the sum of the hits, so the result
    /// does not depend on the order they arrived in (slot order of the shooters).</summary>
    private void ApplyPendingDamage()
    {
        for (int n = 0; n < _pendingCount; n++)
        {
            ref readonly PendingHit h = ref _pendingDamage[n];
            ActorKind kind = h.Target.Kind;
            int i = h.Target.Id.Index;
            if (!SlotsOf(kind).IsAlive(h.Target.Id)) continue;
            int before = HealthAt(kind, i);
            switch (kind)
            {
                case ActorKind.Vehicle: _units.Health[i] -= h.Amount; WakeOnHit(_units, kind, i); MarkCombat(kind, i); break;   // VET-3: MarkCombat
                case ActorKind.Infantry: _infantry.Health[i] -= h.Amount; WakeOnHit(_infantry, kind, i); MarkCombat(kind, i); break;
                default: _buildings.Health[i] -= h.Amount; break;
            }
            if (kind != ActorKind.Building && h.Warhead >= 0 && HealthAt(kind, i) > 0) OnTetherHit(kind, i, h.Warhead, (byte)h.Source);   // S44 M-05: Simulation.Tether.cs
            if (before > 0 && HealthAt(kind, i) <= 0)
            {
                _killers.Add((h.Target, h.Warhead));   // M10-14b
                OnLethalHit(h.Target, (byte)h.Source);   // M4-06: kill attribution
                OnSpoilsLethalHit(h.Target, (byte)h.Source);   // M6-05: Simulation.Raid.cs
                OnVeterancyKill(h.Shooter, h.Target, (byte)h.Source);   // VET-2: Simulation.Veterancy.cs
            }
        }
        _pendingCount = 0;
    }

    // A guard that is hit scans for targets on its next mission tick instead of waiting out its sleep.
    private void WakeOnHit(MobileStore store, ActorKind kind, int i)
    {
        if (store.Mission[i] != MissionKind.Guard) return;
        store.WakeTick[i] = 0;
        _combat.At(kind, i).ScanTick = 0;
    }

    /// <summary>
    /// Apply a warhead at an impact point. Splash 0: an instant weapon damages only <paramref name="primary"/>; a
    /// projectile damages ONE eligible actor of the impact cell: <paramref name="primary"/> (the shell's target) if it is still
    /// there, else the first eligible by kind and slot order (M2-19). Splash n: every eligible actor within n cells
    /// (Chebyshev; buildings by nearest footprint cell) takes full damage at distance 0 and half (min 1) otherwise.
    /// Eligible = not owned by <paramref name="owner"/> or its allies, unless the warhead HitsAllies (Neutral actors are always eligible).
    /// </summary>
    internal void Detonate(byte owner, int damage, int warheadIndex, LeptonCoord impact, ActorRef primary, bool instant, ActorRef shooter = default, WeaponTargets targets = WeaponTargets.Both)
    {
        WarheadType wh = RulesOf(owner).Warheads[warheadIndex];
        ApplyWarheadGround(wh, impact.ToCell(), wh.Splash < 0 ? 0 : wh.Splash);   // M3-05: contaminate / decontaminate / Blackout
        ApplyWarheadFoam(wh, impact.ToCell(), wh.Splash < 0 ? 0 : wh.Splash);     // M4-05: Quick-Set Foam
        if (wh.Splash >= 1) DamageProps(impact.ToCell(), wh.Splash, damage, wh, 0);   // M12-16: splash destroys Tree, Snag, Wreck; splash 0 never touches a prop
        if (instant && wh.Splash <= 0)
        {
            _fx.Add(new FxEvent(FxKind.InstantHit, impact, 1));   // M3-12: a hitscan hit shows its impact, like a shell's landing
            if (TryGetActorInfo(primary, out var pi) && pi.Health > 0)
                Hurt(primary.Kind, primary.Id.Index, damage, wh, false, owner, shooter);
            return;
        }
        int radius = wh.Splash < 0 ? 0 : wh.Splash;
        _fx.Add(new FxEvent(FxKind.Detonation, impact, Math.Max(1, radius), warheadIndex));   // S31: the warhead tells audio a radiation burst
        CellCoord ic = impact.ToCell();
        bool single = wh.Splash <= 0;           // M2-19: a splash-0 shell hurts one actor of the impact cell
        ActorRef first = default;
        bool havePrimary = false;
        for (int k = 0; k < LiveKinds; k++)
        {
            var kind = (ActorKind)k;
            SlotArray slots = SlotsOf(kind);
            int cap = slots.Capacity;
            // M-28b: mobile kinds visit only the slots near the impact (live positions, ascending slot order = the order of the full walk);
            // nothing in this loop moves, spawns or frees an actor (Hurt only queues the hit), so the candidate list cannot go stale inside it.
            bool indexed = TryLiveCandidates(kind, ic, radius, out ReadOnlySpan<int> cand);
            // M-28 (s66): the full walk (buildings) visits live slots only; every free slot hit the first test below and was skipped.
            int c = -1, i = 0;
            while (true)
            {
                if (indexed) { if (++c >= cand.Length) break; i = cand[c]; }
                else { i = slots.NextAlive(i + 1); if (i >= cap) break; }
                if (!slots.IsIndexAlive(i) || HealthAt(kind, i) <= 0) continue;
                if (kind != ActorKind.Building)
                {
                    // M4-05: garrisoned soldiers are shielded by their building (it passes a share on); burrowed units are only
                    // hit by warheads with hits_burrowed.
                    ActorLayer layer = _tunnels.LayerOf(kind, i);
                    if (layer == ActorLayer.Garrisoned || SplashSparesSubmerged(kind, i, primary)) continue;   // M7-05
                    if (layer == ActorLayer.Passenger || layer == ActorLayer.Tunnel) continue;   // D-205 (SIM-RULES-05): riders, docked aircraft and tunnel transit are spared like every other area effect
                    // D-205 (FAD-06): splash respects air / ground (the shooter itself is exempt, so the Kite's own bomb still catches the Kite: LE-14 stays as it was). An anti-air burst (Air) hurts aircraft only; every other splash except Both spares aircraft.
                    if (targets != WeaponTargets.Both && !(shooter.Kind == kind && shooter.Id.Index == i && shooter.Id == IdAt(kind, i)) && IsAirUnit(kind, i) != (targets == WeaponTargets.Air)) continue;
                    if ((layer == ActorLayer.Burrowed || layer == ActorLayer.Surfacing) && !wh.HitsBurrowed) continue;
                }
                if ((!wh.HitsAllies || targets == WeaponTargets.Air) && IsFriendly(owner, PlayerAt(kind, i))) continue;   // M-22 (ROSTER-AD-07): an anti-air burst never hurts its own team's aircraft, whatever the warhead says
                if (kind == ActorKind.Building && targets == WeaponTargets.Air) continue;   // D-205 (FAD-06): flak never hurts buildings
                int d;
                if (kind == ActorKind.Building)
                {
                    BuildingType bt = BuildingTypeAt(i);
                    CellCoord tl = _buildings.Cell[i];
                    int dx = Math.Max(Math.Max(tl.X - ic.X, ic.X - (tl.X + bt.FootprintW - 1)), 0);
                    int dy = Math.Max(Math.Max(tl.Y - ic.Y, ic.Y - (tl.Y + bt.FootprintH - 1)), 0);
                    d = Math.Max(dx, dy);
                }
                else d = LeptonMath.ChebyshevCells(ic, PositionAt(kind, i).ToCell());
                if (d > radius) continue;
                if (!single) { Hurt(kind, i, damage, wh, d > 0, owner, shooter); continue; }
                var here = new ActorRef(kind, IdAt(kind, i));
                if (here == primary) havePrimary = true;
                if (first.Id.IsNone) first = here;
            }
        }
        if (!single) return;
        ActorRef victim = havePrimary ? primary : first;
        if (!victim.Id.IsNone) Hurt(victim.Kind, victim.Id.Index, damage, wh, false, owner, shooter);
    }

    // ---- commands -----------------------------------------------------------------------------

    /// <summary>Attack / AttackMove / Guard commands (payload layout in Command.cs).</summary>
    private void ApplyCombatCommand(Command c)
    {
        if (!OwnsSubject(c with { Arg = c.Arg & 0xFF }, out var store)) return;   // OwnsSubject reads the whole Arg as the subject kind
        var kind = (ActorKind)(c.Arg & 0xFF);
        int i = c.Subject.Index;
        ref CombatEntry e = ref _combat.At(kind, i);
        switch (c.Kind)
        {
            case CommandKind.Attack:
            {
                var target = new ActorRef((ActorKind)((c.Arg >> 8) & 0xFF), c.Target);
                if (kind == ActorKind.Vehicle) TryCarrierLaunch(c.Player, i, target);   // M7-09: Simulation.Carrier.cs
                if (target.Kind > ActorKind.Building || !IsValidTarget(c.Player, target)) return;
                if (AttackWeaponFor(kind, i, target) < 0) return;   // M3-05 / PT-9: any weapon of the unit that can hit the target
                e.AttackTarget = target;
                Queue(store!, i, MissionKind.Attack, default, c.Target);
                break;
            }
            case CommandKind.AttackGround:
            {
                // S19 (FAD-05): mobile units only; an unarmed unit, an anti-air-only or submerged-only weapon or an off-map cell is refused.
                if (kind > ActorKind.Infantry || !InMap(c.Cell) || WeaponOf(kind, i) < 0) return;
                WeaponTargets wt = RulesOf(c.Player).Weapons[WeaponOf(kind, i)].Targets;
                if (wt is WeaponTargets.Air or WeaponTargets.Submerged) return;
                if (RulesOf(c.Player).Weapons[WeaponOf(kind, i)].NeedsSpotter && !IsVisibleTo(c.Player, c.Cell)) return;   // S44 (M-17): naval gunfire needs a designated (seen) cell
                e.AttackTarget = default;
                Queue(store!, i, MissionKind.AttackGround, c.Cell, default);
                break;
            }
            case CommandKind.AttackMove:
                if (!InMap(c.Cell)) return;
                // S67 (PT-89): the same attack-move again (to the cell the unit is already marching to) changes nothing. It used to restart the
                // mission, which dropped the acquired target and the scan/chase timers, so a player (or the walk bot) who repeats the order every
                // few seconds got a different fight depending on the phase of the repeat. A new destination, or a unit that has arrived (Guard), still re-orders.
                if ((store!.NextMission[i] == MissionKind.AttackMove && store.NextCell[i] == c.Cell)
                    || (store.NextMission[i] == MissionKind.None && store.Mission[i] == MissionKind.AttackMove && e.GuardPoint == c.Cell
                        && IsValidAutoTarget(c.Player, e.AttackTarget) && e.AttackTarget.Kind != ActorKind.Building && store.BlockedTicks[i] == 0 && store.StuckCount[i] == 0))
                    return;   // only while it holds a live target (fighting or chasing it); a unit with none, or one blocked or stuck chasing it, is restarted by the repeat
                e.GuardPoint = c.Cell; e.GuardPending = true; e.AttackTarget = default;
                Queue(store!, i, MissionKind.AttackMove, c.Cell, default);
                break;
            case CommandKind.Guard:
                if (InMap(c.Cell)) { e.GuardPoint = c.Cell; e.GuardPending = true; }
                e.AttackTarget = default;
                Queue(store!, i, MissionKind.Guard, c.Cell, default);
                break;
        }
    }

    // ---- per-tick system ----------------------------------------------------------------------

    /// <summary>Combat system: reload countdown, building guard/fire, then projectiles. Mobile units fire from their
    /// mission handlers (CombatMissions) earlier in the tick. Runs once per tick after movement.</summary>
    private void RunCombat()
    {
        for (int k = 0; k < LiveKinds; k++)
        {
            var kind = (ActorKind)k;
            SlotArray slots = SlotsOf(kind);
            // M-28 (s66): live slots only; a free slot's entry is all-default (see OnCombatActorRemoving), so its countdowns are 0 already.
            for (int i = slots.NextAlive(1); i < slots.Capacity; i = slots.NextAlive(i + 1))
            {
                ref CombatEntry e = ref _combat.At(kind, i);
                if (e.ReloadTicks > 0) e.ReloadTicks--;
                if (e.Reload2 > 0) e.Reload2--;   // S44 (M-04)
                if (e.Reload3 > 0) e.Reload3--;
            }
        }
        RunBuildingCombat();
        RunProjectiles();
        ApplyPendingDamage();
        _useTickPos = false;
    }

    private void RunBuildingCombat()
    {
        for (int i = _buildings.Slots.NextAlive(1); i < _buildings.Capacity; i = _buildings.Slots.NextAlive(i + 1))
        {
            ref CombatEntry e = ref _combat.At(ActorKind.Building, i);
            ushort gen = _buildings.Slots.GenerationOf(i);
            if (e.Generation != gen) { e = default; e.Generation = gen; }
            int weapon = WeaponOf(ActorKind.Building, i);
            if (weapon < 0 || _buildings.Health[i] <= 0) continue;
            if (BuildingTypeAt(i).NeedsPower && PowerBand(_buildings.Player[i]) >= 1) continue;   // M2-08: unpowered defences hold fire
            byte owner = _buildings.Player[i];
            WeaponType w = RulesOf(owner).Weapons[weapon];
            LeptonCoord from = BuildingCentre(i);
            if (!e.AttackTarget.Id.IsNone)
            {
                bool keep = IsValidAutoTarget(owner, e.AttackTarget) && InRange(from, e.AttackTarget, w.Range, w.MinRange)
                    && IsTargetVisible(owner, e.AttackTarget);
                if (!keep) e.AttackTarget = default;
            }
            if (e.AttackTarget.Id.IsNone && Tick >= e.ScanTick)
            {
                e.AttackTarget = AcquireTarget(owner, from, w);
                e.ScanTick = Tick + ScanIntervalTicks;
            }
            if (e.AttackTarget.Id.IsNone || e.ReloadTicks > 0) continue;
            if (TargetPoint(e.AttackTarget, from, out LeptonCoord tp)) Fire(ActorKind.Building, i, weapon, e.AttackTarget, tp);
        }
    }

    private void RunProjectiles()
    {
        ProjectileStore p = _projectiles;
        for (int i = p.Slots.NextAlive(1); i < p.Capacity; i = p.Slots.NextAlive(i + 1))
        {
            LeptonCoord pos = p.Position[i], dest = p.TargetPos[i];
            long dx = dest.X - pos.X, dy = dest.Y - pos.Y;
            long remaining = LeptonMath.ISqrt((ulong)(dx * dx + dy * dy));
            int speed = p.Speed[i];
            if (remaining <= speed)
            {
                EntityId id = p.Slots.IdOf(i);
                byte owner = p.Owner[i];
                int damage = p.Damage[i], warhead = p.Warhead[i];
                ActorRef target = p.Target[i], shooter = p.Shooter[i];
                WeaponTargets targets = RulesOf(owner).Weapons[p.Source[i]].Targets;
                p.Free(id);   // free first: detonation never sees its own slot
                Detonate(owner, damage, warhead, dest, target, false, shooter, targets);
                continue;
            }
            p.Position[i] = new LeptonCoord(pos.X + (int)RoundDiv(dx * speed, remaining), pos.Y + (int)RoundDiv(dy * speed, remaining));
        }
    }

    // Round-to-nearest (halves away from zero) integer division; d > 0.
    private static long RoundDiv(long n, long d) => (n * 2 + (n < 0 ? -d : d)) / (2 * d);

    /// <summary>Called before an actor is freed; clear anything targeting it.</summary>
    private void OnCombatActorRemoving(ActorKind kind, int index)
    {
        var dead = new ActorRef(kind, IdAt(kind, index));
        // M-28 (s66): live slots only. A free slot's CombatEntry is all-default (every removal path ends here and resets it, and
        // nothing writes the entry of a free slot; Sim.Tests DeadSlotInvariantTests checks it every tick), and a free projectile slot's
        // Target is cleared by ProjectileStore.Free / Read, so no free slot can hold `dead` (a real id): skipping them changes nothing.
        for (int k = 0; k < LiveKinds; k++)
        {
            SlotArray slots = SlotsOf((ActorKind)k);
            int cap = CapacityOf((ActorKind)k);
            for (int i = slots.NextAlive(1); i < cap; i = slots.NextAlive(i + 1))
            {
                ref CombatEntry e = ref _combat.At((ActorKind)k, i);
                if (e.AttackTarget == dead) e.AttackTarget = default;
            }
        }
        SlotArray ps = _projectiles.Slots;
        for (int i = ps.NextAlive(1); i < _projectiles.Capacity; i = ps.NextAlive(i + 1))
            if (_projectiles.Target[i] == dead) _projectiles.Target[i] = default;
        _combat.At(kind, index) = default;
        _combat.ResetOrders(kind, index);   // S19 (M13-15): stance and waypoint queue die with the unit
    }
}
