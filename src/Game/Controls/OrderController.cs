// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Render;
using Rts.Game.Sandbox;
using Rts.Game.Ui;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.Game.Controls;

/// <summary>
/// Turns keys and right-clicks into orders for the selected units. Every order goes through
/// <see cref="SimSnapshotSource.Order"/>, the same path a script uses. Keys: A arms attack-move (the next right-click
/// on the ground is an attack-move; A again disarms), S stops, G guards at each unit's own cell, X scatters, D deploys (M3: a
/// land-train or a transport at once; a Bore after D then a right-click on the cell to dig at).
/// Right-click: an enemy under the cursor is an Attack (an Engineer on an enemy or neutral building Enters to capture it, and on an own
/// damaged building Enters to repair it), an own transport (for infantry) or own tunnel entrance (for units that fit
/// it) is an Enter, the ground is a Move (or an attack-move when armed). M6-09: a unit that salvages (a Hauler or Tinker) right-clicking a wreck
/// is a Harvest on that cell. M11-10a: a harvester (any vehicle with harvest_capacity) right-clicking a resource
/// field is a Harvest there and right-clicking an own refinery is a Return (<see cref="HarvestOrders"/>).
/// </summary>
public sealed class OrderController
{
    private readonly SimSnapshotSource _source;
    private readonly Selection _selection;
    private readonly List<WreckView> _wrecks = new();   // M6-09: refreshed on each right click

    /// <summary>Creates the controller for the local player's selection.</summary>
    public OrderController(SimSnapshotSource source, Selection selection)
    {
        _source = source;
        _selection = selection;
    }

    /// <summary>True after A, until the next click (left or right), Esc, or A again.</summary>
    public bool AttackMoveArmed { get; private set; }

    /// <summary>True after D when a selected unit deploys at a chosen cell (a Bore), until the next right-click or D again.</summary>
    public bool DeployArmed { get; private set; }

    /// <summary>O1: where the order rings are queued (set by the game screen; null in tests).</summary>
    public OrderFeedback? Feedback { get; set; }

    /// <summary>S67 #48/#49: raised with a <see cref="UiText"/> key when an order is not given because the sim would drop it; the screen shows a toast and the deny sound.</summary>
    public event Action<string>? Refused;

    /// <summary>True while any order waits for a click (attack-move or a deploy cell).</summary>
    public bool AnyArmed => AttackMoveArmed || DeployArmed;

    /// <summary>Esc: disarms attack-move and deploy. Returns true when something was armed (the key is then used up).</summary>
    public bool CancelArmed()
    {
        bool was = AnyArmed;
        AttackMoveArmed = false;
        DeployArmed = false;
        return was;
    }

    /// <summary>M4-09: the building the player has selected (set by the screen each frame; <see cref="EntityId.None"/> = none).
    /// D on a garrisoned own building then sends Unload.</summary>
    public EntityId SelectedBuilding { get; set; } = EntityId.None;

    /// <summary>The arming rule: attack-move arms only when at least one selected unit can attack (a building alone, or no unit, does not arm).</summary>
    /// <param name="selectedCanAttack">For each selected unit, whether it has a weapon.</param>
    public static bool CanArm(IEnumerable<bool> selectedCanAttack) => selectedCanAttack.Any(c => c);

    private bool UnitCanAttack(UnitKey unit)
    {
        if (!_source.TryGetTypeIndex(unit, out int type)) return false;
        Rts.Sim.Rules.SimRules r = _source.Rules;
        return unit.Kind == ActorKind.Vehicle
            ? (uint)type < (uint)r.Vehicles.Count && (r.Vehicles[type].PrimaryWeapon >= 0 || r.Vehicles[type].SecondaryWeapon >= 0 || r.Vehicles[type].TertiaryWeapon >= 0)   // PT-9
            : (uint)type < (uint)r.Infantry.Count && r.Infantry[type].PrimaryWeapon >= 0;
    }

