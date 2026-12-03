// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;

namespace Rts.Game.Controls;

/// <summary>
/// The one table of in-game controls (M11-03, D-172 (6)). Every rebindable action is listed in <see cref="Infos"/> with its default key;
/// game code reads keys by <see cref="GameAction"/> through <see cref="BoundInput"/> and <see cref="Active"/>, and a test scans the input
/// code so that no literal <c>Keys.X</c> (other than the few fixed keys) and no unlisted action can creep in. The Controls page and the
/// F1 overlay draw <see cref="Rows"/>.
/// </summary>
public static class GameKeys
{
    /// <summary>Group name: camera and view.</summary>
    public const string Camera = "Camera";

    /// <summary>Group name: selecting units.</summary>
    public const string Selection = "Selection";

    /// <summary>Group name: giving orders.</summary>
    public const string Orders = "Orders";

    /// <summary>Group name: building, pause, debug and everything else.</summary>
    public const string System = "Build & System";

    /// <summary>The group names in display order.</summary>
    public static readonly IReadOnlyList<string> Groups = new[] { Camera, Selection, Orders, System };

    /// <summary>The order actions <c>GameScreen</c> forwards to <see cref="OrderController.KeyPressed"/>.</summary>
    public static readonly GameAction[] OrderActions =
        { GameAction.AttackMove, GameAction.Stop, GameAction.Guard, GameAction.Scatter, GameAction.Deploy,
          GameAction.StanceAggressive, GameAction.StanceDefensive, GameAction.StanceHoldFire };

    /// <summary>
    /// Keys the input code may name literally because they cannot be rebound: Esc (leave / pause menu), F1 (help), Backspace and Enter
    /// (text editing in the chat box), Shift, Ctrl and Alt (modifiers). "Length" is an array length, not a key.
    /// </summary>
    public static readonly IReadOnlySet<string> FixedKeyNames = new HashSet<string>
    {
        "Escape", "F1", "Back", "Enter", "LeftShift", "RightShift", "LeftControl", "RightControl", "LeftAlt", "RightAlt", "Length",
    };

