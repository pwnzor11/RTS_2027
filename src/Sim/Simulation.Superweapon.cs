// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Effects;
using Rts.Sim.Numerics;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Sim;

// Superweapon (design 05 §4: the Sunrise Device, D-077). OWNER: M3-13. State: Effects.BuildingCharge (ticks charged per building slot).
//
// RULES
//  * A live building whose type has Superweapon != "" and SuperweaponChargeTicks > 0, owned by an undefeated player, gains one charge
//    tick per tick up to SuperweaponChargeTicks. Charge starts at 0 when the building appears.
//  * POWER (ASSUMED M3-13): at full power it charges at full rate; in power band 1 and 2 at 1000/LowPowerSlowdownPermille[band-1]
//    of the rate (the production slowdown reused; spread over ticks with an integer accumulator derived from Tick, no extra state);
//    in band 3 (output below 50 % of use) the charge pauses.
//  * Special (Subject = the building, Cell = target) fires when Charge == Total, the target is on the map and, if
//    SuperweaponEntranceRange > 0, an own live finished entrance building (IsTunnelNode) lies within that many cells of the target
//    (Chebyshev, nearest footprint cell). The blast is launched from the network: the entrance is a requirement, not a path.
//  * EFFECT: radius BlastRadius cells (Chebyshev); every non-friendly surface actor and building takes BlastDamage through the
//    warhead "<superweapon>_blast" (else "dir_meltdown_blast", else a flat 100 % table), half beyond BlastRadius/2; underground
//    actors are spared. Every cell in the radius gets +RadiationLevel radiation (cap 255) and Blackout for BlackoutTicks. Values come
//    from the warhead when it sets Contaminate / BlackoutTicks, else the constants below. The charge then resets to 0.
//  * SALVO (M7-12, Salvo Array): when the "<superweapon>_blast" warhead sets SalvoMissiles > 0 the Special command instead starts a salvo
//    (Effects.Salvo* slots). SalvoWarnTicks after the order the first of SalvoMissiles missiles lands; the rest follow evenly over
//    SalvoTicks. Each missile lands on a cell drawn from SimRandom inside SalvoRadius of the target (two draws per missile, in order;
//    cells off the map are lost) and hurts every non-friendly surface actor and building within SalvoSplash cells for SalvoDamage
//    (half beyond the impact cell). No radiation or blackout. Any on-map cell may be targeted, sea included. The charge resets at the
//    order and the salvo flies on if the Array dies. FX: Superweapon at the target at the order (the visible launch warning) and a
//    Detonation per impact.
//  * FOG (ASSUMED M3-13): nobody is told that a superweapon is charging; the flash (FxKind.Superweapon) reaches viewers who can see the
//    target cell. The owner sees charge and readiness in PlayerHud.Superweapons.
public sealed partial class Simulation
{
    /// <summary>Blast radius in cells. ASSUMED (M3-13).</summary>
    internal const int SuperweaponBlastRadius = 5;
    /// <summary>Full damage at the centre half of the blast. ASSUMED (M3-13).</summary>
    internal const int SuperweaponDamage = 700;
    /// <summary>Radiation added to every cell in the blast when the warhead sets none. ASSUMED (M3-13).</summary>
    internal const int SuperweaponRadiation = 200;
    /// <summary>Blackout ticks laid on every cell in the blast when the warhead sets none. ASSUMED (M3-13).</summary>
    internal const int SuperweaponBlackoutTicks = 600;

    // S45 C-05: superweapons fired during this Step (cleared at the start of every Step). A host hint like _fx: never hashed or saved.
    private readonly List<SuperweaponShot> _superweaponShots = new();

    /// <summary>The superweapon shots accepted during the last Step, in command order (valid until the next Step). Read-only; not state.</summary>
    public IReadOnlyList<SuperweaponShot> SuperweaponShots => _superweaponShots;