    /// <summary>Handles an order action whose key went down this frame. Ignores actions that are not orders.</summary>
    public void KeyPressed(GameAction action)
    {
        switch (action)
        {
            case GameAction.AttackMove:
                if (AttackMoveArmed) AttackMoveArmed = false;
                else AttackMoveArmed = CanArm(_selection.Units.Select(UnitCanAttack));
                break;
            case GameAction.Stop:
                IssueToSelection(CommandKind.Stop);
                break;
            case GameAction.Deploy:
                if (!TryUnloadSelectedBuilding()) Deploy();
                break;
            case GameAction.Scatter:
                IssueToSelection(CommandKind.Scatter);
                break;
            case GameAction.StanceAggressive:
                SetStance(UnitStance.Aggressive);
                break;
            case GameAction.StanceDefensive:
                SetStance(UnitStance.Defensive);
                break;
            case GameAction.StanceHoldFire:
                SetStance(UnitStance.HoldFire);
                break;
            case GameAction.Guard:
                foreach (UnitKey unit in _selection.Units.ToList())
                {
                    if (_source.TryGetPosition(unit, out LeptonCoord at)) _source.Order(CommandKind.Guard, unit, at.ToCell());
                }
                break;
        }
    }

    /// <summary>S19 (M13-15): sets the stance of every selected unit that has a weapon (an unarmed unit has nothing to hold).</summary>
    private void SetStance(UnitStance stance)
    {
        foreach (UnitKey unit in _selection.Units.ToList())
            if (UnitCanAttack(unit)) _source.OrderStance(unit, stance);
    }

    /// <summary>S19 (FAD-05): the order a forced-fire click (Ctrl + right-click) gives the selection: attack the ground cell.</summary>
    public const CommandKind ForceFireOrder = CommandKind.AttackGround;

