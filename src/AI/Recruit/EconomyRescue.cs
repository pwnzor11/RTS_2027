// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// M4-12 (flag ReplaceHarvesters; finishing games): a side whose harvesters are all dead and whose funds cannot pay for a new one (or for
/// the refinery that brings one) has no way back, and in M3 that froze the game: both sides broke, a few units left, the yard's free
/// repair out-healing them. This sells the least needed structures (never the yard, a refinery, a factory, the last power plant or a
/// structure that is still needed to build the harvester), dearest refund first, one per <see cref="GapTicks"/>, until the funds cover the
/// harvester; items in production are cancelled first for their refund, and nothing else is bought meanwhile (<see cref="Saving"/>). The production manager then buys it (the harvester comes first, see <see cref="TierPlanner.WantedHarvester"/>).
/// </summary>
internal sealed class EconomyRescue
{
    /// <summary>Ticks between two sales.</summary>
    public const int GapTicks = 60;
    private int _last = -GapTicks;
    private int _harv = -2, _refinery = -2, _factory = -2;
    private bool _hadHarvester;
    private static readonly ProductionCategory[] Lanes =
        [ProductionCategory.Structure, ProductionCategory.Defence, ProductionCategory.Vehicle, ProductionCategory.Infantry, ProductionCategory.Aircraft];

    private static readonly ProductionCategory[] BuildLanes = [ProductionCategory.Structure, ProductionCategory.Defence];

    /// <summary>Production items cancelled for their refund.</summary>
    public int Cancelled { get; private set; }

    /// <summary>Structures sold so far.</summary>
    public int Sold { get; private set; }

    /// <summary>True while the rescue is saving up: the build order and the unit lanes hold back (only the harvester, or the refinery
    /// that brings one, is bought), so the refunds are not spent on anything else.</summary>
    public bool Saving { get; private set; }

    /// <summary>The refinery type that is still allowed while <see cref="Saving"/> (it brings a free harvester), or -1.</summary>
    public int RefineryType => _refinery < 0 ? -1 : _refinery;

    /// <summary>Ticks without a harvester unloading after which a side counts as out of income (the map is mined out, or the
    /// harvesters cannot reach a field).</summary>
    public const int StalledIncomeTicks = 2400;   // (tune)

    /// <summary>True while the side's funds have not risen for <see cref="StalledIncomeTicks"/> (no income: the fields are mined out or
    /// the harvesters cannot reach them): it stops building structures, sells spare ones for one last army and empties its garrisons
    /// (see <see cref="GarrisonManager"/>).</summary>
    public bool Broke { get; private set; }

    /// <summary>s43 (A43-AI-01): while <see cref="Broke"/> the lifeline structure (the refinery, else the war factory) that is missing and can be built, or -1.
    /// Only that one structure is exempt from the stalled-income freeze; set by <see cref="Think"/>.</summary>
    public int LifelineType { get; private set; } = -1;

    /// <summary>s43 (A43-AI-01): true when <see cref="LifelineType"/> can be paid for now, so the build order may start it.</summary>
    public bool LifelineAffordable { get; private set; }

    /// <summary>s43 (A43-AI-01): true while a lifeline rebuild is wanted: the unit lanes hold back so the credits are not spent on units first.
    /// Released when there is nothing left to sell for it and it cannot be paid.</summary>
    public bool LifelineSaving { get; private set; }

    private int _lastUnload;
    private readonly Dictionary<ulong, MissionKind> _harvMission = new();