    /// <summary>Special: Subject = own superweapon building, Cell = target.</summary>
    private void ApplySpecial(Command c)
    {
        if (!CanFireSuperweapon(c.Player, c.Subject, c.Cell)) return;
        _superweaponShots.Add(new SuperweaponShot(c.Player, new ActorRef(ActorKind.Building, c.Subject), c.Cell));   // S45 C-05: read by the mission host this tick
        int b = c.Subject.Index;
        BuildingType bt = BuildingTypeAt(b);
        LeptonCoord impact = CellCentre(c.Cell);
        WarheadType wh = SuperweaponWarhead(c.Player, bt);
        if (wh.StormTicks > 0 && wh.StormRadius > 0)
        {   // M6-07: a ground-effect storm instead of the blast damage path
            StartStorm(c.Player, c.Cell, wh);
            _fx.Add(new FxEvent(FxKind.Superweapon, impact, wh.StormRadius));
            _effects.BuildingCharge[b] = 0;
            return;
        }
        if (wh.SalvoMissiles > 0 && wh.SalvoDamage > 0)
        {   // M7-12
            StartSalvo(c.Player, b, c.Cell);
            _fx.Add(new FxEvent(FxKind.Superweapon, impact, wh.SalvoRadius));
            _effects.BuildingCharge[b] = 0;
            return;
        }
        int radius = SuperweaponBlastRadius;
        RememberOwnBlast(c.Player, c.Cell, radius);   // PT-53 (D-424): so the owner can be warned about standing in their own fallout
        int contaminate = wh.Contaminate > 0 ? wh.Contaminate : SuperweaponRadiation;
        int blackout = wh.BlackoutTicks > 0 ? wh.BlackoutTicks : SuperweaponBlackoutTicks;

        for (int y = c.Cell.Y - radius; y <= c.Cell.Y + radius; y++)
            for (int x = c.Cell.X - radius; x <= c.Cell.X + radius; x++)
            {
                var cell = new CellCoord(x, y);
                if (!_ground.Contains(cell)) continue;
                int idx = _ground.IndexOf(cell);
                _ground.Radiation[idx] = (byte)Math.Min(255, _ground.Radiation[idx] + contaminate);
                if (blackout > _ground.Blackout[idx]) _ground.Blackout[idx] = blackout;
            }

        for (int k = 0; k < LiveKinds; k++)
        {
            var kind = (ActorKind)k;
            SlotArray slots = SlotsOf(kind);
            for (int i = slots.NextAlive(1); i < slots.Capacity; i = slots.NextAlive(i + 1))
            {
                if (HealthAt(kind, i) <= 0) continue;
                if (IsFriendly(c.Player, PlayerAt(kind, i))) continue;
                if (SuperweaponSpares(kind, i)) continue;
                int d = kind == ActorKind.Building ? FootprintDistance(i, c.Cell) : LeptonMath.ChebyshevCells(c.Cell, PositionAt(kind, i).ToCell());
                if (d > radius) continue;
                Hurt(kind, i, SuperweaponDamage, wh, d > radius / 2, c.Player);
            }
        }
        ApplyPendingDamage();   // at once, as OnDeathWeapon does: the buffer is empty between ticks and must not carry into a save
        DamageProps(c.Cell, radius, SuperweaponDamage, wh, radius / 2);   // M12-16: the blast levels Tree, Snag and Wreck (full inside half the radius, as the actors)

        _fx.Add(new FxEvent(FxKind.Detonation, impact, radius, WarheadIndexOf(wh, c.Player)));   // S31
        _fx.Add(new FxEvent(FxKind.Superweapon, impact, radius));
        _effects.BuildingCharge[b] = 0;
    }

    // PT-53 (D-424): where each player's own radiation blasts landed, newest last. View data for the "your units are in your own fallout"
    // warning only: never hashed or saved (a loaded game forgets old blasts, so it loses the warning, never the radiation).
    private readonly List<(byte Owner, CellCoord Cell, int Radius)> _ownBlasts = new();

    private void RememberOwnBlast(byte owner, CellCoord cell, int radius)
    {
        if (_ownBlasts.Count >= 16) _ownBlasts.RemoveAt(0);
        _ownBlasts.Add((owner, cell, radius));
    }