    /// <summary>Handles a right-click at a screen point, using the units as drawn this frame for picking. <paramref name="forceFire"/>
    /// (Ctrl held, S19 FAD-05) sends the whole selection an attack-ground order on the clicked cell instead of any other order.
    /// <paramref name="queue"/> (Shift held, S19 M13-15) makes a plain move or attack-move on the ground a queued waypoint instead; every
    /// other kind of click is an ordinary order, except that (U-05) Shift on an enemy appends an attack-move waypoint on it.</summary>
    public void RightClick(Point screen, Camera camera, IReadOnlyList<RenderUnit> units, bool forceFire = false, bool queue = false)
    {
        bool armed = AttackMoveArmed;
        bool deployArmed = DeployArmed;
        AttackMoveArmed = false;
        DeployArmed = false;
        if (_selection.Count == 0) return;

        Vector2 world = camera.WorldFromScreen(screen);
        CellCoord cell = Camera.CellAt(world);
        if (deployArmed)
        {
            DeployAt(cell);
            return;
        }

        if (forceFire)
        {
            if (!_source.Map.Contains(cell)) return;
            foreach (UnitKey unit in _selection.Units.ToList()) _source.Order(ForceFireOrder, unit, cell);
            Feedback?.Add(Camera.CentreOf(cell), OrderMarkKind.Attack);
            return;
        }

        ActorRef? enemy = TargetPicker.Pick(units, _source.Current, world, _source.Local, p => _source.Sim.RelationOf(_source.Local, p));
        (ActorRef Target, int TypeIndex)? own = enemy is null
            ? TargetPicker.PickOwn(units, _source.Current, world, _source.Local, _selection.Contains)
            : null;
        EntityId buildingId = enemy is { Kind: ActorKind.Building } e ? e.Id : own is { Target.Kind: ActorKind.Building } o ? o.Target.Id : EntityId.None;
        BuildingView? building = buildingId.IsNone ? null : ViewOf(buildingId);
        bool wreckHere = false;
        if (!armed && _source.Map.Contains(cell))
        {
            _source.Sim.ViewFor(_source.Local).CopyWrecks(_wrecks);
            wreckHere = SalvageOrders.WreckAt(_wrecks, cell);
        }

        // M13-32: only a cell the player has explored counts as a field (the cursor, CursorPreview.Probe, uses the same rule)
        PlayerView fieldView = _source.Sim.ViewFor(_source.Local);
        OverlayKind overlay = !armed && _source.Map.Contains(cell) && fieldView.VisionAt(cell) > 0 ? fieldView.OverlayAt(cell) : OverlayKind.None;
        bool ownBuilding = building is BuildingView ob && ob.Player == _source.Local;

        OrderMarkKind? mark = null;   // O1: one ring per click, not one per unit
        foreach (UnitKey unit in _selection.Units.ToList())
        {
            BuildingClick click = BuildingClick.None;
            if (building is BuildingView view && _source.TryGetTypeIndex(unit, out int type))
            {
                Relation relation = _source.Sim.RelationOf(_source.Local, view.Player);
                click = GarrisonOrders.Classify(_source.Rules, unit.Kind, type, view, relation);
            }

            if (click is BuildingClick.Capture or BuildingClick.Repair or BuildingClick.EnterTunnel or BuildingClick.Garrison)
            {
                _source.Order(CommandKind.Enter, unit, default, new ActorRef(ActorKind.Building, buildingId));   // M3-INT / M4-09
                mark ??= OrderMarkKind.Move;
            }
            else if (click == BuildingClick.Attack || (building is null && enemy is not null))
            {
                // U-05: Shift + right-click on an enemy appends the attack (an attack-move waypoint on it) instead of replacing the queue
                if (queue && QueuedAttack.CellFor(enemy!.Value, _source.Current.Units, _source.Current.Buildings) is { } targetCell)
                    _source.OrderQueued(unit, targetCell, true);
                else _source.Order(CommandKind.Attack, unit, default, enemy!.Value);
                mark = OrderMarkKind.Attack;
            }
            else if (own is { Target.Kind: ActorKind.Vehicle } mine && M3Orders.CanBoard(_source.Rules, unit.Kind, mine.TypeIndex))
            {
                _source.Order(CommandKind.Enter, unit, default, mine.Target);   // M3: board an own transport
            }
            else if (!armed && _source.TryGetTypeIndex(unit, out int harvester)
                && HarvestOrders.Classify(_source.Rules, unit.Kind, harvester, overlay, building, ownBuilding) is var harvest and not HarvestClick.None)
            {
                // M11-10a: a harvester on a resource field works it (even after the player moved it away), on an own refinery it delivers
                if (harvest == HarvestClick.Return) _source.Order(CommandKind.Return, unit, default, new ActorRef(ActorKind.Building, buildingId));   // M13-32: dock at THAT refinery
                else _source.Order(CommandKind.Harvest, unit, cell);
                mark ??= OrderMarkKind.Move;
            }
            else if (wreckHere && _source.TryGetTypeIndex(unit, out int salvager) && SalvageOrders.CanSalvage(_source.Rules, unit.Kind, salvager))
            {
                _source.Order(CommandKind.Harvest, unit, cell);   // M6-09: the order carries the unit kind, as SalvageMission expects
            }
            else if (!armed && unit.Kind == ActorKind.Vehicle && _source.TryGetTypeIndex(unit, out int carrier)
                && LandingOrders.ShouldUnload(_source.Rules, _source.Map, unit.Kind, carrier, _source.Sim.PassengersIn(unit.Id), cell))
            {
                if (!_source.Sim.CanUnloadAt(unit.Id, cell)) Refused?.Invoke(UiText.UnloadNoApproach);   // S67 #49: the sim would drop it silently
                else _source.Order(CommandKind.Unload, unit, cell);   // M7-14: a landing craft or Skyhook with passengers puts them ashore at the cell
            }
            else if (_source.Map.Contains(cell))
            {
                if (queue) _source.OrderQueued(unit, cell, armed);
                else _source.Order(armed ? CommandKind.AttackMove : CommandKind.Move, unit, cell);
                mark ??= armed ? OrderMarkKind.Attack : OrderMarkKind.Move;
            }
        }

        if (mark is { } kind) Feedback?.Add(enemy is not null ? world : Camera.CentreOf(cell), kind);
    }

    /// <summary>
    /// A43-QOL-16: the end of a right-button drag. The selected units spread evenly along the line between the two screen points, each with
    /// an ordinary per-unit Move (or attack-move when <paramref name="attackMove"/>, or a queued waypoint when <paramref name="queue"/>), so the
    /// sim sees nothing new. Returns false (and orders nothing) when fewer than two units are selected or the drag is shorter than
    /// <see cref="LineFormation.MinLineCells"/> cells; the caller then keeps the plain right-click it already gave.
    /// </summary>
    public bool LineMove(Point from, Point to, Camera camera, bool queue = false, bool attackMove = false)
    {
        if (_selection.Count < 2) return false;
        CellCoord a = ClampToMap(Camera.CellAt(camera.WorldFromScreen(from)));
        CellCoord b = ClampToMap(Camera.CellAt(camera.WorldFromScreen(to)));
        if (!LineFormation.IsLine(a, b)) return false;

        var units = new List<(UnitKey Unit, LeptonCoord At)>();
        foreach (UnitKey unit in _selection.Units.ToList())
            if (_source.TryGetPosition(unit, out LeptonCoord at)) units.Add((unit, at));
        if (units.Count < 2) return false;

        foreach ((UnitKey unit, CellCoord cell) in LineFormation.Assign(units, a, b))
        {
            if (queue) _source.OrderQueued(unit, cell, attackMove);
            else _source.Order(attackMove ? CommandKind.AttackMove : CommandKind.Move, unit, cell);
        }

        OrderMarkKind mark = attackMove ? OrderMarkKind.Attack : OrderMarkKind.Move;
        Feedback?.Add(Camera.CentreOf(a), mark);
        Feedback?.Add(Camera.CentreOf(b), mark);
        return true;
    }