    /// <summary>Every rebindable action with its default key, in <see cref="GameAction"/> order.</summary>
    public static readonly IReadOnlyList<ActionInfo> Infos = new ActionInfo[]
    {
        new(GameAction.ScrollLeft, "scroll_left", Camera, "Scroll the view left", Keys.Left),
        new(GameAction.ScrollRight, "scroll_right", Camera, "Scroll the view right", Keys.Right),
        new(GameAction.ScrollUp, "scroll_up", Camera, "Scroll the view up", Keys.Up),
        new(GameAction.ScrollDown, "scroll_down", Camera, "Scroll the view down", Keys.Down),
        new(GameAction.CentreBase, "centre_base", Camera, "Centre the view on your base (again: the next base; Shift: the previous one)", Keys.Home),
        new(GameAction.Bookmark1, "bookmark_1", Camera, "Camera bookmark 1 (Ctrl + key stores it)", Keys.F6),
        new(GameAction.Bookmark2, "bookmark_2", Camera, "Camera bookmark 2 (Ctrl + key stores it)", Keys.F7),
        new(GameAction.Bookmark3, "bookmark_3", Camera, "Camera bookmark 3 (Ctrl + key stores it)", Keys.F8),
        new(GameAction.Bookmark4, "bookmark_4", Camera, "Camera bookmark 4 (Ctrl + key stores it)", Keys.F12),
        new(GameAction.AttackMove, "attack_move", Orders, "Attack-move: press, then right-click the ground", Keys.A),
        new(GameAction.Stop, "stop", Orders, "Stop", Keys.S),
        new(GameAction.Guard, "guard", Orders, "Guard here", Keys.G),
        new(GameAction.Scatter, "scatter", Orders, "Scatter", Keys.X),
        new(GameAction.Deploy, "deploy", Orders, "Deploy / unload", Keys.D),
        new(GameAction.Pack, "pack", Orders, "Pack or unpack a rig", Keys.K),
        new(GameAction.TabStructures, "tab_structures", System, "Sidebar tab: structures", Keys.Q),
        new(GameAction.TabDefences, "tab_defences", System, "Sidebar tab: defences", Keys.W),
        new(GameAction.TabInfantry, "tab_infantry", System, "Sidebar tab: infantry", Keys.E),
        new(GameAction.TabVehicles, "tab_vehicles", System, "Sidebar tab: vehicles", Keys.R),
        new(GameAction.TabUpgrades, "tab_upgrades", System, "Sidebar tab: upgrades", Keys.T),
        new(GameAction.TabAircraft, "tab_aircraft", System, "Sidebar tab: aircraft (when you have any)", Keys.Y),
        new(GameAction.Pause, "pause", System, "Pause", Keys.Space, KeyContext.Both),
        new(GameAction.Talk, "talk", System, "Talk to an AI commander (when one is in the game)", Keys.Enter),
        new(GameAction.DebugFog, "debug_fog", System, "Sandbox / spectator: fog viewer, full vision", Keys.F2, KeyContext.Both),
        new(GameAction.DebugOccupancy, "debug_occupancy", System, "Sandbox: occupancy overlay", Keys.F3),
        new(GameAction.DebugPaths, "debug_paths", System, "Sandbox: paths overlay", Keys.F4),
        new(GameAction.DebugRanges, "debug_ranges", System, "Sandbox: weapon range overlay", Keys.F10),
        new(GameAction.DebugStep, "debug_step", System, "Sandbox: step the simulation once", Keys.OemPeriod),
        new(GameAction.DebugSpectator, "debug_spectator", System, "Sandbox: start an AI-vs-AI spectator game", Keys.P),
        new(GameAction.SpecView, "spec_view", System, "Spectator: next view", Keys.V, KeyContext.Spectator),
        new(GameAction.SpecSpeed1, "spec_speed_1", System, "Spectator: speed 1x", Keys.D1, KeyContext.Spectator),
        new(GameAction.SpecSpeed2, "spec_speed_2", System, "Spectator: speed 2x", Keys.D2, KeyContext.Spectator),
        new(GameAction.SpecSpeed4, "spec_speed_4", System, "Spectator: speed 4x", Keys.D3, KeyContext.Spectator),
        new(GameAction.SpecSpeed8, "spec_speed_8", System, "Spectator: speed 8x", Keys.D4, KeyContext.Spectator),
        new(GameAction.SpecDetail, "spec_detail", System, "Spectator: detail panel", Keys.Tab, KeyContext.Spectator),
        new(GameAction.ObjJump, "obj_jump", System, "Mission: jump to the objective", Keys.J),
        new(GameAction.ObjCycle, "obj_cycle", System, "Mission: next objective", Keys.Tab),
        new(GameAction.ObjList, "obj_list", System, "Mission: objective list", Keys.O),
        new(GameAction.SelectAll, "select_all", Selection, "Select all combat units (not harvesters or builders)", Keys.C),
        new(GameAction.Group1, "group_1", Selection, "Control group 1 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D1),
        new(GameAction.Group2, "group_2", Selection, "Control group 2 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D2),
        new(GameAction.Group3, "group_3", Selection, "Control group 3 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D3),
        new(GameAction.Group4, "group_4", Selection, "Control group 4 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D4),
        new(GameAction.Group5, "group_5", Selection, "Control group 5 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D5),
        new(GameAction.Group6, "group_6", Selection, "Control group 6 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D6),
        new(GameAction.Group7, "group_7", Selection, "Control group 7 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D7),
        new(GameAction.Group8, "group_8", Selection, "Control group 8 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D8),
        new(GameAction.Group9, "group_9", Selection, "Control group 9 (Ctrl + key sets, Shift + key adds, for units or buildings, twice centres)", Keys.D9),
        new(GameAction.LastAlert, "last_alert", Camera, "Jump to the last alert (again: the one before)", Keys.End),
        new(GameAction.DecorToggle, "decor_toggle", System, "Show or hide the map decor (decals, boulders, rubble)", Keys.H, KeyContext.Both),
        new(GameAction.QuickSave, "quick_save", System, "Quicksave (skirmish and missions)", Keys.F5),
        new(GameAction.QuickLoad, "quick_load", System, "Quickload (asks first)", Keys.F9),
        new(GameAction.GameSpeedUp, "game_speed_up", System, "Faster game speed (skirmish, single player)", Keys.OemPlus),
        new(GameAction.GameSpeedDown, "game_speed_down", System, "Slower game speed (skirmish, single player)", Keys.OemMinus),
        new(GameAction.IdleHarvester, "idle_harvester", Selection, "Jump to the next idle harvester", Keys.I),
        new(GameAction.IdleFactory, "idle_factory", Selection, "Jump to the next idle factory", Keys.B),
        new(GameAction.CameoSlot1, "cameo_slot_1", System, "Sidebar cameo row 1, column 1 (Shift: queue five)", Keys.NumPad7),
        new(GameAction.CameoSlot2, "cameo_slot_2", System, "Sidebar cameo row 1, column 2 (Shift: queue five)", Keys.NumPad8),
        new(GameAction.CameoSlot3, "cameo_slot_3", System, "Sidebar cameo row 1, column 3 (Shift: queue five)", Keys.NumPad9),
        new(GameAction.CameoSlot4, "cameo_slot_4", System, "Sidebar cameo row 2, column 1 (Shift: queue five)", Keys.NumPad4),
        new(GameAction.CameoSlot5, "cameo_slot_5", System, "Sidebar cameo row 2, column 2 (Shift: queue five)", Keys.NumPad5),
        new(GameAction.CameoSlot6, "cameo_slot_6", System, "Sidebar cameo row 2, column 3 (Shift: queue five)", Keys.NumPad6),
        new(GameAction.CameoSlot7, "cameo_slot_7", System, "Sidebar cameo row 3, column 1 (Shift: queue five)", Keys.NumPad1),
        new(GameAction.CameoSlot8, "cameo_slot_8", System, "Sidebar cameo row 3, column 2 (Shift: queue five)", Keys.NumPad2),
        new(GameAction.CameoSlot9, "cameo_slot_9", System, "Sidebar cameo row 3, column 3 (Shift: queue five)", Keys.NumPad3),
        new(GameAction.CameoSlot10, "cameo_slot_10", System, "Sidebar cameo row 4, column 1 (Shift: queue five)", Keys.NumPad0),
        new(GameAction.CameoSlot11, "cameo_slot_11", System, "Sidebar cameo row 4, column 2 (Shift: queue five)", Keys.Decimal),
        new(GameAction.CameoSlot12, "cameo_slot_12", System, "Sidebar cameo row 4, column 3 (Shift: queue five)", Keys.Add),
        new(GameAction.RangeRings, "range_rings", System, "Show or hide weapon range rings of the selection", Keys.L),
        new(GameAction.StanceAggressive, "stance_aggressive", Orders, "Stance: aggressive (chase what is in sight)", Keys.M),
        new(GameAction.StanceDefensive, "stance_defensive", Orders, "Stance: defensive (fire in range, chase a few cells, walk back)", Keys.N),
        new(GameAction.StanceHoldFire, "stance_hold_fire", Orders, "Stance: hold fire (fire only at what you order)", Keys.U),
        new(GameAction.SelectTypeMapWide, "select_type_map", Selection, "Select every unit of the selected type, map-wide (Shift: add)", Keys.Z),
        new(GameAction.SelectVehicles, "select_vehicles", Selection, "Select all combat vehicles, map-wide (Shift: add)", Keys.F),
        new(GameAction.SelectInfantry, "select_infantry", Selection, "Select all combat infantry, map-wide (Shift: add)", Keys.PageDown),
        new(GameAction.CentreOnSelection, "centre_on_selection", Camera, "Centre the view on the selection", Keys.OemComma),
        new(GameAction.CycleProductionBuilding, "cycle_production", Selection, "Jump to the next production building (selects and centres it)", Keys.PageUp),
        new(GameAction.AutoTypeGroups, "auto_type_groups", Selection, "Control groups select every unit of their types (toggle)", Keys.Insert),
        new(GameAction.ZoomIn, "zoom_in", Camera, "Zoom in (about the middle of the view)", Keys.OemPipe),
        new(GameAction.ZoomOut, "zoom_out", Camera, "Zoom out (about the middle of the view)", Keys.OemOpenBrackets),
        new(GameAction.CycleSubtype, "cycle_subtype", Selection, "Cycle the unit types of a mixed selection (Shift: the other way; Deploy, Pack and stances then act on one type)", Keys.OemTilde),
        new(GameAction.Screenshot, "screenshot", System, "Save a screenshot (PNG in RTS_2027/screenshots in your application-data folder)", Keys.PrintScreen, KeyContext.Both),
        new(GameAction.ToggleFullscreen, "toggle_fullscreen", System, "Switch between full screen and a window", Keys.Enter, KeyContext.Both, DefaultAlt: true),
        new(GameAction.PlaceLast, "place_last", System, "Place the last structure again (Shift + drag lays a row)", Keys.OemCloseBrackets),
        new(GameAction.RepairAll, "repair_all", System, "Repair every damaged building", Keys.OemSemicolon),
        new(GameAction.SellMarked, "sell_marked", System, "Sell the marked buildings (Shift + click marks; press twice)", Keys.Delete),
        new(GameAction.HideHud, "hide_hud", System, "Hide or show the HUD (panels, cards, sidebar, minimap; for screenshots)", Keys.F11),
        new(GameAction.CameoArchive, "cameo_archive", System, "While a sidebar cameo is hovered: open its Archive entry", Keys.OemQuotes),
        new(GameAction.TechTree, "tech_tree", System, "Open or close the tech-tree viewer", Keys.OemQuestion, KeyContext.Both),
        new(GameAction.JumpEdgeLeft, "jump_edge_left", Camera, "Jump the view to the left edge of the map", Keys.Left, DefaultAlt: true),
        new(GameAction.JumpEdgeRight, "jump_edge_right", Camera, "Jump the view to the right edge of the map", Keys.Right, DefaultAlt: true),
        new(GameAction.JumpEdgeUp, "jump_edge_up", Camera, "Jump the view to the top edge of the map", Keys.Up, DefaultAlt: true),
        new(GameAction.JumpEdgeDown, "jump_edge_down", Camera, "Jump the view to the bottom edge of the map", Keys.Down, DefaultAlt: true),
        new(GameAction.SlowHold, "slow_hold", System, "Hold for slow motion (half speed; single-player skirmish)", Keys.OemPeriod, DefaultAlt: true),
        new(GameAction.CameraBack, "camera_back", Camera, "Go back to the view before the last jump (again: the one before)", Keys.Home, DefaultAlt: true),
        new(GameAction.CameraFollow, "camera_follow", Camera, "Camera follows the selected units until you scroll (toggle)", Keys.F, DefaultAlt: true),
        new(GameAction.MuteSound, "mute_sound", System, "Switch all sound off or on", Keys.M, KeyContext.Both, DefaultAlt: true),
        new(GameAction.SellMode, "sell_mode", System, "Sell mode on or off (click a building to sell it)", Keys.S, DefaultAlt: true),
        new(GameAction.RepairMode, "repair_mode", System, "Repair mode on or off (click a building to repair it)", Keys.R, DefaultAlt: true),
        new(GameAction.VolumeUp, "volume_up", System, "Master volume up by 10", Keys.PageUp, KeyContext.Both, DefaultAlt: true),
        new(GameAction.VolumeDown, "volume_down", System, "Master volume down by 10", Keys.PageDown, KeyContext.Both, DefaultAlt: true),
        new(GameAction.ZoomReset, "zoom_reset", Camera, "Back to the start zoom (Settings > Play options > Start zoom)", Keys.Z, DefaultAlt: true),
        new(GameAction.SelectNextUnit, "select_next_unit", Selection, "Select your next unit and centre the view on it (Shift: the previous one)", Keys.N, DefaultAlt: true),
        new(GameAction.SelectArmyOnScreen, "select_army_screen", Selection, "Select all combat units in view (Shift: add)", Keys.C, DefaultAlt: true),
        new(GameAction.HealthBarsHold, "health_bars_hold", System, "Hold to show every health bar", Keys.H, DefaultAlt: true),
        new(GameAction.EdgeScrollToggle, "edge_scroll_toggle", Camera, "Edge scrolling off or on for this match", Keys.E, DefaultAlt: true),
        new(GameAction.AlertHistory, "alert_history", System, "Show or hide the list of recent alerts", Keys.A, DefaultAlt: true),
        new(GameAction.TabNext, "tab_next", System, "Sidebar: next tab", Keys.OemCloseBrackets, DefaultAlt: true),
        new(GameAction.TabPrevious, "tab_previous", System, "Sidebar: previous tab", Keys.OemOpenBrackets, DefaultAlt: true),
        new(GameAction.OrderLinesToggle, "order_lines_toggle", System, "Show or hide the order lines (selected units to their targets)", Keys.O, DefaultAlt: true),
    };

    /// <summary>The Controls page lines, grouped in <see cref="Groups"/> order: rebindable actions and fixed inputs shown for reference.</summary>
    public static readonly IReadOnlyList<ControlRow> Rows = BuildRows();

    private static KeyBindings? _active;

    /// <summary>The bindings in force. <c>GameServices.Settings</c> keeps this in step with the saved settings.</summary>
    public static KeyBindings Active
    {
        get => _active ?? KeyBindings.Default;
        set => _active = value;
    }

    /// <summary>The info row of one action.</summary>
    public static ActionInfo InfoOf(GameAction action) => Infos[(int)action];

    /// <summary>The rows of one group, in table order.</summary>
    public static IEnumerable<ControlRow> InGroup(string group) => Rows.Where(r => r.Group == group);

    /// <summary>
    /// True when the sandbox debug keys (F2 fog viewer, F3/F4/F10 overlays, '.' step, P) may act: only in the sandbox and spectator games,
    /// never in a skirmish or a campaign mission (K2).
    /// </summary>
    /// <param name="skirmishOrMission">True for a skirmish, a mission or a loaded save of either.</param>
    public static bool DebugKeysAllowed(bool skirmishOrMission) => !skirmishOrMission;

    private static List<ControlRow> BuildRows()
    {
        ControlRow A(GameAction a) => new(InfoOf(a).Group, InfoOf(a).Description, a);
        ControlRow F(string group, string label, string description) => new(group, description, null, label);
        return new List<ControlRow>
        {
            A(GameAction.ScrollLeft), A(GameAction.ScrollRight), A(GameAction.ScrollUp), A(GameAction.ScrollDown),
            F(Camera, "Mouse at screen edge", "Scroll the view (Controls page: Edge scroll)"),
            F(Camera, "Shift (held)", "Scroll twice as fast"),
            F(Camera, "Middle-drag", "Drag the view"),
            F(Camera, "Mouse wheel", "Zoom"),
            F(Camera, "Minimap click or drag", "Move the view"),
            A(GameAction.CentreBase), A(GameAction.CameraBack), A(GameAction.CameraFollow), A(GameAction.JumpEdgeLeft), A(GameAction.JumpEdgeRight), A(GameAction.JumpEdgeUp), A(GameAction.JumpEdgeDown), A(GameAction.LastAlert), A(GameAction.CentreOnSelection), A(GameAction.ZoomIn), A(GameAction.ZoomOut), A(GameAction.ZoomReset), A(GameAction.EdgeScrollToggle), A(GameAction.Bookmark1), A(GameAction.Bookmark2), A(GameAction.Bookmark3), A(GameAction.Bookmark4),
            F(Selection, "Left click", "Select a unit or structure"),
            F(Selection, "Left drag", "Select units in a box"),
            F(Selection, "Shift + click or drag", "Add to the selection (Shift + click on a selected unit removes it)"),
            F(Selection, "Double-click or Ctrl + click", "Select every unit of that type on screen"),
            A(GameAction.SelectAll), A(GameAction.IdleHarvester), A(GameAction.IdleFactory),
            A(GameAction.SelectTypeMapWide), A(GameAction.SelectVehicles), A(GameAction.SelectInfantry),
            A(GameAction.CycleProductionBuilding), A(GameAction.SelectNextUnit), A(GameAction.SelectArmyOnScreen), A(GameAction.CycleSubtype), A(GameAction.AutoTypeGroups),
            F(Selection, "Alt + double-click or Alt + Ctrl + click", "Select every unit of that type on the whole map"),
            F(Selection, "Alt + drag", "Box select the other way round: everything, or (when Play options > Box select favours fighters is off) fighters only"),
            F(Selection, "Left drag (fighters in the box)", "Harvesters and builders stay out of the selection (Play options > Box select favours fighters)"),
            F(Selection, "Ctrl + click a selected unit's cameo", "Keep only the selected units of that type"),
            A(GameAction.Group1), A(GameAction.Group2), A(GameAction.Group3), A(GameAction.Group4), A(GameAction.Group5),
            A(GameAction.Group6), A(GameAction.Group7), A(GameAction.Group8), A(GameAction.Group9),
            F(Orders, "Right click", "Move, attack, enter, salvage; set a factory's rally point"),
            F(Orders, "Left click (attack-move armed)", "Attack-move to the cell"),
            F(Orders, "Shift + right click", "Queue a waypoint, or on an enemy an attack: the selection walks the queue in order (up to 8); any plain order clears it"),
            F(Orders, "Ctrl + right click", "Attack ground: fire at the cell (a Decon Truck cleans it, a Foam Layer foams it)"),
            A(GameAction.AttackMove), A(GameAction.Stop), A(GameAction.Guard), A(GameAction.Scatter), A(GameAction.Deploy), A(GameAction.Pack),
            A(GameAction.StanceAggressive), A(GameAction.StanceDefensive), A(GameAction.StanceHoldFire),
            A(GameAction.TabStructures), A(GameAction.TabDefences), A(GameAction.TabInfantry), A(GameAction.TabVehicles),
            A(GameAction.TabUpgrades), A(GameAction.TabAircraft),
            A(GameAction.CameoSlot1), A(GameAction.CameoSlot2), A(GameAction.CameoSlot3), A(GameAction.CameoSlot4), A(GameAction.CameoSlot5), A(GameAction.CameoSlot6), A(GameAction.CameoSlot7), A(GameAction.CameoSlot8), A(GameAction.CameoSlot9), A(GameAction.CameoSlot10), A(GameAction.CameoSlot11), A(GameAction.CameoSlot12),
            A(GameAction.RangeRings),
            A(GameAction.PlaceLast), A(GameAction.RepairAll), A(GameAction.SellMarked), A(GameAction.SellMode), A(GameAction.RepairMode),
            F(Orders, "Middle click a sidebar cameo", "Cancel every queued item of that type (refunds as for a right click)"),
            F(Orders, "Alt + click (map or minimap)", "Ping: a marker for you and, in a LAN game, your team"),
            F(Orders, "Right drag", "Spread the selection along the line you draw (one Move each)"),
            F(System, "Esc", "Leave a mode, then open the pause menu"),
            A(GameAction.Pause), A(GameAction.QuickSave), A(GameAction.QuickLoad), A(GameAction.GameSpeedUp), A(GameAction.GameSpeedDown), A(GameAction.SlowHold),
            F(System, "F1 or ?", "This list (F1 opens the console in the sandbox)"),
            A(GameAction.Talk),
            A(GameAction.DebugFog), A(GameAction.DebugOccupancy), A(GameAction.DebugPaths), A(GameAction.DebugRanges),
            A(GameAction.DebugStep), A(GameAction.DebugSpectator),
            A(GameAction.SpecView), A(GameAction.SpecSpeed1), A(GameAction.SpecSpeed2), A(GameAction.SpecSpeed4), A(GameAction.SpecSpeed8),
            A(GameAction.SpecDetail),
            A(GameAction.ObjJump), A(GameAction.ObjCycle), A(GameAction.ObjList), A(GameAction.DecorToggle), A(GameAction.HideHud), A(GameAction.Screenshot), A(GameAction.ToggleFullscreen), A(GameAction.MuteSound), A(GameAction.VolumeUp), A(GameAction.VolumeDown), A(GameAction.CameoArchive),
            A(GameAction.TechTree), A(GameAction.HealthBarsHold), A(GameAction.AlertHistory), A(GameAction.TabNext), A(GameAction.TabPrevious), A(GameAction.OrderLinesToggle),
        };
    }
}