    /// <summary>PT-53 (D-424): how many of the player's units that radiation can hurt stand on a hot cell inside a blast the player fired. 0 when none.</summary>
    internal int OwnFalloutUnits(byte player)
    {
        bool any = false;
        foreach (var b in _ownBlasts) if (b.Owner == player) { any = true; break; }
        if (!any) return 0;
        RadiationRules rr = RulesOf(player).Radiation;
        int count = 0;
        for (int k = 0; k < 2; k++)
        {
            var kind = (ActorKind)k;
            MobileStore store = kind == ActorKind.Vehicle ? _units : _infantry;
            for (int i = store.Slots.NextAlive(1); i < store.Capacity; i = store.Slots.NextAlive(i + 1))
            {
                if (store.Player[i] != player || store.Health[i] <= 0) continue;
                if (IsUnderground(kind, i) || ActorLayers.IsCarried(_tunnels.LayerOf(kind, i))) continue;
                CellCoord cell = store.Position[i].ToCell();
                if (_ground.RadiationAt(cell) < rr.DamageThreshold) continue;
                SimRules r = RulesOf(player);
                int resist = kind == ActorKind.Vehicle ? r.Vehicles[store.TypeIndex[i]].RadResistPermille : r.Infantry[store.TypeIndex[i]].RadResistPermille;
                if (resist >= 1000) continue;
                foreach (var b in _ownBlasts)
                    if (b.Owner == player && LeptonMath.ChebyshevCells(b.Cell, cell) <= b.Radius) { count++; break; }
            }
        }
        return count;
    }

    private void StartSalvo(byte owner, int building, CellCoord target)
    {
        int slot = -1;
        for (int s = 0; s < EffectsState.MaxSalvos && slot < 0; s++) if (_effects.SalvoType[s] == 0) slot = s;
        if (slot < 0)
        {   // all busy: replace the salvo furthest along (lowest slot on ties)
            slot = 0;
            for (int s = 1; s < EffectsState.MaxSalvos; s++) if (_effects.SalvoElapsed[s] > _effects.SalvoElapsed[slot]) slot = s;
        }
        _effects.SalvoX[slot] = target.X; _effects.SalvoY[slot] = target.Y; _effects.SalvoOwner[slot] = owner;
        _effects.SalvoType[slot] = _buildings.TypeIndex[building] + 1; _effects.SalvoElapsed[slot] = 0;
    }

    /// <summary>Per tick: advance every salvo in flight and land the missiles due this tick.</summary>
    private void RunSalvos()
    {
        if (!_effects.AnySalvo) return;
        bool hurt = false;
        for (int s = 0; s < EffectsState.MaxSalvos; s++)
        {
            if (_effects.SalvoType[s] == 0) continue;
            byte owner = _effects.SalvoOwner[s];
            BuildingType bt = RulesOf(owner).Buildings[_effects.SalvoType[s] - 1];
            WarheadType wh = SuperweaponWarhead(owner, bt);
            int n = wh.SalvoMissiles;
            int e = ++_effects.SalvoElapsed[s];
            for (int k = 0; k < n; k++)
            {
                if (Math.Max(1, wh.SalvoWarnTicks + (int)((long)k * wh.SalvoTicks / n)) != e) continue;
                int r = wh.SalvoRadius;
                int dx = _rng.Next(2 * r + 1) - r, dy = _rng.Next(2 * r + 1) - r;
                var cell = new CellCoord(_effects.SalvoX[s] + dx, _effects.SalvoY[s] + dy);
                if (!_ground.Contains(cell)) continue;
                SalvoImpact(owner, cell, wh);
                hurt = true;
            }
            if (e >= Math.Max(1, wh.SalvoWarnTicks + wh.SalvoTicks))
            {   // the last missile has landed (all impact ticks are <= warn + ticks): free the slot
                _effects.SalvoX[s] = 0; _effects.SalvoY[s] = 0; _effects.SalvoOwner[s] = 0; _effects.SalvoType[s] = 0; _effects.SalvoElapsed[s] = 0;
            }
        }
        if (hurt) ApplyPendingDamage();
    }