    private CellCoord ClampToMap(CellCoord c) =>
        new(Math.Clamp(c.X, 0, _source.Map.Width - 1), Math.Clamp(c.Y, 0, _source.Map.Height - 1));

    /// <summary>
    /// S18 GAMEUI-05: a right-click on the minimap. Honours an armed attack-move (the selection attack-moves there and the arming ends)
    /// or an armed deploy cell, otherwise moves; the ring appears on the map cell.
    /// </summary>
    public void MinimapOrder(CellCoord cell, bool queue = false)
    {
        bool armed = AttackMoveArmed;
        bool deployArmed = DeployArmed;
        AttackMoveArmed = false;
        DeployArmed = false;
        if (_selection.Count == 0 || !_source.Map.Contains(cell)) return;
        if (deployArmed)
        {
            DeployAt(cell);
            return;
        }

        foreach (UnitKey unit in _selection.Units.ToList())
        {
            if (queue) _source.OrderQueued(unit, cell, armed);
            else _source.Order(armed ? CommandKind.AttackMove : CommandKind.Move, unit, cell);
        }

        Feedback?.Add(Camera.CentreOf(cell), armed ? OrderMarkKind.Attack : OrderMarkKind.Move);
    }

    private BuildingView? ViewOf(EntityId id)
    {
        foreach (BuildingView view in _source.Current.Buildings)
            if (view.Id == id) return view;
        return null;
    }

    // M4-09: D on a selected own building that holds soldiers = Unload.
    private bool TryUnloadSelectedBuilding()
    {
        if (SelectedBuilding.IsNone) return false;
        if (!GarrisonOrders.CanUnload(ViewOf(SelectedBuilding), _source.Local)) return false;
        _source.Host.Issue(GarrisonOrders.Unload(_source.Local, SelectedBuilding));
        return true;
    }

    // D: units that deploy or unload where they stand do it now; one that digs at a chosen cell arms the next right-click.
    private void Deploy()
    {
        if (DeployArmed)
        {
            DeployArmed = false;
            return;
        }

        foreach (UnitKey unit in _selection.Units.ToList())
        {
            if (!_source.TryGetTypeIndex(unit, out int type)) continue;
            switch (M3Orders.DeployModeOf(_source.Rules, unit.Kind, type))
            {
                case DeployMode.InPlace:
                    if (_source.TryGetPosition(unit, out LeptonCoord at))
                    {
                        string? why = DeployRefusalKey(_source.Sim.DeployRefusalOf(unit.Id));   // S67 #48: say why instead of dropping the order silently
                        if (why is not null) Refused?.Invoke(why);
                        else _source.Order(CommandKind.Deploy, unit, at.ToCell());
                    }
                    break;
                case DeployMode.AtCell:
                    DeployArmed = true;
                    break;
            }
        }
    }

    private static string? DeployRefusalKey(DeployRefusal r) => r switch
    {
        DeployRefusal.NeedsBeach => UiText.DeployNeedsBeach,
        DeployRefusal.NoShore => UiText.DeployNoShore,
        DeployRefusal.NoRoom => UiText.DeployNoRoom,
        DeployRefusal.StoreFull => UiText.DeployStoreFull,
        _ => null,
    };

    private void DeployAt(CellCoord cell)
    {
        if (!_source.Map.Contains(cell)) return;
        foreach (UnitKey unit in _selection.Units.ToList())
        {
            if (_source.TryGetTypeIndex(unit, out int type) && M3Orders.DeployModeOf(_source.Rules, unit.Kind, type) == DeployMode.AtCell)
            {
                _source.Order(CommandKind.Deploy, unit, cell);
            }
        }
    }

    private void IssueToSelection(CommandKind kind)
    {
        foreach (UnitKey unit in _selection.Units.ToList()) _source.Order(kind, unit);
    }
}