    public void Think(RecruitKnowledge k, ICommandSink sink, RecruitFaction faction)
    {
        int tick = k.View.Tick;
        // an unload shows as a harvester going from Return back to Harvest (own missions are in the view; funds are no signal because
        // production spends credits as they arrive)
        foreach (ViewActor h in k.Harvesters)
        {
            ulong key = RecruitKnowledge.KeyOf(h);
            if (_harvMission.TryGetValue(key, out MissionKind before) && before == MissionKind.Return && h.Mission != MissionKind.Return) _lastUnload = tick;
            _harvMission[key] = h.Mission;
        }
        if (!_hadHarvester) _lastUnload = tick;
        Broke = _hadHarvester && tick - _lastUnload >= StalledIncomeTicks;
        LifelineType = -1; LifelineAffordable = false; LifelineSaving = false;
        if (AiFixes.BrokeRebuildsEconomy && Broke && k.HaveYard) FindLifeline(k, faction);
        if (Broke && (k.Harvesters.Count > 0 || LifelineType >= 0))
        {
            // income has stalled: stop paying for structures (cancel them for the refund), sell what the army does not need, units only
            Saving = false;
            LifelineSaving = LifelineType >= 0;
            if (tick - _last < GapTicks) return;
            bool lifelineQueued = false, lifelineStalled = false;
            foreach (ProductionCategory cat in BuildLanes)
                if (k.Queue(cat).Items.Count > 0)
                {
                    if (LifelineType >= 0 && k.Queue(cat).Items[0].TypeIndex == LifelineType) { lifelineQueued = true; lifelineStalled = k.Queue(cat).Items[0].Stalled; continue; }   // s43: the rebuild is not cancelled
                    _last = tick; Cancelled++;
                    sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)cat);
                    return;
                }
            if (LifelineType >= 0 && (lifelineQueued ? lifelineStalled : !LifelineAffordable))
            {
                // s43 (A43-AI-01): the rebuild is saved for like the harvester rescue does: unit production is cancelled for its refund, then structures are sold
                foreach (ProductionCategory cat in Lanes)
                {
                    if (cat == ProductionCategory.Structure || cat == ProductionCategory.Defence || k.Queue(cat).Items.Count == 0) continue;
                    _last = tick; Cancelled++;
                    sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)cat);
                    return;
                }
                if (!SellOne(k, sink, faction, keepProduction: false)) LifelineSaving = false;   // nothing left to sell: spend what there is
                return;
            }
            // S73 (#58): with no unit left and too little for one, the defences are the last thing to turn into a fighter
            if (tick - _last >= GapTicks * 5 && !SellOne(k, sink, faction, keepProduction: true) && NoFighterLeft(k)) SellOne(k, sink, faction, keepProduction: false, defencesOnly: true);
            return;
        }
        if (k.Harvesters.Count > 0) _hadHarvester = true;
        // both factions start without a harvester (it comes with the first refinery): the rescue is armed only once one was owned
        if (k.Harvesters.Count > 0 || !k.HaveYard || !_hadHarvester) { Saving = false; return; }
        if (tick - _last < GapTicks) return;
        SimRules rules = k.Rules;
        if (_harv == -2) _harv = SimRules.IndexOf(rules.Vehicles, faction.HarvesterId, v => v.Id);
        if (_refinery == -2) _refinery = SimRules.IndexOf(rules.Buildings, faction.RefineryId, b => b.Id);
        if (_harv < 0 || _refinery < 0) return;
        int funds = k.Hud.Cash + k.Hud.Stored;
        int unpaid = -1;   // S15: credits still owed on a harvester that is in the queue but stalled for lack of money
        // S73 (M23-03b): over the supply cap the harvester cannot be queued or finished, however much money there is
        bool haveRefinery = k.BuildingCount[_refinery] > 0;
        bool blocked = haveRefinery && SupplyBlocks(k, _harv);
        foreach (QueueItemView it in k.Queue(ProductionCategory.Vehicle).Items)
            if (it.TypeIndex == _harv)
            {
                if (!it.Stalled)
                {
                    if (blocked) Saving = false;   // waiting for supply: let normal play go on
                    return;   // already bought and being built
                }
                unpaid = (int)((long)rules.Vehicles[_harv].Cost * (1000 - it.ProgressPermille) / 1000);
            }
        // a refinery brings a free harvester; with one standing a harvester is bought at the factory
        int need = unpaid >= 0 ? unpaid : haveRefinery ? rules.Vehicles[_harv].Cost : rules.Buildings[_refinery].Cost;
        // s24 D-242: nothing to save for when the thing cannot be bought at all (the factory that builds the harvester is gone: s23 draw mirror s6g2,
        // 1345 credits unspent to the end because Saving held every lane)
        if (!blocked && !CanBuy(k, _harv, _refinery, haveRefinery)) { Saving = false; return; }
        if (haveRefinery && funds >= need)
        {
            // S73: money in hand and still no harvester: clear an item that cannot finish out of its way, and never hold everything behind the cap
            QueueView veh = k.Queue(ProductionCategory.Vehicle);
            if (veh.Items.Count > 0 && veh.Items[0].TypeIndex != _harv && (veh.Items[0].Held || blocked))
            {
                _last = tick; Cancelled++;
                sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)ProductionCategory.Vehicle);
            }
            if (blocked) { Saving = false; return; }
        }
        Saving = true;
        if (funds >= need) return;
        // money already sunk into a structure or unit in production comes back when it is cancelled (front items only)
        foreach (ProductionCategory cat in Lanes)
        {
            QueueView q = k.Queue(cat);
            if (q.Items.Count == 0) continue;
            int t = q.Items[0].TypeIndex;
            if (cat == ProductionCategory.Structure && (t == _refinery || blocked)) continue;   // S73: the supply (or its power) is what unblocks
            if (cat == ProductionCategory.Vehicle && t == _harv) continue;
            _last = tick;
            Cancelled++;
            sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)cat);   // Arg = category, Arg2 = 0 (front item)
            return;
        }

        if (!SellOne(k, sink, faction, keepProduction: false, supplyWanted: blocked || haveRefinery ? SupplyOf(k, _harv) : 0)) Saving = false;   // nothing left to sell: spend what there is (Recruit rule)
    }

    private static int SupplyOf(RecruitKnowledge k, int vehicleType) =>
        k.Rules.Supply.Enabled ? k.Rules.Supply.SupplyOf(k.Rules.Vehicles[vehicleType].Cost, k.Rules.Vehicles[vehicleType].Supply) : 0;

    /// <summary>S73 (M23-03b): true when this vehicle does not fit under the supply cap: the sim then leaves it out of the buildable list (the
    /// option says why), or pauses it in its queue.</summary>
    internal static bool SupplyBlocks(RecruitKnowledge k, int vehicleType)
    {
        SupplyView s = k.Hud.Supply;
        if (s.Cap <= 0 || SupplyOf(k, vehicleType) <= 0) return false;
        foreach (QueueItemView it in k.Queue(ProductionCategory.Vehicle).Items)
            if (it.TypeIndex == vehicleType) return s.Used + SupplyOf(k, vehicleType) > s.Cap;
        foreach (BuildOption o in k.Hud.Options)
            if (o.Category == ProductionCategory.Vehicle && o.TypeIndex == vehicleType) return o.Blocked == QueueBlockReason.SupplyCap;
        return false;
    }

    /// <summary>S73: true when the side has no armed unit, nothing in production and cannot pay for one.</summary>
    internal static bool NoFighterLeft(RecruitKnowledge k)
    {
        foreach (ViewActor a in k.Own)
        {
            if (a.Kind == ActorKind.Infantry && k.Rules.Infantry[a.TypeIndex].PrimaryWeapon >= 0) return false;
            if (a.Kind == ActorKind.Vehicle && k.Rules.Vehicles[a.TypeIndex] is { PrimaryWeapon: >= 0, HarvestCapacity: <= 0 }) return false;
        }
        foreach (QueueView q in k.Hud.Queues) if (q.Items.Count > 0 && !q.Items[0].Stalled && !q.Items[0].Held) return false;
        int fighter = MilitaryManager.CheapestFighter(k);
        return fighter != int.MaxValue && k.Hud.Cash + k.Hud.Stored < fighter;
    }

    /// <summary>s43 (A43-AI-01): sets <see cref="LifelineType"/> (refinery first, then the war factory) when it is missing and buildable.</summary>
    private void FindLifeline(RecruitKnowledge k, RecruitFaction faction)
    {
        SimRules rules = k.Rules;
        if (_refinery == -2) _refinery = SimRules.IndexOf(rules.Buildings, faction.RefineryId, b => b.Id);
        if (_factory == -2) _factory = SimRules.IndexOf(rules.Buildings, faction.FactoryId, b => b.Id);
        int pick = _refinery >= 0 && k.BuildingCount[_refinery] == 0 ? _refinery : _factory >= 0 && k.BuildingCount[_factory] == 0 ? _factory : -1;
        if (pick < 0 || !k.Buildable(rules.Buildings[pick].Category, pick)) return;
        LifelineType = pick;
        LifelineAffordable = k.Hud.Cash + k.Hud.Stored >= rules.Buildings[pick].Cost;
    }

    /// <summary>s24 D-242: true when the harvester (refinery standing) or the refinery (none standing) can be bought now: its producer exists and its tech is met.</summary>
    internal static bool CanBuy(RecruitKnowledge k, int harvester, int refinery, bool haveRefinery) =>
        haveRefinery ? k.Buildable(ProductionCategory.Vehicle, harvester) : k.Buildable(ProductionCategory.Structure, refinery);

    /// <summary>s23 D-235 (B3): true while an own unit is on the EnterTunnel mission (walking to a hatch or tunnel entrance).</summary>
    internal static bool AnyEnteringTunnel(RecruitKnowledge k)
    {
        foreach (ViewActor a in k.Own) if (a.Mission == MissionKind.EnterTunnel) return true;
        return false;
    }

    /// <summary>M13-39: false when selling a structure that makes <paramref name="buildingPower"/> would leave the grid short
    /// (power made below power used): the income-stall sale (<see cref="Broke"/>) used to sell Reactor Vents into a power collapse
    /// (slow production, no tier-3 gate) while the harvesters were merely stuck. Structures that make no power are always fine.</summary>
    internal static bool KeepsPower(int powerOut, int powerUse, int buildingPower) =>
        buildingPower <= 0 || powerOut - buildingPower >= powerUse;

    /// <summary>S67 #57: false when selling a structure that gives <paramref name="provided"/> supply would leave the cap below the supply in use
    /// (a Ration Hall sold in the income-stall rescue left an army of 200 supply against a cap of 20, so nothing could be built). Structures that
    /// give no supply are always fine; a cap of 0 means the rules have no supply cap at all.</summary>
    internal static bool KeepsSupply(int cap, int used, int provided) =>
        provided <= 0 || cap <= 0 || cap - provided >= used;

    /// <summary>Sells the structure with the dearest refund that is not needed (yard, refinery, factory, last power plant, an occupied
    /// garrison; with <paramref name="keepProduction"/> also the barracks and any producer). False when there is none.</summary>
    internal bool SellOne(RecruitKnowledge k, ICommandSink sink, RecruitFaction faction, bool keepProduction, bool defencesOnly = false, int supplyWanted = 0)
    {
        SimRules rules = k.Rules;
        int powerPlants = 0;
        foreach (ViewActor b in k.Buildings) if (rules.Buildings[b.TypeIndex].Power > 0) powerPlants++;
        ViewActor? pick = null;
        int bestRefund = 0;
        bool entering = AnyEnteringTunnel(k);
        foreach (ViewActor b in k.Buildings)
        {
            BuildingType bt = rules.Buildings[b.TypeIndex];
            if (entering && bt.Entrance != TunnelSize.None) continue;   // s23 D-235 (B3): units still walk to a hatch; selling it strands them (d13: 10 conscripts, 10 000 ticks)
            if (bt.SuperweaponChargeTicks > 0 || k.IsHeld(b)) continue;   // S67 (D-419): never sell a superweapon or a building the mission script owns
            if (bt.Id == faction.YardId || bt.Id == faction.RefineryId || bt.Id == faction.FactoryId || bt.Wall || bt.Gate) continue;
            if (defencesOnly && bt.PrimaryWeapon < 0) continue;
            if (keepProduction && (bt.Produces != null || bt.Id == faction.BarracksId || bt.PrimaryWeapon >= 0)) continue;
            if (bt.Power > 0 && powerPlants <= 1) continue;
            if (!KeepsPower(k.Hud.PowerOut, k.Hud.PowerUse, bt.Power)) continue;   // M13-39: a sale must not push the base into low power
            if (!KeepsSupply(k.Hud.Supply.Cap, k.Hud.Supply.Used + supplyWanted, bt.SupplyProvided)) continue;   // S67 #57: nor below the supply in use
            if (bt.Cost <= 0 || bt.Garrison > 0 && k.View.OccupantsOf(b.Id) > 0) continue;
            int refund = (int)((long)bt.Cost * rules.Economy.SellRefundPermille / 1000);
            if (refund > bestRefund) { bestRefund = refund; pick = b; }
        }
        if (pick is not ViewActor sell) return false;
        _last = k.View.Tick;
        Sold++;
        sink.Issue(CommandKind.Sell, sell.Id, ActorKind.Building);
        return true;
    }
    // ---- M3-21: AI save/restore. Appended at the end of the class; the format is private to the matching Restore. ----

    /// <summary>M3-21: writes the sale timer, the income watchdog and the counters.</summary>
    internal void Snapshot(BinaryWriter w)
    {
        w.Write(_last); w.Write(_harv); w.Write(_refinery); w.Write(_hadHarvester); w.Write(_lastUnload);
        AiSnapshot.WriteMap(w, _harvMission, (bw, m) => bw.Write((byte)m));
        w.Write(Cancelled); w.Write(Sold); w.Write(Saving); w.Write(Broke);
    }

    /// <summary>M3-21: reads what <see cref="Snapshot"/> wrote.</summary>
    internal void Restore(BinaryReader r)
    {
        _last = r.ReadInt32(); _harv = r.ReadInt32(); _refinery = r.ReadInt32(); _hadHarvester = r.ReadBoolean(); _lastUnload = r.ReadInt32();
        AiSnapshot.ReadMap(r, _harvMission, br => (MissionKind)br.ReadByte());
        Cancelled = r.ReadInt32(); Sold = r.ReadInt32(); Saving = r.ReadBoolean(); Broke = r.ReadBoolean();
    }
}
