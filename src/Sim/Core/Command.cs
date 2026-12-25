// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Sim.Core;

/// <summary>v1 command kinds (design/01_architecture.md §4). Append only; values are persisted in replays.</summary>
public enum CommandKind : byte
{
    Move = 0, AttackMove = 1, Attack = 2, Stop = 3, Guard = 4, Scatter = 5, Deploy = 6, Harvest = 7,
    Return = 8, Enter = 9, Build = 10, Place = 11, Cancel = 12, Sell = 13, Repair = 14, Rally = 15,
    SetStance = 16, PowerToggle = 17, Special = 18, Debug = 19, Chat = 20,
    /// <summary>M3: upgrade a building in place (Hatch to Bore Head). Subject = building, Arg = target building type index.</summary>
    Upgrade = 21,
    /// <summary>M4: empty a garrisoned building or a transport. Subject = the building (Arg low byte 2 = Building) or a transport
    /// vehicle (Arg low byte 0 = Vehicle, an alias of Deploy-unload). Cell is ignored in M4 (M7: the shore cell for landing craft).</summary>
    Unload = 22,
    /// <summary>M5-01: a commander's strategy for the issuing player (docs/design/09_m5_plan.md §3). Arg = <see cref="DirectiveCodec.Pack"/>,
    /// Cell = focus cell or <see cref="Directive.NoCell"/>; Subject/Target unused. Stored per player, never acted on by the sim.</summary>
    Directive = 23,
    /// <summary>M6-02: pack or unpack a Left Behind rig (docs/design/10_m6_plan.md §3.1). Subject = a rig building (starts packing into its
    /// <see cref="Rules.BuildingType.PacksInto"/> vehicle) or a packed rig vehicle (starts unpacking into its
    /// <see cref="Rules.VehicleType.UnpacksInto"/> building with Cell = the top-left cell of the target footprint). Arg, Target unused.
    /// Behaviour arrives with M6-03; until then the sim ignores the command.</summary>
    Pack = 24,
    /// <summary>S15 (M11-10i): hold or resume the front item of a production lane. Arg = <see cref="Rules.ProductionCategory"/> (any lane,
    /// Upgrade included), Arg2 = 1 to hold, 0 to resume. A held item makes no progress and spends no credits; cancelling it refunds what was
    /// spent. Ignored when the lane is empty. Never sent by the AI.</summary>
    Hold = 25,
    /// <summary>S19 D-205 (FAD-05): fire at a ground cell. Subject = a vehicle or soldier (Arg low byte = its <see cref="ActorKind"/>),
    /// Cell = the aim point. The unit closes to weapon range and fires at the cell until given another order (the classic force-fire);
    /// it is how a Decon Truck cleans bare hot ground. Refused for an anti-air-only weapon, an unarmed unit or an off-map cell.
    /// The AI sends it for its Decon and Foam Trucks only (S73).</summary>
    AttackGround = 26,
    /// <summary>S19 D-205 (M13-15): Shift+right-click. Subject = a vehicle or soldier (Arg low byte = its <see cref="ActorKind"/>), Cell = the
    /// waypoint, Arg bit 8 set = it is an attack-move (clear = a plain move). An idle unit starts it at once; a busy one appends it to its
    /// queue of at most <see cref="Combat.CombatState.MaxWaypoints"/> waypoints, run in order each time the unit would fall idle. Any plain
    /// order (Move, Stop, Attack, ...) clears the queue. Refused for an off-map cell or a full queue. Never sent by the AI.</summary>
    QueueOrder = 27,
    /// <summary>S24 (M5-12, D-241): a commander order for one player (<see cref="CommanderOrder"/>, packed by <see cref="CommanderOrderCodec"/>).
    /// Cell = the order's cell, Arg = <see cref="CommanderOrderCodec.Pack"/> (kind, slot, amount), Arg2 = the due tick (0 = at once).
    /// Stored in the "commander_orders" state part and read by the tiered AI; the sim itself never acts on it. Sent by the LLM commander only.</summary>
    CommanderOrder = 28,
    /// <summary>S44 M-15: put a Landing Beacon on a soft land cell. Subject = a vehicle (a landing craft or Skyhook with beacon_drop) or a soldier
    /// (a Pioneer or Combat Diver with beacon_build), Arg low byte = its <see cref="ActorKind"/>, Cell = the target cell. The actor closes to
    /// within 1 cell, then a vehicle drops the beacon at once and a soldier builds it over the building's build time. Refused for water, a
    /// building or occupied cell, a player who cannot pay, or an actor without the ability. See Simulation.BeaconDelivery.cs.</summary>
    DropBeacon = 29,
    /// <summary>S56 A-09 (design 23): an LLM build plan for one player (<see cref="BuildPlan"/>, packed by <see cref="BuildPlanCodec"/>).
    /// Arg = <see cref="BuildPlanCodec.Pack"/> (opener index, tempo). Stored in the "build_plan" state part and read by the tiered AI; the sim
    /// never acts on it. At most <see cref="BuildPlanCodec.MaxPicks"/> accepted per player (the first pick and one re-pick); later ones are dropped.</summary>
    BuildPlan = 30,
    /// <summary>S74 (D-456): the issuing player gives up (skirmish and LAN games only; ignored in missions): it is defeated at once and everything it owns is
    /// destroyed. Subject, Target, Cell and Arg are unused. Sent by a beaten AI. See Simulation.Surrender.cs.</summary>
    Surrender = 31,
}