    /// <summary>D-311 (A43 SIMCOMBAT-02/03): blast and Salvo area damage spare underground actors, garrisoned soldiers (like every
    /// other area effect, D-205) and dived submarines (D-142). Buildings are never spared.</summary>
    private bool SuperweaponSpares(ActorKind kind, int i) =>
        kind != ActorKind.Building && (IsUnderground(kind, i) || ActorLayers.IsCarried(_tunnels.LayerOf(kind, i)) || IsHiddenSub(kind, i));

    private void SalvoImpact(byte owner, CellCoord cell, WarheadType wh)
    {
        int splash = wh.SalvoSplash;
        for (int k = 0; k < LiveKinds; k++)
        {
            var kind = (ActorKind)k;
            SlotArray slots = SlotsOf(kind);
            for (int i = slots.NextAlive(1); i < slots.Capacity; i = slots.NextAlive(i + 1))
            {
                if (HealthAt(kind, i) <= 0) continue;
                if (IsFriendly(owner, PlayerAt(kind, i))) continue;
                if (SuperweaponSpares(kind, i)) continue;   // underground, garrisoned or dived: spared, like splash (D-142, D-205, D-311)
                int d = kind == ActorKind.Building ? FootprintDistance(i, cell) : LeptonMath.ChebyshevCells(cell, PositionAt(kind, i).ToCell());
                if (d > splash) continue;
                Hurt(kind, i, wh.SalvoDamage, wh, d > 0, owner);
            }
        }
        DamageProps(cell, splash, wh.SalvoDamage, wh, 0);   // M12-16: a missile levels props like a splash shell
        _fx.Add(new FxEvent(FxKind.Detonation, CellCentre(cell), splash, WarheadIndexOf(wh, owner)));   // S31
    }

    /// <summary>
    /// True if <paramref name="player"/> could fire the superweapon of <paramref name="building"/> at <paramref name="target"/> now:
    /// own, live, charged, on the map and (when the type needs one) with an own entrance within range. The Special command and
    /// the targeting cursor use the same check.
    /// </summary>
    public bool CanFireSuperweapon(byte player, EntityId building, CellCoord target)
    {
        if (player >= _players.Count || _players.Defeated[player] || building.IsNone || !_buildings.Slots.IsAlive(building)) return false;
        int b = building.Index;
        if (_buildings.Player[b] != player || _buildings.Health[b] <= 0) return false;
        BuildingType bt = BuildingTypeAt(b);
        if (!IsSuperweapon(bt) || _effects.BuildingCharge[b] < bt.SuperweaponChargeTicks) return false;
        if (!_ground.Contains(target)) return false;
        return bt.SuperweaponEntranceRange <= 0 || HasEntranceInRange(player, target, bt.SuperweaponEntranceRange);
    }

    /// <summary>True if an own live finished entrance building lies within <paramref name="range"/> cells of <paramref name="target"/>.</summary>
    public bool HasEntranceInRange(byte player, CellCoord target, int range)
    {
        for (int i = 1; i < _buildings.Capacity; i++)
            if (IsTunnelNode(i, player) && FootprintDistance(i, target) <= range) return true;
        return false;
    }

    /// <summary>Per tick (last in RunEffects): charge superweapon buildings.</summary>
    private void RunSuperweaponCharge()
    {
        for (int i = _buildings.Slots.NextAlive(1); i < _buildings.Capacity; i = _buildings.Slots.NextAlive(i + 1))
        {
            // M-28 (s66): live slots only, same ascending order
            BuildingType bt = BuildingTypeAt(i);
            if (!IsSuperweapon(bt) || _buildings.Health[i] <= 0 || _players.Defeated[_buildings.Player[i]]) continue;
            int rate = ChargeRatePermille(_buildings.Player[i]);
            // Integer accumulator from the tick number: advances on exactly rate/1000 of the ticks, no stored remainder.
            if ((long)(Tick + 1) * rate / 1000 == (long)Tick * rate / 1000) continue;
            if (_effects.BuildingCharge[i] < bt.SuperweaponChargeTicks) _effects.BuildingCharge[i]++;
        }
    }

    private int SalvoRadiusOf(BuildingType bt, byte player)
    {
        WarheadType wh = SuperweaponWarhead(player, bt);
        if (wh.StormTicks > 0 && wh.StormRadius > 0) return wh.StormRadius;   // S67 #50: the drawn circle is the storm's real radius (6), not the default blast radius (5)
        return wh.SalvoMissiles > 0 && wh.SalvoDamage > 0 ? wh.SalvoRadius : SuperweaponBlastRadius;
    }

    private static bool IsSuperweapon(BuildingType bt) => bt.Superweapon.Length > 0 && bt.SuperweaponChargeTicks > 0;

    /// <summary>Charge speed of a player's superweapons in per mille (1000 = full, 0 = paused); see the rules at the top.</summary>
    private int ChargeRatePermille(byte player)
    {
        int band = PowerBand(player);
        if (band == 0) return 1000;
        if (band >= 3) return 0;
        IReadOnlyList<int> slow = Setup.Rules.Economy.LowPowerSlowdownPermille;
        int s = band <= slow.Count ? slow[band - 1] : 1000;
        return s <= 1000 ? 1000 : 1_000_000 / s;
    }

    private WarheadType SuperweaponWarhead(byte owner, BuildingType bt)
    {
        IReadOnlyList<WarheadType> all = RulesOf(owner).Warheads;
        foreach (string id in new[] { bt.Superweapon + "_blast", "dir_meltdown_blast" })
            for (int w = 0; w < all.Count; w++) if (all[w].Id == id) return all[w];
        return new WarheadType("superweapon", new[] { 100, 100, 100, 100, 100 }, SuperweaponBlastRadius, false);
    }

    private int FootprintDistance(int building, CellCoord cell)
    {
        BuildingType bt = BuildingTypeAt(building);
        CellCoord tl = _buildings.Cell[building];
        int dx = Math.Max(Math.Max(tl.X - cell.X, cell.X - (tl.X + bt.FootprintW - 1)), 0);
        int dy = Math.Max(Math.Max(tl.Y - cell.Y, cell.Y - (tl.Y + bt.FootprintH - 1)), 0);
        return Math.Max(dx, dy);
    }

    private static LeptonCoord CellCentre(CellCoord c) =>
        new((c.X << SimConstants.LeptonShift) + SimConstants.LeptonsPerCell / 2, (c.Y << SimConstants.LeptonShift) + SimConstants.LeptonsPerCell / 2);

    private IReadOnlyList<SuperweaponView> SuperweaponViews(byte player)
    {
        List<SuperweaponView>? list = null;
        int rate = ChargeRatePermille(player);
        for (int i = _buildings.Slots.NextAlive(1); i < _buildings.Capacity; i = _buildings.Slots.NextAlive(i + 1))
        {
            if (_buildings.Player[i] != player || _buildings.Health[i] <= 0) continue;
            BuildingType bt = BuildingTypeAt(i);
            if (!IsSuperweapon(bt)) continue;
            int charge = Math.Min(_effects.BuildingCharge[i], bt.SuperweaponChargeTicks);
            bool ready = charge >= bt.SuperweaponChargeTicks;
            (list ??= new List<SuperweaponView>()).Add(new SuperweaponView(_buildings.Slots.IdOf(i), _buildings.TypeIndex[i], bt.Superweapon,
                charge, bt.SuperweaponChargeTicks, ready, !ready && rate == 0, bt.SuperweaponEntranceRange)
                { BlastRadius = SalvoRadiusOf(bt, player), Owner = player });
        }
        return list ?? (IReadOnlyList<SuperweaponView>)Array.Empty<SuperweaponView>();
    }
}