/// <summary>
/// The only way anything outside Simulation.Step changes sim state. Fixed generic payload for v1:
/// Subject = the acting entity, Target = target entity, Cell = target cell, Arg = kind-specific int
/// (type index for Build/Place, ...). SetStance (S19): Subject = a vehicle or soldier, Arg low byte = its <see cref="ActorKind"/>, Arg bits
/// 8..15 = the <see cref="UnitStance"/>. Step sorts by (Player, Sequence).
/// For Move and Stop, Arg = (int)<see cref="ActorKind"/> of the Subject (0 = Vehicle, 1 = Infantry), because an
/// EntityId alone does not say which store it indexes. Move queues a Move mission to Cell; Stop queues Stop.
/// Attack / AttackMove / Guard (M1-09): Arg low byte = subject ActorKind, Arg bits 8..15 = target ActorKind (Attack),
/// Cell = destination (AttackMove) or guard point (Guard).
/// M2 payloads: Build = (Arg = <see cref="Rules.ProductionCategory"/>, Arg2 = type index in that category; queues an item);
/// Cancel = (Arg = category, Arg2 = queue position); Place = (Arg = building type index, Cell = top-left; only a ready
/// item outside setup); Rally = (Subject = factory building; sets it as the primary factory and the rally Cell);
/// Sell = (Subject = building); Repair = (Subject = building; toggles); Harvest = (Subject = vehicle, optional Cell
/// to harvest near); Return = (Subject = harvester; go dock and unload).
/// M3 payloads (design 05 §1–§4; routing in Simulation.Transport.cs / Upgrades.cs / Effects.cs):
/// Enter = (Subject = the unit, Arg low byte = subject ActorKind (Vehicle/Infantry), Arg bits 8..15 = target ActorKind,
/// Target = what to enter). Routed by target: an own or allied vehicle = board that transport (M3-06); an own building with
/// an entrance = tunnel transit with that building as the DESTINATION (the unit walks to the nearest own entrance that fits,
/// M3-02); any other building = engineer action (capture an enemy building below half health, repair a friendly one, M3-06).
/// Deploy = (Subject = vehicle; Cell = target cell for a burrowing deployer such as the Bore, ignored otherwise). Routed by the
/// vehicle type: Passengers &gt; 0 = unload (M3-06); DeploysInto &gt;= 0 = deploy (M3-03).
/// Upgrade = (Subject = building, Arg = target building type index; cost = difference, M3-03).
/// Special = (Subject = superweapon building, Cell = target; M3-13).
/// Build with Arg = <see cref="Rules.ProductionCategory.Upgrade"/> = (Arg2 = upgrade index in SimRules.Upgrades; researched at
/// a building with Researches, M3-06); Cancel with Arg = Upgrade = (Arg2 = queue position).
/// Arg2 (M1.5, review B-8) = second kind-specific int, default 0 (Debug: see DebugOp). Sorting is total over
/// (Player, Sequence, Kind, Subject, Target, Cell, Arg, Arg2), so ties never depend on input order.
/// </summary>
public readonly record struct Command(
    int ExecTick, byte Player, ushort Sequence, CommandKind Kind,
    EntityId Subject, EntityId Target, CellCoord Cell, int Arg, int Arg2 = 0);
