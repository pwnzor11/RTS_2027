// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Archive;
using Rts.Game.Controls;
using Rts.Game.Host;
using Rts.Game.Input;
using Rts.Game.Lan;
using Rts.Game.Menu;
using Rts.Game.Render;
using Rts.Game.Saves;
using Rts.Game.Sandbox;
using Rts.Game.Sprites;
using Rts.Game.Stats;
using Rts.Game.Ui;
using Rts.Game.Ui.Alerts;
using Rts.Game.Ui.Llm;
using Rts.Game.Ui.Sidebar;
using Rts.Game.Ui.Spectator;
using Rts.Game.Ui.Superweapon;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.Game.Screens;

/// <summary>
/// The battle view (formerly the whole of RtsGame): camera, selection, orders, overlays, HUD and the F1 debug console
/// over the real simulation (or the --demo source when there is no sim). Controls: arrows or middle-drag to pan, wheel
/// to zoom, left-click to select or drag a box, right-click to move, attack or (after A) attack-move, S stop, G guard,
/// X scatter, F2 fog viewer, F3 occupancy, F4 paths, F10 ranges, Space pause, '.' step, Esc opens the pause menu.
/// F1 opens the debug console (sandbox only); while it is open, typing goes to it and Esc closes it instead.
/// A skirmish (<see cref="CreateSkirmish"/>) adds the right-hand sidebar and minimap (Q W E R pick the tabs, Esc first leaves
/// placement, sell and repair mode), a factory selected with the left click takes a rally point with the right click, and the
/// game-over screen says Victory or Defeat. The skirmish has no debug console.
/// The simulation is stepped only by its <see cref="SimHost"/>, driven here from the game time of each Update.
/// </summary>
public sealed class GameScreen : IScreen, IFocusPausable
{
    private readonly GameServices _s;
    private readonly ISnapshotSource _source;
    private readonly SimSnapshotSource? _sim; // null with --demo
    private readonly Func<GameScreen> _restart;
    private readonly bool _skirmishMode;
    private SidebarPanel? _sidebar;
    private CameoProvider? _cameos;
    private Rts.Game.Ui.Card.PortraitProvider? _portraits;
    private Rts.Game.Ui.Card.SelectionCard? _card;   // M11-04: the bottom-centre selection card
    private EntityId _selectedBuilding = EntityId.None;
    private bool _selectedBuildingProduces;
    private int _selectedBuildingType = -1;
    private BuildingUpgradeOffer? _upgrade;   // M3-18: Hatch to Bore Head button for the selected building
    private readonly RectRegion _upgradeRegion = new(Rectangle.Empty);
    private PackOffer? _pack;                 // M6-09: Pack / Unpack button for the selected rig
    private EntityId _packSubject = EntityId.None;
    private readonly RectRegion _packRegion = new(Rectangle.Empty);
    private bool _diveShown;                  // M7-14: Dive/Surface button for a selected own submarine
    private bool _diveSubmerged;
    private bool _diveMines;                  // S44 M-01: the same button lays a mine for a selected minelayer
    private int _diveMineStock;
    private readonly RectRegion _diveRegion = new(Rectangle.Empty);
    private bool _beaconShown;                // S44 M-15: "Drop beacon" button for a selected landing craft, Skyhook, Pioneer or Combat Diver
    private bool _beaconArmed;                // ... clicked: the next map click is the target cell
    private UnitKey _beaconActor;
    private readonly RectRegion _beaconRegion = new(Rectangle.Empty);
    private readonly RectRegion _idleHarvesterRegion = new(Rectangle.Empty);   // M13-15: idle harvester / idle factory buttons
    private readonly RectRegion _idleFactoryRegion = new(Rectangle.Empty);
    private readonly RectRegion _idleArmyRegion = new(Rectangle.Empty);   // S66 U-13: idle combat units (Settings > More play options)
    private readonly List<ViewActor> _idleArmy = new();
    private EntityId _lastIdleArmy;
    private UnpackPlacement? _unpack;         // M6-09: the unpack footprint follows the cursor
    private readonly Selection _selection = new();
    private readonly OrderController? _orders; // null with --demo
    private readonly OrderFeedback _feedback = new();   // O1: order rings
    private readonly PingBoard _pings = new();           // A43-QOL-09: map pings
    private readonly BuildingBulk _bulk = new();         // A43-QOL-15: repair-all bookkeeping
    private readonly List<EntityId> _marked = new();     // A43-QOL-15: Shift + click marks buildings for the sell key
    private List<PausedOrder> _pausedOrders = new();     // A43-QOL-08: the orders waiting while paused
    private Point? _rightStart;                          // A43-QOL-16: where a right-button press began
    private bool _rightStartArmed;                       // ... and whether it was an armed attack-move
    private readonly OverlayToggles _overlays = new();
    private readonly Camera _camera = new();
    private readonly DebugConsole? _console; // null with --demo
    private readonly CommanderChatPanel _chat = new(); // M5-07: commander chat (Enter to talk)
    private readonly List<RenderUnit> _renderUnits = new();
    private readonly RectRegion _hudRegion = new(Rectangle.Empty);
    private Point _mouse;
    private Point? _dragStart;
    private bool _dragging;
    private bool _gameOverShown;
    private Func<IScreen?>? _gameOverOverride;   // M8-08: campaign missions show a debrief on a win
    private MissionOverlay? _mission;   // campaign mission mode (D-061), null otherwise
    private MissionGame? _missionGame;  // S18 MIS-01/05: a mission ends on the script outcome or the human's defeat
    private readonly SuperweaponController _superweapon = new();   // M3-18: Sunrise Device button, targeting and flash
    private readonly RectRegion _swRegion = new(Rectangle.Empty);
    private ArchiveTracker? _archive;   // M3-18: unlock progress, skirmish and missions only
    private int _archiveTick = -1;
    private readonly bool _spectatorMode;   // M4-08: AI-vs-AI, no orders, stats strip
    private readonly SpectatorController? _spec;
    private readonly SpectatorPanel? _specPanel;
    private readonly RectRegion _specRegion = new(Rectangle.Empty);
    private UnitView? _inspectUnit;
    private BuildingView? _inspectBuilding;
    private readonly LanSession? _lan;          // M9-07: a LAN match; null for every single-player game
    private readonly LanOverlay? _lanOverlay;   // M9-08: waiting, pause, desync, host-left panels and the chat
    private bool _lanHandoff;                   // M9-10: this screen is being replaced after a resync; the session lives on

    private GameScreen(GameServices services, SimSnapshotSource? sim, SkirmishSettings? skirmish, Func<GameScreen> restart,
        bool skirmishMode = false, bool spectator = false, LanSession? lan = null)
    {
        _s = services;
        _sim = sim;
        _lan = lan;
        if (lan is not null) _lanOverlay = new LanOverlay();
        Skirmish = skirmish;
        _restart = restart;
        _skirmishMode = skirmishMode && sim is not null;
        if (sim is null)
        {
            _source = new DemoSnapshotSource();
        }
        else
        {
            _source = sim;
            GarrisonOverlay.Rules = sim.Rules;   // M4-09: pips show free room
            _spectatorMode = spectator;
            if (_spectatorMode)
            {
                _spec = new SpectatorController(sim.Host);   // marks the host Spectator: no order can reach the sim
                _specPanel = new SpectatorPanel(_spec);
                if (skirmish is not null) _specPanel.Commanders = SpectatorSetup.CommandersOf(skirmish);   // M5-09: "LLM" tag
            }
            else
            {
                _orders = new OrderController(sim, _selection) { Feedback = _feedback };
                _orders.Refused += key => { _toast.Show(UiText.Get(key), _nowMs); MenuSounds.Play(_s.Audio, MenuSounds.Deny); };   // S67 #48/#49
                if (!_skirmishMode) _console = new DebugConsole(sim, _selection, _camera); // AllowDebug is off in a skirmish
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>Only a single-player game the player is playing (skirmish vs AI, or a campaign mission) and has not paused with P. A LAN match never pauses on focus loss (M9).</remarks>
    public IScreen? CreateFocusPause() =>
        _lan is null && _sim is { Paused: false } && !_spectatorMode && (_skirmishMode || _mission is not null)
            ? new PauseScreen(_s, _restart, SaveTarget(), MakeTechTree)
            : null;

    /// <summary>U-12: the tech-tree viewer for the local player's faction (statuses read live from the sim; a mission's tech gating shows as locked), or null with no sim.</summary>
    private IScreen? MakeTechTree()
    {
        if (_sim is null) return null;
        SimSnapshotSource src = _sim;
        byte me = Me;
        var model = Rts.Game.TechTree.TechTreeModel.Build(src.Rules, src.Sim.HudFor(me).Faction);
        var owned = new HashSet<int>();
        return new TechTreeScreen(_s, model, () =>
        {
            owned.Clear();
            foreach (BuildingView b in src.Current.Buildings) if (b.Player == me && !b.Ghost && b.Health > 0) owned.Add(b.TypeIndex);
            return model.StatusFor(src.Sim.HudFor(me), owned, me, src.Sim.UnlockFilter);
        });
    }

    /// <summary>The skirmish choices this game was started with, or null for the plain sandbox and demo.</summary>
    public SkirmishSettings? Skirmish { get; }

    /// <summary>
    /// Asked once per Update: when it returns true the game-over screen is pushed (once). A skirmish sets it to
    /// <c>() =&gt; sim.GameOver</c>; the sandbox and demo never end.
    /// </summary>
    public Func<bool> IsGameOver { get; set; } = static () => false;

    /// <summary>The sandbox simulation source, or null for the demo.</summary>
    public SimSnapshotSource? Sim => _sim;

    // The player this screen plays: 0 in single player, the save's local player for a loaded game, the peer's own player in LAN (M9).
    private byte Me => _sim?.Local ?? SimSnapshotSource.LocalPlayer;

    /// <summary>V-01: the first selected unit that is the local player's (its type tells the unit voice which bark to say), or null. Read-only; for the audio layer.</summary>
    public UnitView? BarkLeadUnit()
    {
        if (_spectatorMode || _selection.Count == 0) return null;
        UnitKey key = _selection.Units[0];
        foreach (RenderUnit r in _renderUnits)
        {
            if (r.View.Player == Me && UnitKey.Of(r.View) == key) return r.View;
        }

        return null;
    }

    /// <summary>Creates a sandbox game screen. <paramref name="skirmish"/> supplies the seed (null = the default sandbox seed).</summary>
    public static GameScreen CreateSandbox(GameServices services, bool empty, SkirmishSettings? skirmish)
    {
        ulong seed = skirmish?.MapSeed ?? SimSnapshotSource.DefaultSeed;
        var sim = new SimSnapshotSource(services.RulesDir, empty, seed);
        return new GameScreen(services, sim, skirmish, () => CreateSandbox(services, empty, skirmish));
    }

    /// <summary>
    /// Creates the real skirmish (D-062): the map and AI from <see cref="SkirmishGame"/>, local player 0 with the chosen colour,
    /// the sidebar and minimap, and the game-over check wired to <c>Simulation.GameOver</c>.
    /// </summary>
    public static GameScreen CreateSkirmish(GameServices services, SkirmishSettings settings)
    {
        // M4-INT2: the full v2 settings (2 to 4 slots, teams, per-slot AI and faction); no Human slot starts a spectator game.
        if (settings.IsSpectator) return CreateSpectator(services, settings);
        SimSnapshotSource sim = BuildSkirmishSource(services.RulesDir, settings, appSettings: services.Settings);
        var screen = new GameScreen(services, sim, settings, () => CreateSkirmish(services, settings), skirmishMode: true);
        screen.IsGameOver = () => sim.Sim.GameOver;
        return screen;
    }

    /// <summary>
    /// Creates an AI-vs-AI spectator game (M4-08): two AIs on <see cref="SpectatorSetup.Create"/>'s skirmish, full map vision, the stats
    /// strip, speed and view keys, and no orders. The setup screen for it is M4-11; until then F9 in the sandbox starts it.
    /// </summary>
    /// <param name="services">Shared services.</param>
    /// <param name="seed">Map and sim seed (0 = the curated map).</param>
    /// <param name="aiTier">AI tier 1..5 for both sides.</param>
    public static GameScreen CreateSpectator(GameServices services, ulong seed, int aiTier = SpectatorSetup.DefaultAiTier)
    {
        SkirmishGame game = SpectatorSetup.Create(services.RulesDir, seed, aiTier);
        var sim = new SimSnapshotSource(game, services.RulesDir);
        var screen = new GameScreen(services, sim, null, () => CreateSpectator(services, seed, aiTier), skirmishMode: false, spectator: true);
        sim.Host.SetViewer(-1);
        screen.IsGameOver = () => sim.Sim.GameOver;
        return screen;
    }

    /// <summary>
    /// The simulation source a skirmish screen runs on, built from the full v2 settings (M4-INT2): a Human slot gives the normal skirmish,
    /// none gives the all-AI spectator game. <see cref="CreateSkirmish"/> and <see cref="CreateSpectator(GameServices, SkirmishSettings)"/> both
    /// use it, and the headless tests call it, so they start the same game the screen does.
    /// </summary>
    /// <param name="rulesDir">The data/rules directory.</param>
    /// <param name="settings">The setup choices.</param>
    /// <param name="replayPath">Where the replay is recorded (tests); null = the default skirmish replay path.</param>
    /// <param name="appSettings">M5: the app settings, for the LLM commanders of slots with Commander set; null = no commanders (tests).</param>
    public static SimSnapshotSource BuildSkirmishSource(string rulesDir, SkirmishSettings settings, string? replayPath = null,
        Settings? appSettings = null)
    {
        SkirmishGame game = settings.IsSpectator ? SpectatorSetup.Create(rulesDir, settings, appSettings)
            : SkirmishGame.Create(rulesDir, settings, appSettings);
        var sim = new SimSnapshotSource(game, rulesDir, replayPath);
        if (!settings.IsSpectator) sim.SaveTemplate = game.SaveTemplate(settings);
        return sim;
    }

    /// <summary>
    /// Creates the AI-only game the setup screen's Spectate starts (M4-INT2): every open slot of <paramref name="settings"/> is an AI
    /// (2 to 4 of them, with their teams, factions and tiers), full map vision, the spectator panel and no orders.
    /// </summary>
    /// <param name="services">Shared services.</param>
    /// <param name="settings">Settings with no Human slot.</param>
    public static GameScreen CreateSpectator(GameServices services, SkirmishSettings settings)
    {
        SimSnapshotSource sim = BuildSkirmishSource(services.RulesDir, settings, appSettings: services.Settings);
        var screen = new GameScreen(services, sim, settings, () => CreateSpectator(services, settings), skirmishMode: false, spectator: true);
        sim.Host.SetViewer(-1);
        screen.IsGameOver = () => sim.Sim.GameOver;
        return screen;
    }

    /// <summary>
    /// M9-07: the screen of a LAN match. The same skirmish screen (or, for a LAN spectator, the spectator screen with full map vision), driven
    /// by the session's lockstep every frame instead of <see cref="SimHost.Advance"/>: no single-player pause, no game speed, no save, load or
    /// autosave, focus loss never pauses, menus open over the running match, and the LAN overlay shows waiting, pause, desync, host-left and
    /// chat. The game ends as a skirmish does. After a resync the screen rebuilds itself around the session's new source.
    /// </summary>
    public static GameScreen CreateLan(GameServices services, LanSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        SimSnapshotSource sim = session.Source;
        var screen = new GameScreen(services, sim, session.Settings,
            () => throw new InvalidOperationException("A LAN match cannot be restarted."),
            skirmishMode: !session.IsSpectator, spectator: session.IsSpectator, lan: session);
        if (session.IsSpectator) sim.Host.SetViewer(-1);
        screen.IsGameOver = () => sim.Sim.GameOver;
        if (session.IsMission)
        {
            // C-04-03: a co-op campaign mission is the solo mission screen over the session's script host: objectives panel, radio and
            // messages, camera hints (every peer's script runs inside its own Step). It ends on the script outcome, and a win is recorded
            // in this machine's co-op file. A resync replaced the script host: the screen is rebuilt around the session's current one.
            screen._mission = new MissionOverlay(session.MissionScript!, Rts.Game.Ui.Objectives.ObjectiveGuidance.BriefingOf(session.Mission!));
            screen.IsGameOver = () => session.IsOver;
            screen._gameOverOverride = Rts.Game.Lan.CoopFlow.WinHook(services, session);
        }
        screen._startCueDone = session.Tick > 0;   // a rebuilt screen (resync) has had its start
        return screen;
    }

    /// <summary>
    /// Creates a campaign mission (D-061): skirmish-style sidebar and fog over the mission's sim, objectives panel and message ticker,
    /// game over when the script (or a destroyed base) decides the match.
    /// </summary>
    public static GameScreen CreateMission(GameServices services, string missionId)
    {
        MissionGame game = MissionGame.Create(services.RulesDir, missionId);
        var sim = new SimSnapshotSource(game);
        var screen = new GameScreen(services, sim, null, () => CreateMission(services, missionId), skirmishMode: true);
        screen._mission = new MissionOverlay(game.Host, Rts.Game.Ui.Objectives.ObjectiveGuidance.BriefingOf(game));
        screen.EndOnMission(game);
        return screen;
    }

    /// <summary>
    /// Creates a campaign mission screen (M8-08) around a game that <see cref="Rts.Game.Campaign.CampaignService.Start"/> set up. When the game ends,
    /// <paramref name="gameOver"/> may return the screen to show instead of the normal game-over menu (null = the normal menu).
    /// </summary>
    public static GameScreen CreateCampaignMission(GameServices services, MissionGame game, Func<GameScreen> restart, Func<IScreen?> gameOver)
    {
        var sim = new SimSnapshotSource(game);
        var screen = new GameScreen(services, sim, null, restart, skirmishMode: true);
        screen._mission = new MissionOverlay(game.Host, Rts.Game.Ui.Objectives.ObjectiveGuidance.BriefingOf(game));
        screen.EndOnMission(game);
        screen._gameOverOverride = gameOver;
        return screen;
    }

    /// <summary>
    /// Creates the game screen around a game restored from a save (M3-20): the same screen a new skirmish or mission gets, over the loaded
    /// simulation, with the AI re-attached and (mission) the script host restored. Restart starts the same skirmish or mission afresh.
    /// </summary>
    public static GameScreen CreateFromSave(GameServices services, LoadedGame loaded, string? sourcePath = null)
    {
        // M5-10: brings back the save's LLM commanders. M9: a "continue against AI" save from a LAN match keeps the peer's own player.
        var sim = new SimSnapshotSource(loaded, services.Settings) { Local = loaded.Header.LocalPlayer };
        if (loaded.Header.Mode == SaveMode.Mission)
        {
            MissionGame game = MissionGame.FromSave(loaded);
            string id = loaded.Header.MissionId;
            // PT-88: a loaded drill keeps its medal end screen, best time and fixed tier (Restart starts it again as a drill).
            var campaign = game.Def.Drill is not null ? DrillFlow.Resume(services, game)
                : loaded.Header.Coop ? Rts.Game.Lan.CoopFlow.Resume(services, game) : CampaignFlow.Resume(services, game);   // S18 MIS-02: a campaign mission keeps its campaign wiring; C-04-04: a co-op linked save records in the co-op file
            var mission = new GameScreen(services, sim, null, campaign?.Restart ?? (() => CreateMission(services, id)), skirmishMode: true);
            mission._mission = new MissionOverlay(game.Host, Rts.Game.Ui.Objectives.ObjectiveGuidance.BriefingOf(game));
            mission.EndOnMission(game);
            mission._gameOverOverride = campaign?.GameOver;
            mission._lastAutosaveTick = loaded.Header.Tick;   // D-205
            mission._groups.Restore(loaded.Header.ControlGroups);
            mission._sampler.Restore(loaded.Timeline);   // U-09
            mission._startCueDone = true;
            mission.TrackLoadedAutosave(sourcePath);   // PT-92
            if (!loaded.Header.Coop && CampaignFlow.IsUntakenSave(services, game)) mission.ShowNotice(CampaignFlow.UntakenNotice);   // PT-5
            return mission;
        }

        SkirmishSettings settings = loaded.Header.Skirmish ?? SkirmishSettings.Default;
        // M9 (Q-M9-j): a save continued from a LAN match keeps its several Human slots so the players keep their numbers; a restart is a
        // normal skirmish where the other humans are AIs
        SkirmishSettings restart = settings.Slots.Count(sl => sl.Kind == SlotKind.Human) > 1
            ? LanSession.SinglePlayerSettings(settings, loaded.Header.LocalPlayer) : settings;
        var screen = new GameScreen(services, sim, settings, () => CreateSkirmish(services, restart), skirmishMode: true);
        screen.IsGameOver = () => sim.Sim.GameOver;
        screen._lastAutosaveTick = loaded.Header.Tick;   // D-205: a loaded game waits a full interval for its first autosave
        screen._groups.Restore(loaded.Header.ControlGroups);   // D-205
        screen._sampler.Restore(loaded.Timeline);   // U-09: the graphs keep their earlier samples
        screen._startCueDone = true;
        screen.TrackLoadedAutosave(sourcePath);   // PT-92
        return screen;
    }

    // S18 MIS-01 / MIS-05: a scripted mission ends when the script decides or the human is defeated (MissionGame.IsOver), not on the sim's
    // elimination rule, which can end it early (enemy out of buildings) or never (a third team survives Mission.Lose).
    private void EndOnMission(MissionGame game)
    {
        _missionGame = game;
        IsGameOver = () => game.IsOver;
        if (_sim is not null) _sim.Host.Veto = game.Permits;   // PT-90: a mission may keep a building (sell = false)
    }

    // PT-92: a finished game leaves no autosave for Continue to reopen from 0:00. Only the autosave files this game wrote or was loaded from
    // are removed; manual saves and other games' autosaves are kept.
    private readonly List<string> _autosaveFiles = new();

    private void TrackLoadedAutosave(string? sourcePath)
    {
        if (sourcePath is not null && IsAutosaveFile(sourcePath)) _autosaveFiles.Add(sourcePath);
    }

    private static bool IsAutosaveFile(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        for (int n = 1; n <= Autosave.SlotCount; n++) if (name == Autosave.SlotName(n)) return true;
        return false;
    }

    private void RemoveFinishedAutosaves()
    {
        if (_lan is not null || _spectatorMode) return;
        foreach (string path in _autosaveFiles)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { AppLog.Line("autosave not removed (" + path + "): " + e.Message); }
        }
        _autosaveFiles.Clear();
    }

    // PT-5: a notice that waits for the first frame of this screen (the toast needs the game clock).
    private string? _pendingNotice;
    private const int NoticeMs = 6000;

    // PT-90: a mission may keep a building from being sold (sell = false on its [[actors]] entry).
    private const string SellRefusedText = "This building cannot be sold in this mission.";

    /// <summary>PT-5: shows a one-line notice on this game screen from its first frame.</summary>
    public void ShowNotice(string text) => _pendingNotice = text;

    /// <summary>Creates the --demo screen: fabricated orbiting units, no simulation.</summary>
    public static GameScreen CreateDemo(GameServices services) =>
        new(services, null, null, () => CreateDemo(services));

#if DEBUG
    /// <summary>S66-DEVCHAT (Debug builds only): true in a LAN match, where the note window must not pause the game.</summary>
    public bool IsLanMatch => _lan is not null;

    /// <summary>
    /// S66-DEVCHAT (Debug builds only): what is being played, the view, the selection and the cursor cell, for a developer note. Read only: it
    /// looks at the snapshot and the camera and never touches the simulation. Values that are not known are left null; it never throws.
    /// </summary>
    public Rts.Game.DevNotes.DevNoteContext DescribeForDevNote()
    {
        var none = Array.Empty<Rts.Game.DevNotes.DevNoteUnit>();
        try
        {
            Rts.Game.DevNotes.DevNoteScene scene = DevNoteScene();
            Rectangle view = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
            Vector2 centre = _camera.WorldFromScreen(new Point(view.X + view.Width / 2, view.Y + view.Height / 2)) / Camera.CellPx;
            var camera = new Rts.Game.DevNotes.DevNoteCamera(Math.Round(centre.X, 1), Math.Round(centre.Y, 1), _camera.Zoom);
            CellCoord cursor = Camera.CellAt(_camera.WorldFromScreen(_mouse));
            return new Rts.Game.DevNotes.DevNoteContext(nameof(GameScreen), scene, camera, DevNoteSelection(), new Rts.Game.DevNotes.DevNoteCell(cursor.X, cursor.Y));
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IndexOutOfRangeException or NullReferenceException or KeyNotFoundException)
        {
            return new Rts.Game.DevNotes.DevNoteContext(nameof(GameScreen), null, null, none, null);
        }
    }

    private Rts.Game.DevNotes.DevNoteScene DevNoteScene()
    {
        if (_sim is null) return new Rts.Game.DevNotes.DevNoteScene("demo");
        string kind = _mission is not null ? "mission" : _skirmishMode ? "skirmish" : "sandbox";
        Rts.Data.MapGenParams? gen = Skirmish?.Map.Generated;
        ulong? mapSeed = gen?.Seed ?? (Skirmish is null && kind == "sandbox" ? SimSnapshotSource.DefaultSeed : null);
        ulong? simSeed = _missionGame is { } mg ? mg.Def.Seed : Skirmish?.SimSeed;
        int? aiTier = Skirmish?.Slots.FirstOrDefault(sl => sl.Kind == SlotKind.Ai)?.AiTier;
        string? faction = null;
        try { faction = _sim.Sim.HudFor(Me).Faction.ToString(); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IndexOutOfRangeException) { /* a spectator or odd slot: unknown */ }
        return new Rts.Game.DevNotes.DevNoteScene(kind, _missionGame?.Def.Id, _sim.Map.Name, gen?.Biome.ToString(), mapSeed, simSeed, gen?.Layout, aiTier, faction, _sim.Tick);
    }

    // The selected units (up to 20) with their rules id and cell, then the selected building when there is one and room is left.
    private IReadOnlyList<Rts.Game.DevNotes.DevNoteUnit> DevNoteSelection()
    {
        var list = new List<Rts.Game.DevNotes.DevNoteUnit>();
        if (_sim is null) return list;
        SimRules rules = _sim.Rules;
        SimSnapshot snap = _sim.Current;
        foreach (UnitKey key in _selection.Units)
        {
            if (list.Count >= Rts.Game.DevNotes.DevNoteContext.Max) break;
            foreach (UnitView u in snap.Units)
            {
                if (u.Id != key.Id || UnitKey.Of(u) != key) continue;
                bool vehicle = u.Kind == UnitKind.Vehicle;
                int count = vehicle ? rules.Vehicles.Count : rules.Infantry.Count;
                string type = (uint)u.TypeIndex < (uint)count ? (vehicle ? rules.Vehicles[u.TypeIndex].Id : rules.Infantry[u.TypeIndex].Id) : "unknown";
                CellCoord cell = u.Position.ToCell();
                list.Add(new Rts.Game.DevNotes.DevNoteUnit(type, u.Id.ToString(), cell.X, cell.Y));
                break;
            }
        }

        if (list.Count < Rts.Game.DevNotes.DevNoteContext.Max && !_selectedBuilding.IsNone)
        {
            foreach (BuildingView b in snap.Buildings)
            {
                if (b.Id != _selectedBuilding) continue;
                string type = (uint)b.TypeIndex < (uint)rules.Buildings.Count ? rules.Buildings[b.TypeIndex].Id : "unknown";
                list.Add(new Rts.Game.DevNotes.DevNoteUnit(type, b.Id.ToString(), b.Cell.X, b.Cell.Y));
                break;
            }
        }

        return list;
    }
#endif

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => true;

    /// <inheritdoc />
    public void Enter()
    {
        if (_lan is not null) _lan.SourceReplaced += OnLanSourceReplaced;   // M9-10
        if (_lan is not null) _lan.PingReceived += OnPingReceived;           // A43-QOL-09
        _camera.SetZoomPercent(_s.Settings.StartZoomPercent);   // S47 cnc#42: Settings > Play options > Start zoom
        _s.Scene.Reset();   // S18 GAMEREND-01: the shared renderer must not remember the previous game's buildings
        if (_spectatorMode && _sim is not null)
        {
            PlayerColours.Assign(Skirmish is { } spec && (spec.IsSpectator || _lan is not null) ? ColoursOf(spec) : new[] { 0, 1 });
            Vector2 mapCentre = new(_source.Current.MapWidth * Camera.CellPx / 2f, _source.Current.MapHeight * Camera.CellPx / 2f);
            Vector2 half = new Vector2(_s.Viewport.Width, _s.Viewport.Height) / _camera.Zoom / 2f;
            _camera.PanScreen((mapCentre - half - _camera.WorldFromScreen(Point.Zero)) * _camera.Zoom);
            return;
        }

        if (_sim is not null && _orders is not null && !_skirmishMode) _card = new Rts.Game.Ui.Card.SelectionCard(_sim, _selection, null, PlayerColours.Base(Me));
        if (!_skirmishMode || _sim is null) return;
        if (SpeedAllowed) _sim.Host.SpeedPercent = GameSpeed.Effective(_s.Settings.GameSpeedPercent, Networked);   // M13-15
        string spritesRoot = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_s.RulesDir)) ?? ".", "sprites");
        _cameos = new CameoProvider(_s.Graphics, spritesRoot);
        int colour = Skirmish?.PlayerColour ?? 0;
        // D-068: the local player draws in the chosen colour; the AI takes the next palette entry that differs.
        PlayerColours.Assign(Skirmish is { } sk && sk.PlayerCount >= 2 ? ColoursOf(sk) : new[] { colour, colour == 1 ? 0 : 1 });
        _sidebar = new SidebarPanel(_sim, Me, _selection, _cameos, PlayerColours.Base(Me));
        _sidebar.Refused += () => Rts.Game.Menu.MenuSounds.Play(_s.Audio, Rts.Game.Menu.MenuSounds.Deny);   // GAMEUI-07
        _sidebar.SellPermitted = b => _missionGame?.Host.SellAllowed(b) ?? true;   // S67 #90
        _sidebar.SellRefused += () => _toast.Show(SellRefusedText, _nowMs);         // S67 #90
        _sidebar.Orders = _orders;                                         // S18 GAMEUI-05
        _sidebar.MinimapPinged += PingAt;                                  // A43-QOL-09
        _sidebar.RepairToggled += b => _bulk.NoteRepair(b.Id, b.Health);   // A43-QOL-15
        _sidebar.HiddenCursor = SoftwareCursor.MakeHidden(_s.Graphics);   // M11-10e
        _sidebar.Blurbs = LoadCameoBlurbs();                               // M11-10g
        _card = new Rts.Game.Ui.Card.SelectionCard(_sim, _selection, _cameos, PlayerColours.Base(Me));
        _portraits = new Rts.Game.Ui.Card.PortraitProvider(_s.Graphics, Rts.Game.Ui.Card.PortraitFiles.RootFor(_s.RulesDir));   // M10-16
        _card.Portraits = _portraits;
        var skins = new Rts.Game.Ui.Skin.UiSkinLoader(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_s.RulesDir)) ?? ".", "ui", "skins"), _s.Graphics);
        var skinKit = new Rts.Game.Ui.Skin.SkinKit(skins, _sim.Sim.Setup.FactionOf(Me), _s.Settings.UseFactionSkin);   // S24
        _sidebar.Skin = skinKit;
        _card.Skin = skinKit;
        CentreCameraOnOwnBase();
        _archive = new ArchiveTracker(ArchiveProgress.Load());
    }

    // The colour each sim player draws in: the slots that are not Closed, in player order (Human first).
    private static int[] ColoursOf(SkirmishSettings settings) => settings.PlayerSlots.Select(i => settings.Slots[i].Colour).ToArray();

    /// <inheritdoc />
    public void Exit()
    {
        if (_lan is not null) _lan.SourceReplaced -= OnLanSourceReplaced;
        if (_lan is not null) _lan.PingReceived -= OnPingReceived;
        PlayerColours.ResetAssignment();
        _sidebar?.Dispose();
        _cameos?.Dispose();
        _portraits?.Dispose();
        if (_lan is not null)
        {
            if (!_lanHandoff) _lan.Dispose();   // M9: Bye, the replay, the transport; not when a resync only rebuilds this screen
        }
        else
        {
            _sim?.SaveReplay();
        }
        _sim?.Commanders?.Dispose();   // M5-05: cancels any LLM call still in flight
    }

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _nowMs = (long)t.TotalGameTime.TotalMilliseconds;   // M11-10c: clock for the double-tap rules
        if (_pendingNotice is { } notice) { _pendingNotice = null; _toast.Show(notice, _nowMs, NoticeMs); }   // PT-5: shown from the first frame
        if (_lan is not null && !ReferenceEquals(_s.Screens.Top, this))
        {
            // M9: a menu is open over the match (LanCover); the match keeps running for everyone, but this screen takes no input
            PumpLan();
            if (TakeCoopRetry()) return;   // C-04-04
            UnitInterpolator.Build(_source.Current, _source.Previous, _source.Alpha, _renderUnits);
            return;
        }
        _mouse = input.MousePosition;
        _updatedSinceDraw = true;
        if (_sim is not null) _income.Observe(_sim.Sim);   // S18 UXG-10: feeds the INCOME/M column of the final table
        UpdateHudRegions();
        if (_lan is not null && HandleLanOverlay(input)) return;   // M9-08: overlay buttons first; true when this screen is leaving
        UpdateCard(input);   // M11-04: before anything else reads the click
        PlayerHud? localHud = _skirmishMode && _sim is not null ? _sim.Sim.HudFor(Me) : null;
        _superweapon.Update(localHud, _sim?.Sim.Tick ?? 0);
        UpdateSuperweaponRegion();
        UpdateUpgradeOffer(localHud);
        if (_upgrade is { Enabled: true } offer && input.LeftPressed && _upgradeRegion.HitTest(input.MousePosition))
        {
            _sim!.Host.Issue(offer.Command(Me, _selectedBuilding));
            input.ConsumeLeft();
        }
        UpdatePackOffer();
        if (_pack is { } packOffer && input.LeftPressed && _packRegion.HitTest(input.MousePosition))
        {
            ActivatePack(packOffer);
            input.ConsumeLeft();
        }
        UpdateDiveButton();
        if (_diveShown && input.LeftPressed && _diveRegion.HitTest(input.MousePosition))
        {
            IssueDive();
            input.ConsumeLeft();
        }
        UpdateBeaconButton();
        if (_beaconShown && input.LeftPressed && _beaconRegion.HitTest(input.MousePosition))
        {
            _beaconArmed = !_beaconArmed;
            input.ConsumeLeft();
        }
        if (_superweapon.Buttons.Count > 0 && input.LeftPressed) ClickSuperweaponButton(input);
        if (input.LeftPressed && _idleHarvesterRegion.HitTest(input.MousePosition)) { JumpToIdleHarvester(); input.ConsumeLeft(); }   // M13-15
        else if (input.LeftPressed && _idleFactoryRegion.HitTest(input.MousePosition)) { JumpToIdleFactory(); input.ConsumeLeft(); }
        else if (input.LeftPressed && _idleArmyRegion.HitTest(input.MousePosition)) { JumpToIdleArmy(); input.ConsumeLeft(); }   // S66 U-13
        if (_specPanel is not null && _spec is not null && input.LeftPressed)
        {
            int row = _specPanel.RowAt(input.MousePosition, _s.UiScale);
            if (row >= 0) _spec.Pick(row);
        }

        if (_dragStart is null)
        {
            input.ConsumeMouseOver(_specRegion);
            input.ConsumeMouseOver(_swRegion);
            input.ConsumeMouseOver(_upgradeRegion);
            input.ConsumeMouseOver(_packRegion);
            input.ConsumeMouseOver(_diveRegion);
            input.ConsumeMouseOver(_beaconRegion);
            input.ConsumeMouseOver(_idleHarvesterRegion);
            input.ConsumeMouseOver(_idleFactoryRegion);
            input.ConsumeMouseOver(_idleArmyRegion);
            input.ConsumeMouseOver(_hudRegion);
            if (_card is not null) input.ConsumeMouseOver(_card);   // M11-04: clicks on the card never reach the map
            if (_mission is not null) input.ConsumeMouseOver(_mission.ObjectivesRegion);
        }

        UpdateHover(input);   // QOL-06
        if (_console is { } console)
        {
            if (input.ConsumePressed(Keys.F1)) console.Toggle();
            else if (console.IsOpen && console.Update(input.Keyboard, input.PreviousKeyboard, input.MousePosition))
            {
                input.Consume(Keys.Escape); // Esc closed the console; it must not also open the pause menu
            }

            if (console.IsOpen)
            {
                foreach (char ch in input.ConsumeText()) console.OnTextInput(ch);
            }
        }

        bool chatTyping = _lan is not null && _lanOverlay is not null
            ? _lanOverlay.UpdateChat(input, _lan)   // M9-08: LAN chat (Enter, Tab All/Team)
            : _chat.Update(input, _sim?.Commanders, _sim?.Sim.Tick ?? 0, _s.Settings.LlmChatOn, _console is { IsOpen: true });
        if (chatTyping) input.ConsumeKeyboard();
        bool typing = _console is { IsOpen: true };
        if (typing) input.ConsumeKeyboard();

        if (!typing && !chatTyping && (_console is null && input.ConsumePressed(Keys.F1) || input.Text.Contains('?')))
        {
            input.ConsumeText();
            _s.Screens.Push(_lan is null ? new ControlsScreen(_s) : new LanCover(new ControlsScreen(_s)));   // M11-03: F1 (or ?) lists the controls; F1 is the console in the sandbox, ? works everywhere
            return;
        }

        if (_sidebar is { Mode: not SidebarMode.None } && input.ConsumePressed(Keys.Escape)) _sidebar.CancelMode();
        if (_superweapon.IsArmed && input.ConsumePressed(Keys.Escape)) _superweapon.Cancel();   // Esc leaves targeting first
        if (_unpack is not null && input.ConsumePressed(Keys.Escape)) _unpack = null;            // M6-09: ... and unpack placement
        if (_beaconArmed && input.ConsumePressed(Keys.Escape)) _beaconArmed = false;             // S44 M-15: ... and beacon targeting

        if (_orders is not null && _orders.AnyArmed && input.ConsumePressed(Keys.Escape)) _orders.CancelArmed();   // F6: Esc leaves an armed order first

        if (input.ConsumePressed(Keys.Escape))
        {
            // M9: the LAN menu opens over the running match (no pause, save or restart there)
            _s.Screens.Push(_lan is null ? new PauseScreen(_s, _restart, SaveTarget(), MakeTechTree) : new LanCover(new LanMenuScreen(_s)));
            return;
        }

        if (_sidebar is not null) _sidebar.Hidden = _s.Settings.HideSidebar;   // S66 U-13
        _sidebar?.Update(input, _camera, _s.Viewport.Width, _s.Viewport.Height, _s.UiFactor);
        HandlePackKeyAndPlacement(input);   // M6-09: K, and the unpack footprint on the map
        HandleBeaconTarget(input);          // S44 M-15: the map click after "Drop beacon"
        HandleBulkKeys(input, typing || chatTyping);   // A43-QOL-15: repair all, sell marked
        UpdatePausedOrders();   // A43-QOL-08

        bool debugKeys = _lan is null && GameKeys.DebugKeysAllowed(_skirmishMode);   // M9: never a local step in a LAN match
        if (_sim is not null)
        {
            if (_lan is not null && input.ConsumePressed(GameAction.Pause)) _lan.TogglePause();   // M9: a LAN pause request (Q-M9-h)
            if (_spec is not null)
            {
                if (_lan is not null) ConsumeSpectatorSpeedKeys(input);   // M9: speed is fixed at 1x in LAN
                _spec.Handle(input);   // V, F2, 1-4, Space, Tab
            }
            else
            {
                if (_lan is null && input.ConsumePressed(GameAction.Pause)) _sim.Paused = !_sim.Paused;
                HandleSpeedKeys(input, typing || chatTyping);   // M13-15
                if (debugKeys && input.ConsumePressed(GameAction.DebugFog)) _sim.CycleViewer();
                if (debugKeys && _console is not { IsOpen: true } && input.ConsumePressed(GameAction.DebugSpectator)) StartSpectatorFromSandbox();
            }

            if (debugKeys && input.ConsumePressed(GameAction.DebugStep)) _sim.StepOnce();
        }

        if (debugKeys)
        {
            if (input.ConsumePressed(GameAction.DebugOccupancy)) _overlays.Occupancy = !_overlays.Occupancy;
            if (input.ConsumePressed(GameAction.DebugPaths)) _overlays.Paths = !_overlays.Paths;
            if (input.ConsumePressed(GameAction.DebugRanges)) _overlays.Ranges = !_overlays.Ranges;
        }

        if (_skirmishMode && !_spectatorMode && !(typing || chatTyping) && input.ConsumePressed(GameAction.RangeRings))   // M13-15: in play, off by default
        {
            _overlays.Ranges = !_overlays.Ranges;
            _toast.Show(UiText.Format(UiText.RangeRingsToast, "state", _overlays.Ranges ? "on" : "off"), _nowMs);
        }

        if (input.ConsumePressed(GameAction.DecorToggle)) Rts.Game.Render.DecorSettings.Enabled = !Rts.Game.Render.DecorSettings.Enabled;   // M12-03
        if (!(typing || chatTyping) && input.ConsumePressed(GameAction.HideHud)) _hudHidden = !_hudHidden;   // QOL-18
        if (!(typing || chatTyping) && _sidebar?.HoveredArchiveId is { } archiveId && input.ConsumePressed(GameAction.CameoArchive))
            _s.Screens.Push(new ArchiveScreen(_s, archiveId));   // QOL-19
        if (!(typing || chatTyping) && input.ConsumePressed(GameAction.TechTree) && MakeTechTree() is { } techTree) _s.Screens.Push(techTree);   // U-12
        HandleSaveKeys(input, typing || chatTyping);   // D-205: F5 quicksave, F9 quickload
        TickAutosave();                                // D-205
        TickStartCue();                                // D-205
        ApplyDoubleClickSpeed();   // S56
        if (_sidebar is not null) _sidebar.ShowReadyMarks = _s.Settings.ReadyMarkers;
        if (_sidebar is not null) _sidebar.ShowStalledMarks = _s.Settings.StalledMarkers;   // S57 modern P7
        if (_sidebar is not null) _sidebar.TooltipDelayMs = _s.Settings.SidebarTipDelayMs;   // S57 QOL-06 (follow-up)
        if (_sidebar is not null) _sidebar.ShowTimeLeft = _s.Settings.ShowTimeLeft;   // S58: Settings > More play options > Time left on cameos
        if (_sidebar is not null) _sidebar.BigCameos = _s.Settings.BigCameos;   // S59: Settings > More play options > Big sidebar cameos
        Hud.HighContrast = _s.Settings.HighContrastHud;   // S59: Settings > More play options > High-contrast HUD
        if (!(typing || chatTyping) && input.ConsumePressed(GameAction.OrderLinesToggle))   // S58 U-13
        {
            _s.Settings = OrderLineToggle.Flip(_s.Settings);
            _toast.Show(UiText.Format(UiText.OrderLinesToast, "state", _s.Settings.ShowOrderLines ? "on" : "off"), _nowMs);
        }

        if (!(typing || chatTyping) && input.ConsumePressed(GameAction.AlertHistory)) _alertHistoryOpen = !_alertHistoryOpen;   // S58 U-13
        _healthHeld = !(typing || chatTyping) && input.IsDown(GameAction.HealthBarsHold);   // S58 U-13
        HandleCameraKeys(input);
        HandleSelectionKeys(input);   // M11-10c: select-all-army and the control groups
        UpdateIdle(input, typing || chatTyping);   // M13-15: idle buttons, keys and alerts

        if (_orders is not null) _orders.SelectedBuilding = _selectedBuilding;   // M4-09: D unloads a selected garrisoned building
        if (_orders is not null)
        {
            foreach (GameAction action in GameKeys.OrderActions)
            {
                if (input.ConsumePressed(action)) _orders.KeyPressed(action);
            }
        }

        _feedback.Advance((float)t.ElapsedGameTime.TotalSeconds);
        Vector2 keyDirection = Vector2.Zero;
        if (input.IsDown(GameAction.ScrollLeft)) keyDirection.X -= 1f;
        if (input.IsDown(GameAction.ScrollRight)) keyDirection.X += 1f;
        if (input.IsDown(GameAction.ScrollUp)) keyDirection.Y -= 1f;
        if (input.IsDown(GameAction.ScrollDown)) keyDirection.Y += 1f;
        bool busy = _dragStart is not null || input.MiddleDragging || _sidebar is { MinimapDragging: true } || _console is { IsOpen: true } || chatTyping;
        Point client = _s.ClientSize();   // M11-10b: the band is in client pixels, as the mouse is
        Vector2 edge = CameraScroll.EdgeDirection(input.MousePosition, CameraScroll.ClientRect(client.X, client.Y, _s.Viewport.Width, _s.Viewport.Height),
            _edgeSwitch.Allows(_s.Settings.EdgeScroll), _s.WindowActive(), busy, _s.Settings.EdgeScrollBand, sidebar: SidebarInClientPixels(client));   // D-205: a 3 px band over the sidebar; S58: Alt + E switch
        edge = _edgeDwell.Gate(edge, _nowMs, _s.Settings.EdgeScrollDelayMs);   // S58 U-13: Settings > More play options > Edge scroll delay
        bool shift = input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift);
        _camera.PanScreen(CameraScroll.FrameDelta(keyDirection + edge, _s.Settings.ScrollSpeed, shift, (float)t.ElapsedGameTime.TotalSeconds, _s.Settings.ShiftScrollMultiplier));   // S58: Shift scroll speed
        if (_sim is not null && !_spectatorMode)   // S56: camera follow
        {
            bool wasFollowing = _follow.Active;
            Vector2? at = _follow.Update(_selection.Count > 0 ? GroupCentre(_selection.Units) : null, keyDirection + edge != Vector2.Zero || input.MiddleDragging);
            if (at is { } followAt) CentreCameraOn(followAt, jump: false);
            else if (wasFollowing && !_follow.Active) _toast.Show(UiText.Get(UiText.FollowOff), _nowMs);
        }

        if (_glideTarget is { } glide)   // S56 modern C3: any manual scroll ends the glide
        {
            if (keyDirection + edge != Vector2.Zero || input.MiddleDragging) _glideTarget = null;
            else
            {
                _camera.MoveTo(CameraGlide.Step(_camera.Position, glide, (float)t.ElapsedGameTime.TotalSeconds, CameraGlide.RateFor(_s.Settings.GlideSpeedPercent), out bool arrived));
                if (arrived) _glideTarget = null;
            }
        }

        // Middle-drag: the map follows the cursor, so the view moves opposite to the mouse.
        if (input.MiddleDragging) _camera.PanScreen(-input.MouseDelta.ToVector2());

        int wheelDelta = input.WheelDelta;
        if (wheelDelta != 0) _camera.ZoomBy(WheelZoom.Steps(wheelDelta, _s.Settings.ReverseWheelZoom), input.MousePosition);   // S18 GAMEUI-02: zoom about the cursor

        if (_lan is not null)
        {
            PumpLan();   // M9: the lockstep steps the sim when it holds the bundles
            if (TakeCoopRetry()) return;   // C-04-04
        }
        else if (_sim is not null) _sim.Advance(t.ElapsedGameTime.Ticks / 10); // ticks are 100 ns; microseconds = ticks / 10
        else _source.Update();
        if (_sim is not null) _sampler.Observe(_sim.Sim, _income);   // M10-17: a sample every 10 s of game time
        bool scriptCue = false;
        if (_mission is not null && _sim is not null && _mission.Advance(_sim.Sim.Tick, _s.Audio) is { } hint) { CentreCameraOn(Camera.CentreOf(hint)); scriptCue = true; }   // M8-05: camera hint, once
        // ---- M11-05 objective guidance keys: J jump, Tab next objective, O list. (Actions ObjJump / ObjCycle / ObjList in the key table.) ----
        if (_mission is not null && _sim is not null && _console is not { IsOpen: true })
        {
            Vector2 viewCentre = _camera.WorldFromScreen(new Point(MapViewport().Width / 2, MapViewport().Height / 2));
            if (_mission.Guidance.Update(input, (float)t.ElapsedGameTime.TotalSeconds, _sim.Sim.Tick, viewCentre, _s.Settings.CameraCueOnNewObjective, scriptCue) is { } focus)
                CentreCameraOn(focus);
        }
        // ---- end M11-05 ----

        _alerts.Log.LifePercent = _s.Settings.AlertTimePercent;   // S57 cnc#34: Settings > Play options > Alert time on screen
        _alerts.Log.MaxShown = _s.Settings.AlertLines;   // S58 cnc#34: Settings > More play options > Alert lines
        if (_sim is not null && !_spectatorMode) _alerts.Observe(_source.Previous, _source.Current, _sim.Sim.HudFor(Me), Me);   // M11-10d
        if (_sim is not null && !_spectatorMode) _surrenders.Observe(_sim.Sim, Me, _source.Current.Tick, _alerts.Log);   // S74
        if (_sim is not null && !_spectatorMode && _alerts.Jump.Take(_s.Settings.JumpToAttack, _source.Current.Tick) is { } attackAt)   // S58 U-13: Settings > More play options > Jump to attacks
        {
            Vector2 attackWorld = Rts.Game.Ui.Alerts.AlertController.WorldOf(attackAt);
            Viewport attackView = MapViewport();
            if (!Rts.Game.Ui.Alerts.AttackJump.InView(attackWorld, _camera.WorldFromScreen(Point.Zero), _camera.WorldFromScreen(new Point(attackView.Width, attackView.Height)))) CentreCameraOn(attackWorld);
        }
        if (_sim is not null && !_spectatorMode && _s.Settings.BankReminderCredits > 0)   // S57 modern F3: Settings > Play options > Bank reminder
        {
            PlayerHud bank = _sim.Sim.HudFor(Me);
            if (_bankReminder.Update(bank.Cash + bank.Stored, _source.Current.Tick, _s.Settings.BankReminderCredits))
                _toast.Show(UiText.Format(UiText.BankReminderToast, "credits", (bank.Cash + bank.Stored).ToString(System.Globalization.CultureInfo.InvariantCulture)), _nowMs, 4000);
        }

        _camera.Clamp(_source.Current.MapWidth, _source.Current.MapHeight, MapViewport());
        Vector2 view = _camera.WorldFromScreen(new Point(MapViewport().Width / 2, MapViewport().Height / 2));   // M3-INT: positional audio
        Audio.AudioListener.SetFromWorldPixels(view.X, view.Y, Camera.CellPx);
        UnitInterpolator.Build(_source.Current, _source.Previous, _source.Alpha, _renderUnits);
        _superweapon.Fx.Observe(_source.Current.Tick, _source.Current.FxEvents);
        ObserveArchive(localHud);

        _specPanel?.Update(_sim!.Sim);
        if (_spectatorMode)
        {
            PruneInspection();
        }
        else if (_sim is { } live)
        {
            _selection.Prune(key => live.IsOwnedAlive(key, Me));
            _selection.DropCarried(_renderUnits);   // S19 D-205 (NEW-2): a soldier ordered to Enter leaves the selection once inside
            _groups.Prune(key => live.IsOwnedAlive(key, Me));   // groups keep carried members; recall skips them
            _groups.PruneStructures(id => _source.Current.Buildings.Any(b => !b.Ghost && b.Id == id && b.Player == Me));   // U-05
        }
        else
        {
            SimSnapshot shown = _source.Current;
            _selection.Prune(key => shown.Units.Any(unit => UnitKey.Of(unit) == key));
            _groups.Prune(key => shown.Units.Any(unit => UnitKey.Of(unit) == key));
        }

        PruneBuildingSelection();
        HandleSuperweaponTargeting(input);
        HandleMouse(input);

        if (!_gameOverShown && IsGameOver())
        {
            _gameOverShown = true;
            RemoveFinishedAutosaves();   // PT-92: a finished game leaves no autosave for Continue to reopen
            if (_sim is not null) _sampler.Finish(_sim.Sim, _income);   // M10-17: the last point of the graphs
            if (_lan is null) RecordSkirmishResult();   // M10-19 (a LAN match is not a skirmish against the AI)
            if (_gameOverOverride?.Invoke() is { } replacement)
            {
                if (replacement is DebriefScreen debrief) debrief.Timeline = _sampler.Timeline;
                _s.Screens.Push(_lan is not null ? new LanCover(replacement) : replacement);   // C-04-03: the match keeps running under a co-op debrief
                return;
            }
            // S18 UXG-10: income from the tracker, columns placed by measured pixels.
            UiUnit tableScale = _s.UiScale;
            IReadOnlyList<string>? table = _sim is null ? null
                : SpectatorTable.Final(SpectatorTable.Collect(_sim.Sim, _income), line => BitmapFont.Measure(line, tableScale));
            // S67 PT-104: a lost mission says why it was lost, not the skirmish score table
            if (_missionGame is { } lostMission && !lostMission.LocalWon) table = MissionDefeatText.Lines(lostMission.Host.Objectives, lostMission.Host.Messages);
            // S59 U-13: after a skirmish defeat against a tier above the lowest, the table ends with a "try an easier tier" line
            table = EasierTierHint.Lines(table, _skirmishMode && !_spectatorMode && _mission is null && _lan is null && Skirmish is not null && _s.Settings.EasierTierTip   // S60 Q-s59-2: setting, off by default
                && EasierTierHint.Shown(GameOverHeadline() == "Defeat", Skirmish.AiTier));
            if (_lan is not null)
            {
                // M9: as in skirmish, but no Restart; the match below keeps running (LanCover) so the other peers are not held up
                _s.Screens.Push(new LanCover(new GameOverScreen(_s, _restart, GameOverHeadline(), table, _spectatorMode, () => _lan.SaveReplay(),
                    _sampler.Timeline, restartable: false, retry: _lan.CanRetry ? RetryCoop : null)));   // C-04-04: the co-op host may retry after a loss
                return;
            }
            // S66 U-13: a single-player skirmish also offers Play again with the same settings and a new seed.
            Func<IScreen>? again = _skirmishMode && !_spectatorMode && _mission is null && Skirmish is { } current
                ? () => CreateSkirmish(_s, current.WithNewSeed(NewGameSeed())) : null;
            _s.Screens.Push(new GameOverScreen(_s, _restart, GameOverHeadline(), table, _spectatorMode, () => _sim?.SaveReplay(), _sampler.Timeline,
                playAgain: again));
        }
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        SimSnapshot snapshot = _source.Current;
        IReadOnlyList<LeptonCoord> projectiles = _sim is null ? Array.Empty<LeptonCoord>() : _sim.Projectiles;
        var frame = new SceneFrame(snapshot, _renderUnits, projectiles, _sim?.Sim, _sim?.Rules, _overlays, _selection, DragRectangle(), _groups);

        _s.Scene.HealthBarsAlways = HealthBarHold.Always(_s.Settings.HealthBarsAlways, _healthHeld);   // S58 U-13: Alt + H shows every bar while held
        _s.Scene.HealthBarsColourBlind = _s.Settings.ColourBlindHealthBars;   // S66 U-13
        _s.Scene.LargerInfantry = _s.Settings.LargerInfantry;   // D-184
        _s.Scene.WeatherEnabled = _s.Settings.Weather;   // M10-12
        _s.Scene.ShakeEnabled = _s.Settings.ScreenShake;   // M10-14
        _s.Scene.ReduceFlashes = _s.Settings.ReduceFlashes;   // QOL-20
        _s.Scene.RoadPiecesEnabled = _s.Settings.RoadPieces;   // M16-V-04
        _s.Scene.WaterShimmerEnabled = _s.Settings.WaterShimmer;   // M16-V-04
        _s.Scene.CloudShadowsEnabled = _s.Settings.CloudShadows;   // M16-V-04
        _s.Scene.TreadMarksEnabled = _s.Settings.TreadMarks;   // S45 V-04
        _s.Scene.DebrisEnabled = _s.Settings.DebrisChunks;   // S45 V-04
        _s.Scene.FxBudgetEnabled = _s.Settings.EffectBudget;   // S45 V-04
        _s.Scene.GlowEnabled = _s.Settings.AdditiveGlow;   // S45 V-04
        _s.Scene.Draw(sb, _s.Pixel, frame, _camera, _s.Viewport);
        DrawPausedPlan(sb);   // A43-QOL-08
        DrawSelectedBuilding(sb, snapshot);
        if (_s.Settings.ShowAllRallies && _sim is { } rallySim)   // S57 QOL-10 (follow-up): Settings > Play options > Show all rally points
            foreach (RallyLines.Flag f in RallyLines.Flags(snapshot.Buildings, Me, _selectedBuilding, t => rallySim.Rules.Buildings[t].Produces, lane => rallySim.Sim.Production.RallyCell(Me, lane)))
                OrderFeedback.DrawRally(sb, _s.Pixel, _camera, f.From, f.Rally);
        DrawQueuedPaths(sb);   // M13-15: the waypoints of the selected units
        DrawOrderLines(sb);   // QOL-10
        _feedback.Draw(sb, _s.Pixel, _camera);
        DrawPings(sb, snapshot, true);   // A43-QOL-09
        DrawPackProgress(sb, snapshot);
        DrawMines(sb);   // S44 M-01
        DrawUnpackGhost(sb);
        _sidebar?.DrawMapOverlay(sb, _s.Pixel, _camera, snapshot, _s.Scene);
        _mission?.Guidance.DrawWorld(sb, _s.Pixel, _camera, MapViewport().Bounds, _s.UiScale);   // M11-05
        if (!_hudHidden) DrawHud(sb, snapshot);   // QOL-18
        if (!_hudHidden) _card?.Draw(sb, _s.Pixel, _mouse, _orders is { AttackMoveArmed: true });   // M11-04
        if (!_hudHidden) DrawToast(sb);   // D-205
        _chat.Draw(sb, _s.Pixel, _s.UiScale, new Point(8, _s.Viewport.Height - Hud.HeightOf(1, _s.UiScale) - 12), _s.Viewport.Width - 16);
        if (!_hudHidden) _sidebar?.Draw(sb, _s.Pixel, snapshot);   // QOL-18 (S66 U-13: a hidden sidebar draws nothing; its layout is empty)
        if (!_hudHidden && _mission is not null && _sidebar is { Hidden: false }) _mission.Guidance.DrawMinimap(sb, _s.Pixel, _sidebar.Layout.Minimap, snapshot.MapWidth, snapshot.MapHeight);   // M11-05
        if (!_hudHidden && _sidebar is { Hidden: false }) _alerts.DrawMinimapPings(sb, _s.Pixel, _sidebar.Layout.Minimap, snapshot.MapWidth, snapshot.MapHeight, snapshot.Tick);   // M11-10d
        if (!_hudHidden) DrawPings(sb, snapshot, false);   // A43-QOL-09
        if (!_hudHidden)   // QOL-18: the map buttons go with the HUD
        {
            DrawSuperweapon(sb, snapshot.Tick);
            DrawUpgradeButton(sb);
            DrawPackButton(sb);
            DrawDiveButton(sb);
            DrawBeaconButton(sb);
            DrawIdleButtons(sb);
        }
        DrawSpectator(sb);
        _console?.Draw(sb, _s.Pixel, _s.Viewport);
        if (_lan is not null && _lanOverlay is not null)   // M9-08
        {
            Rectangle mapView = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
            _lanOverlay.Draw(sb, _s.Pixel, _lan, mapView, _s.UiScale, _mouse, LanChatAnchor());
        }
        DrawHoverRange(sb);   // S56 modern I1
        DrawHoverInfo(sb);   // QOL-06
        DrawMapCursor(sb);   // last, so it sits above everything
    }

    // M11-04: rebuild the card for this frame and act on a left click on it (the click is then used up).
    private void UpdateCard(InputFrame input)
    {
        if (_card is null) return;
        Rectangle mapView = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
        _card.Groups = _groups;
        _card.Refresh(mapView, _s.UiFactor, _selectedBuilding);
        _card.SellArmed = _sellConfirm.IsArmed(_selectedBuilding, _nowMs);   // D-205
        if (!_card.Visible || !input.LeftPressed || _dragStart is not null) return;
        // GAMEUI-01: the corner map buttons are drawn over the card at large UI scales, so they get the click where they overlap.
        Rectangle[] over = { _upgradeRegion.Bounds, _packRegion.Bounds, _diveRegion.Bounds, _beaconRegion.Bounds, _idleHarvesterRegion.Bounds, _idleFactoryRegion.Bounds, _idleArmyRegion.Bounds };
        Rts.Game.Ui.Card.CardAction action = _card.Click(input.MousePosition, input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift), over);
        if (!action.Consumed) return;
        input.ConsumeLeft();
        switch (action.Kind)
        {
            case Rts.Game.Ui.Card.CardActionKind.Order:
                _orders?.KeyPressed(action.Action);
                break;
            case Rts.Game.Ui.Card.CardActionKind.SelectOnly:
                if (CtrlHeld(input)) _selection.Replace(Selection.SameTypeAmong(_selection.Units, _renderUnits, action.Unit));   // QOL-17: Ctrl+cameo keeps the selected units of that type
                else _selection.Replace(new[] { action.Unit });
                Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
                break;
            case Rts.Game.Ui.Card.CardActionKind.Remove:
                _selection.Remove(action.Unit);
                break;
            case Rts.Game.Ui.Card.CardActionKind.Sell when _sim is not null && !_selectedBuilding.IsNone:
                if (_missionGame is not null && !_missionGame.Host.SellAllowed(_selectedBuilding)) { _toast.Show(SellRefusedText, _nowMs); break; }   // PT-90
                if (_sellConfirm.Click(_selectedBuilding, _nowMs)) _sim.Host.Issue(SidebarCommands.Sell(Me, _selectedBuilding));   // D-205: the second click within 2 s sells
                break;
            case Rts.Game.Ui.Card.CardActionKind.Repair when _sim is not null && !_selectedBuilding.IsNone:
                _sim.Host.Issue(SidebarCommands.Repair(Me, _selectedBuilding));
                _bulk.NoteRepair(_selectedBuilding, HealthOfBuilding(_selectedBuilding));   // A43-QOL-15
                break;
        }
    }

    private readonly CursorPreview _cursorPreview = new();
    private readonly IncomeTracker _income = new();
    private readonly StatsSampler _sampler = new();   // M10-17: the end-of-match graphs
    private bool _updatedSinceDraw;

    // M11-10g: the archive's one-line subtitle for each rules id, for the cameo tooltips (none if the archive is missing).
    private Func<string, string?>? LoadCameoBlurbs()
    {
        try
        {
            ArchiveCatalog catalog = ArchiveCatalog.Load(ArchiveCatalog.DirectoryFor(_s.RulesDir));
            CameoNames.ArchiveTitle = id => catalog.Find(id)?.Title;   // S19: one name per thing, the Archive title
            return id => TodayText.Cameo(id) ?? catalog.Find(id)?.Subtitle;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // M11-10e (audit F2, O7): over the bare map the OS cursor is hidden and a software cursor shows what a right-click would do.
    // The first armed-attack-move cursor (O2) is kept: its crosshair and label are drawn for AttackMove. When this screen is not
    // being updated (a menu is on top) the OS cursor comes back.
    private void DrawMapCursor(SpriteBatch sb)
    {
        bool updated = _updatedSinceDraw;
        _updatedSinceDraw = false;
        if (!updated) { _sidebar?.ShowOsCursor(); return; }
        if (_sidebar is not { WantsSoftwareCursor: true })
        {
            if (_orders is { AttackMoveArmed: true } && MapViewport().Bounds.Contains(_mouse)) ArmedCursor.Draw(sb, _s.Pixel, _mouse, "ATTACK-MOVE", _s.UiScale.Whole);   // O2
            return;
        }

        CursorKind kind = CursorKind.Select;
        bool overUi = _console is { IsOpen: true } || _card is { Visible: true } && _card.HitTest(_mouse) || _hudRegion.HitTest(_mouse)
            || _swRegion.HitTest(_mouse) || _upgradeRegion.HitTest(_mouse) || _packRegion.HitTest(_mouse) || _diveRegion.HitTest(_mouse) || _beaconRegion.HitTest(_mouse)
            || _specRegion.HitTest(_mouse);
        if (!overUi && !_spectatorMode && _orders is not null && _sim is not null)
        {
            kind = _cursorPreview.Probe(_sim, _selection, _mouse, _camera, _renderUnits, _orders.AttackMoveArmed, _orders.DeployArmed);
        }

        if (kind == CursorKind.AttackMove) ArmedCursor.Draw(sb, _s.Pixel, _mouse, "ATTACK-MOVE", _s.UiScale.Whole);
        else SoftwareCursor.Draw(sb, _s.Pixel, kind, _mouse, _s.UiScale.Whole);
    }

    // What Save game writes to: only a skirmish or mission (the sandbox has no save header). Never a LAN match (Q-M9-i).
    private GameSaveTarget? SaveTarget() =>
        _lan is null && _sim is { SaveTemplate: { } template } ? new GameSaveTarget(new SaveCatalog(_s.SaveRoot ?? SaveCatalog.DefaultRoot), template, _sim.Host, _s.RulesDir, _groups.Snapshot, () => _sampler.Timeline) : null;   // D-205: groups are saved

    // ---- D-205 (S18 GS-06): quicksave / quickload keys, single-player autosave, and the one-line toast they report with ----
    private readonly GameToast _toast = new();
    private readonly Rts.Game.Ui.Card.SellConfirm _sellConfirm = new();
    private int _lastAutosaveTick = -1;   // -1 = none yet: the first update of a new match takes the start autosave

    // ---- M13-15: idle harvester / idle factory buttons, keys and alerts ----

    private readonly IdleWatch _idleWatch = new();
    private readonly List<ViewActor> _ownScratch = new();
    private readonly List<ViewActor> _idleHarvesters = new();
    private int _harvestersTotal, _harvestersWorking;   // QOL-04: the economy line of the HUD (skirmish only)
    private bool _hudHidden;   // QOL-18: the HUD key hides the overlays for a clean screenshot
    private bool _alertHistoryOpen;   // S58 U-13: the alert-history panel
    private bool _healthHeld;   // S58 U-13: the hold key for every health bar
    private readonly EdgeDwell _edgeDwell = new();   // S58 U-13 (cnc#41, feel)
    private readonly EdgeScrollSwitch _edgeSwitch = new();   // S58 U-13: Alt + E
    private readonly record struct HoverKey(ActorKind Kind, EntityId Id, bool Ghost);   // QOL-06
    private HoverKey? _hoverKey;
    private long _hoverSinceMs;
    private List<string>? _hoverLines;
    private readonly List<ViewActor> _idleFactories = new();
    private readonly List<GameAlert> _idleAlerts = new();
    private EntityId _lastIdleHarvester, _lastIdleFactory;

    // S66 U-13: a seed for a new game, drawn when the player picks Play again. Front end only: the game then runs from that seed as any other.
    private static ulong NewGameSeed() => (ulong)Random.Shared.NextInt64(1, long.MaxValue);

    private void UpdateIdle(InputFrame input, bool typing)
    {
        _idleHarvesters.Clear();
        _idleFactories.Clear();
        _idleHarvesterRegion.Bounds = Rectangle.Empty;
        _idleFactoryRegion.Bounds = Rectangle.Empty;
        _idleArmyRegion.Bounds = Rectangle.Empty;
        _idleArmy.Clear();
        _harvestersTotal = _harvestersWorking = 0;
        if (_sim is null || !_skirmishMode || _spectatorMode || _gameOverShown) return;
        _sim.Sim.ViewFor(Me).CopyOwn(_ownScratch);
        PlayerHud hud = _sim.Sim.HudFor(Me);
        IdleFinder.Harvesters(_ownScratch, _sim.Rules, _idleHarvesters);
        foreach (ViewActor a in _ownScratch) if (IdleFinder.IsHarvester(a, _sim.Rules)) _harvestersTotal++;   // QOL-04
        _harvestersWorking = Math.Max(0, _harvestersTotal - _idleHarvesters.Count);
        IdleFinder.Factories(_ownScratch, _sim.Rules, hud, _idleFactories);
        if (_s.Settings.IdleArmyButton) IdleFinder.Army(_ownScratch, _sim.Rules, _idleArmy);   // S66 U-13: off by default
        _idleAlerts.Clear();
        _idleWatch.Observe(_source.Current.Tick, _ownScratch, _sim.Rules, hud, _idleAlerts);
        foreach (GameAlert a in _idleAlerts) if (!Rts.Game.Ui.Alerts.AlertMix.Active.IsMuted(Rts.Game.Ui.Alerts.AlertMix.CategoryOf(a.Kind))) _alerts.Log.Add(a);   // QOL-12

        if (_idleHarvesters.Count > 0) _idleHarvesterRegion.Bounds = IdleButtonRect(0, IdleHarvesterCaption());
        if (_idleFactories.Count > 0) _idleFactoryRegion.Bounds = IdleButtonRect(1, IdleFactoryCaption());
        if (_idleArmy.Count > 0) _idleArmyRegion.Bounds = IdleButtonRect(2, IdleArmyCaption());   // S66 U-13
        if (typing) return;
        if (input.ConsumePressed(GameAction.IdleHarvester)) JumpToIdleHarvester();
        if (input.ConsumePressed(GameAction.IdleFactory)) JumpToIdleFactory();
    }

    private string IdleHarvesterCaption() => UiText.Format(UiText.IdleHarvesterButton, "count", _idleHarvesters.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))
        .Replace("{key}", KeyNames.Of(GameKeys.Active.Get(GameAction.IdleHarvester)), StringComparison.Ordinal);

    private string IdleArmyCaption() => UiText.Format(UiText.IdleArmyButton, "count", _idleArmy.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));   // S66 U-13

    private string IdleFactoryCaption() => UiText.Format(UiText.IdleFactoryButton, "count", _idleFactories.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))
        .Replace("{key}", KeyNames.Of(GameKeys.Active.Get(GameAction.IdleFactory)), StringComparison.Ordinal);

    // Stacked above the dive / pack / upgrade buttons at the bottom right of the map.
    private Rectangle IdleButtonRect(int index, string caption)
    {
        var scale = _s.UiScale;
        int w = BitmapFont.Measure(caption, scale) + 16;
        int h = Hud.HeightOf(1, scale) + 6;
        Viewport map = MapViewport();
        return new Rectangle(map.Width - w - 8, map.Height - (4 + index) * h - (16 + 4 * index) - 4, w, h);
    }

    private void JumpToIdleHarvester()
    {
        if (_sim is null || IdleFinder.Next(_idleHarvesters, _lastIdleHarvester) is not { } h)
        {
            _toast.Show(UiText.Get(UiText.NoIdleHarvester), _nowMs);
            return;
        }

        _lastIdleHarvester = h.Id;
        ClearBuildingSelection();
        _selection.Replace(new[] { new UnitKey(h.Kind, h.Id) });
        CentreCameraOn(Camera.CentreOf(h.Cell));
    }

    // S66 U-13: the next idle combat unit (slot order, wrapping), selected and centred like the idle harvester.
    private void JumpToIdleArmy()
    {
        if (_sim is null || IdleFinder.Next(_idleArmy, _lastIdleArmy) is not { } u)
        {
            _toast.Show(UiText.Get(UiText.NoIdleArmy), _nowMs);
            return;
        }

        _lastIdleArmy = u.Id;
        ClearBuildingSelection();
        _selection.Replace(new[] { new UnitKey(u.Kind, u.Id) });
        CentreCameraOn(Camera.CentreOf(u.Cell));
    }

    private void JumpToIdleFactory()
    {
        if (_sim is null || IdleFinder.Next(_idleFactories, _lastIdleFactory) is not { } f)
        {
            _toast.Show(UiText.Get(UiText.NoIdleFactory), _nowMs);
            return;
        }

        _lastIdleFactory = f.Id;
        SelectBuildingAt(f.Cell);
        CentreCameraOn(new Vector2((f.Cell.X + f.FootprintW / 2f) * Camera.CellPx, (f.Cell.Y + f.FootprintH / 2f) * Camera.CellPx));
    }

    // QOL-05: selects the next own production building (slot order, wrapping) and centres the view on it.
    private readonly List<ViewActor> _productionBuildings = new();
    private EntityId _lastProduction;

    private void CycleProduction()
    {
        if (_sim is null || _spectatorMode) return;
        _sim.Sim.ViewFor(Me).CopyOwn(_ownScratch);
        _productionBuildings.Clear();
        ProductionCycle.Buildings(_ownScratch, _sim.Rules, _productionBuildings);
        if (IdleFinder.Next(_productionBuildings, _lastProduction) is not { } f)
        {
            _toast.Show(UiText.Get(UiText.NoProductionBuilding), _nowMs);
            return;
        }

        _lastProduction = f.Id;
        _selection.Clear();
        SelectBuildingAt(f.Cell);
        CentreCameraOn(new Vector2((f.Cell.X + f.FootprintW / 2f) * Camera.CellPx, (f.Cell.Y + f.FootprintH / 2f) * Camera.CellPx));
    }

    private void DrawIdleButtons(SpriteBatch sb)
    {
        var scale = _s.UiScale;
        if (_idleHarvesters.Count > 0) DrawIdleButton(sb, _idleHarvesterRegion.Bounds, IdleHarvesterCaption(), scale);
        if (_idleFactories.Count > 0) DrawIdleButton(sb, _idleFactoryRegion.Bounds, IdleFactoryCaption(), scale);
        if (_idleArmy.Count > 0) DrawIdleButton(sb, _idleArmyRegion.Bounds, IdleArmyCaption(), scale);   // S66 U-13
    }

    private void DrawIdleButton(SpriteBatch sb, Rectangle r, string caption, UiUnit scale)
    {
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Outline(sb, _s.Pixel, r, r.Contains(_mouse) ? Color.White : new Color(0xF0, 0xB0, 0x40), 2);
        BitmapFont.Draw(sb, _s.Pixel, caption, new Vector2(r.X + 8, r.Y + 4), new Color(0xF0, 0xE6, 0xC0), scale);
    }

    // ---- M13-15: game speed (single-player skirmish only; the sim step never changes, only the steps per real second) ----

    // M9: a LAN match locks the speed to 1x (Q-M9-h).
    private bool Networked => _lan is not null;

    private readonly SlowHold _slowHold = new();   // S56 modern F4
    private bool SpeedAllowed => _skirmishMode && !_spectatorMode && Skirmish is not null && _sim is not null && !Networked;

    private void HandleSpeedKeys(InputFrame input, bool typing)
    {
        if (!SpeedAllowed || typing || _sim is null) return;
        _sim.SpeedPercent = _slowHold.Update(input.IsDown(GameAction.SlowHold), _sim.SpeedPercent);   // S56 modern F4
        if (_slowHold.Active) return;
        int delta = 0;
        if (input.ConsumePressed(GameAction.GameSpeedUp)) delta = 1;
        else if (input.ConsumePressed(GameAction.GameSpeedDown)) delta = -1;
        if (delta == 0) return;
        _sim.SpeedPercent = GameSpeed.Step(_sim.SpeedPercent, delta);
        _toast.Show(UiText.Format(UiText.SpeedToast, "speed", GameSpeed.Label(_sim.SpeedPercent)), _nowMs);
    }

    private void HandleSaveKeys(InputFrame input, bool typing)
    {
        if (_spectatorMode || typing || _sim is null || SaveTarget() is not { } target) return;
        if (input.ConsumePressed(GameAction.QuickSave))
        {
            string? error = target.Save(SaveSlots.Quick);
            _toast.Show(error is null ? UiText.Get(UiText.Quicksaved) : UiText.Format(UiText.QuicksaveFailed, "reason", error), _nowMs);
        }

        if (input.ConsumePressed(GameAction.QuickLoad)) AskQuickLoad(target);
    }

    // The quicksave slot exists and reads: ask first (a stray key must not lose a mission), else say there is none.
    private void AskQuickLoad(GameSaveTarget target)
    {
        SaveEntry? entry = target.Existing().FirstOrDefault(e => e.Name == SaveSlots.Quick);
        if (entry is not { Readable: true })
        {
            _toast.Show(UiText.Format(UiText.NoQuicksave, "key", KeyNames.Of(GameKeys.Active.Get(GameAction.QuickSave))), _nowMs);
            return;
        }

        var rows = new List<ListRow> { new(UiText.Get(UiText.QuickloadYes), entry.Summary, () => QuickLoad(entry)) };
        _s.Screens.Push(new ListScreen(_s, UiText.Get(UiText.QuickloadTitle), rows, "", UiText.Get(UiText.QuickloadHint)));
    }

    // Reads the save first (a damaged one gives a notice and the game goes on), then swaps this game for the loaded one.
    private void QuickLoad(SaveEntry entry)
    {
        LoadedGame loaded;
        try { loaded = GameLoader.Load(entry.Path, _s.RulesDir); }
        catch (Exception e) when (ScreenGuard.IsDataError(e))
        {
            _s.Screens.Push(new NoticeScreen(_s, "Cannot load", ScreenGuard.Describe(e)));
            return;
        }

        _s.Screens.Post(() =>
        {
            _s.Screens.Pop();   // the confirmation list
            _s.Screens.Pop();   // this game (it saves its replay on exit, before the new one starts its own)
            try { _s.Screens.Push(CreateFromSave(_s, loaded, entry.Path)); }
            catch (Exception e) when (ScreenGuard.IsDataError(e))
            {
                if (_s.Screens.Count == 0) _s.Screens.Push(new MainMenuScreen(_s));
                _s.Screens.Push(new NoticeScreen(_s, "Cannot load", ScreenGuard.Describe(e)));
            }
        });
    }

    // One autosave when a match starts and one per N minutes of play (the sim tick, so a paused game does not save), into 3 rotating slots.
    private void TickAutosave()
    {
        if (_spectatorMode || _gameOverShown || _sim is null || _missionGame?.Def.Drill is not null || SaveTarget() is not { } target) return;   // PT-92: a drill does not autosave
        int tick = _sim.Sim.Tick;
        if (!Autosave.Due(tick, _lastAutosaveTick, Autosave.IntervalTicks(_s.Settings.AutosaveMinutes))) return;
        _lastAutosaveTick = tick;
        string slot = Autosave.NextSlot(target.Existing());
        string? error = target.Save(slot);
        if (error is not null) _toast.Show(UiText.Format(UiText.AutosaveFailed, "reason", error), _nowMs);
        else _autosaveFiles.Add(SaveSlots.PathFor(new SaveCatalog(_s.SaveRoot ?? SaveCatalog.DefaultRoot), target.Kind, slot));   // PT-92
    }

    // D-205 (S18 UXG-09): once, at the start of a new match, an Expedition player (no building yet) gets the view centred on the Command Ship
    // and a one-line hint. A loaded game has had its start.
    private bool _startCueDone;

    private void TickStartCue()
    {
        if (_startCueDone || _spectatorMode || !_skirmishMode || _sim is null) return;
        _startCueDone = true;
        byte local = Me;
        if (!ExpeditionCue.Applies(_sim.Sim.HudFor(local), _source.Current, local)) return;
        if (ExpeditionCue.FindShip(_source.Current, _sim.Rules, local) is { } ship) CentreCameraOn(Camera.WorldFromLepton(ship.Position));
        _toast.Show(ExpeditionCue.Text(), _nowMs, ExpeditionCue.ToastMs);
    }

    // The sidebar panel in the pixels the mouse is reported in (client pixels; they differ from the back buffer while a window is being resized).
    private Rectangle? SidebarInClientPixels(Point client)
    {
        if (_sidebar is null) return null;
        Rectangle p = _sidebar.Layout.Panel;
        Viewport v = _s.Viewport;
        if (client.X <= 0 || client.Y <= 0 || v.Width <= 0 || v.Height <= 0) return p;
        return new Rectangle(p.X * client.X / v.Width, p.Y * client.Y / v.Height, p.Width * client.X / v.Width, p.Height * client.Y / v.Height);
    }

    // The toast sits at the top centre of the map view, under the objective banner space.
    private void DrawToast(SpriteBatch sb)
    {
        if (_toast.Current(_nowMs) is not { } text) return;
        UiUnit unit = _s.UiScale;
        Viewport map = MapViewport();
        // U-03: a long line (a save error) wraps inside the map view instead of running off it; a short line is drawn as before.
        int maxText = Math.Max(160 * unit, map.Width * 3 / 5 - 8 * unit);
        List<string> lines = TextWrap.Wrap(text, maxText, t => BitmapFont.Measure(t, unit));
        int lineH = BitmapFont.LineHeight(unit, Rts.Game.Ui.Fonts.FontWeight.Regular);
        int w = lines.Max(l => BitmapFont.Measure(l, unit)) + 8 * unit;
        int h = lines.Count * lineH + 4 * unit;
        var box = new Rectangle((map.Width - w) / 2, 6 * unit, w, h);
        sb.Draw(_s.Pixel, box, new Color(0, 0, 0, 190));
        for (int i = 0; i < lines.Count; i++)
            BitmapFont.Draw(sb, _s.Pixel, lines[i], new Vector2(box.X + 4 * unit, box.Y + 2 * unit + i * lineH), Color.White, unit);
    }

    private void HandleMouse(InputFrame input)
    {
        if (_spectatorMode)
        {
            HandleInspectClick(input);
            return;
        }

        Point mouse = input.MousePosition;
        if (input.LeftPressed && input.IsAltDown() && _console is not { IsOpen: true } && MapViewport().Bounds.Contains(mouse))
        {
            PingAt(Camera.CellAt(_camera.WorldFromScreen(mouse)));   // A43-QOL-09: Alt + click pings, it never selects or orders
            input.ConsumeLeft();
        }
        else if (input.LeftPressed && _orders is { AttackMoveArmed: true } && _console is not { IsOpen: true } && MapViewport().Bounds.Contains(mouse))
        {
            _orders.RightClick(mouse, _camera, _renderUnits, queue: ShiftHeld(input));   // O2: a left click commits an armed attack-move (right click is the alias below)
            input.ConsumeLeft();
        }
        else if (input.LeftPressed)
        {
            _dragStart = mouse;
            _dragging = false;
        }
        else if (input.LeftDown && _dragStart is Point start && !_dragging)
        {
            _dragging = ClickDrag.IsDrag(start, mouse, _s.UiFactor);   // S18 GAMEUI-04: a slightly moving click is still a click
        }
        else if (input.LeftReleased && _dragStart is Point begin)
        {
            if (_dragging && ClickDrag.IsDrag(begin, mouse, _s.UiFactor))
            {
                Vector2 a = _camera.WorldFromScreen(begin);
                Vector2 b = _camera.WorldFromScreen(mouse);
                bool addBox = ShiftHeld(input);   // M11-10c: Shift+box adds to the selection
                Vector2 lo = Vector2.Min(a, b), hi = Vector2.Max(a, b);
                // QOL-03 / S47 cnc#8: a box takes the fighters only, when any are in it (harvesters and builders stay out of a battle selection);
                // Settings > Play options > Box select favours fighters sets the default, Alt+box does the other one.
                IEnumerable<UnitKey> boxed = Selection.BoxTakesFightersOnly(_s.Settings.BoxSelectFightersFirst, input.IsAltDown())
                    ? Selection.InsideFightersFirst(_renderUnits, lo, hi, Me, IsFighter)
                    : Selection.Inside(_renderUnits, lo, hi, Me);
                _selection.Apply(boxed, addBox);
                if (!addBox || _selection.Count > 0) ClearBuildingSelection();
                _clickTap.Reset();
                if (_selection.Count > 0) Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);   // M3-INT
            }
            else
            {
                UnitKey? hit = Selection.Pick(_renderUnits, _camera.WorldFromScreen(mouse), Me);
                bool addClick = ShiftHeld(input);
                if (hit is UnitKey key)
                {
                    // M11-10c: Ctrl+click or a double-click takes every unit of that type on screen; Shift+click toggles one unit.
                    if (CtrlHeld(input) || _clickTap.Tap(key, _nowMs))
                    {
                        if (input.IsAltDown()) _selection.Apply(Selection.SameTypeAnywhere(_renderUnits, Me, key), addClick);   // QOL-02: Alt = the whole map
                        else
                        {
                            Viewport map = MapViewport();
                            Vector2 topLeft = _camera.WorldFromScreen(new Point(0, 0));
                            Vector2 bottomRight = _camera.WorldFromScreen(new Point(map.Width, map.Height));
                            _selection.Apply(Selection.SameTypeInside(_renderUnits, topLeft, bottomRight, Me, key), addClick);
                        }
                    }
                    else if (addClick) _selection.Toggle(key);
                    else _selection.Replace(new[] { key });
                    ClearBuildingSelection();
                    Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);   // M3-INT
                }
                else if (addClick)
                {
                    _clickTap.Reset();   // Shift+click on the ground keeps the selection
                    ToggleMark(Camera.CellAt(_camera.WorldFromScreen(mouse)));   // A43-QOL-15: Shift + click on an own building marks it for the sell key
                }
                else if (ClassicMouse.LeftClickOrders(_s.Settings.ClassicMouse, _selection.Count > 0, false, OwnBuildingAt(Camera.CellAt(_camera.WorldFromScreen(mouse))), CtrlHeld(input)) && _orders is not null)
                {
                    _clickTap.Reset();
                    _orders.RightClick(mouse, _camera, _renderUnits);   // S56 cnc#43: the classic left click gives the order
                }
                else
                {
                    _selection.Clear();
                    _clickTap.Reset();
                    SelectBuildingAt(Camera.CellAt(_camera.WorldFromScreen(mouse)));
                    if (!_selectedBuilding.IsNone && _buildingTap.Tap(_selectedBuilding, _nowMs)) MarkSameTypeOnScreen();   // S47 cnc#7: double-click a building = all of its type on screen
                }
            }

            _dragStart = null;
            _dragging = false;
        }
        else if (_dragStart is not null && input.Mouse.LeftButton == ButtonState.Released)
        {
            // The release was consumed or happened while another screen had the input: forget the half-made drag.
            _dragStart = null;
            _dragging = false;
        }

        if (input.RightPressed && _console is not { IsOpen: true }
            && ClassicMouse.RightDeselects(_s.Settings.ClassicMouse, _selection.Count > 0, _orders is { AttackMoveArmed: true }, !_selectedBuilding.IsNone))
        {
            _selection.Clear();   // S56 cnc#43: the classic right click deselects
            _clickTap.Reset();
            return;
        }

        if (input.RightPressed && _orders is not null && _console is not { IsOpen: true })
        {
            CellCoord cell = Camera.CellAt(_camera.WorldFromScreen(mouse));
            if (_sim is not null && !_selectedBuilding.IsNone && _selectedBuildingProduces && _sim.Map.Contains(cell))
            {
                _sim.Host.Issue(SidebarCommands.Rally(Me, _selectedBuilding, cell));
                foreach (EntityId id in _marked)   // S47: the marked buildings of the same type take the same rally point
                    if (id != _selectedBuilding && RallyTypeMatches(id)) _sim.Host.Issue(SidebarCommands.Rally(Me, id, cell));
            }
            else
            {
                _rightStartArmed = _orders.AttackMoveArmed;
                _rightStart = ShiftHeld(input) || CtrlHeld(input) ? null : mouse;   // A43-QOL-16: a plain right press may become a line drag
                _orders.RightClick(mouse, _camera, _renderUnits, CtrlHeld(input), ShiftHeld(input));   // S19 FAD-05: Ctrl + right-click = attack ground; M13-15: Shift = queue a waypoint
            }
        }
        else if (_rightStart is Point pressed && input.Mouse.RightButton == ButtonState.Released)
        {
            // A43-QOL-16: the right button went up after a drag: spread the selection along the line (the press already gave the plain order)
            _rightStart = null;
            if (_orders is not null && input.PreviousMouse.RightButton == ButtonState.Pressed && ClickDrag.IsDrag(pressed, mouse, _s.UiFactor))
                _orders.LineMove(pressed, mouse, _camera, queue: false, attackMove: _rightStartArmed);
        }
    }

    // ---- Spectator (M4-08) ---------------------------------------------------------------------------

    // F9 in the sandbox: swap this screen for an AI-vs-AI spectator game on a generated map. Posted, so this screen has exited (and saved
    // its replay) before the new game opens its own.
    private void StartSpectatorFromSandbox() => _s.Screens.Post(() =>
    {
        _s.Screens.Pop();
        _s.Screens.Push(CreateSpectator(_s, SimSnapshotSource.DefaultSeed));
    });

    // A left click picks any unit or structure to show its info; it never orders anything.
    private void HandleInspectClick(InputFrame input)
    {
        if (!input.LeftPressed || !MapViewport().Bounds.Contains(input.MousePosition)) return;
        Vector2 world = _camera.WorldFromScreen(input.MousePosition);
        _inspectUnit = SpectatorInspect.PickUnit(_renderUnits, world);
        _inspectBuilding = _inspectUnit is null ? SpectatorInspect.PickBuilding(_source.Current.Buildings, Camera.CellAt(world)) : null;
    }

    // Follows the picked unit or structure through the latest snapshot; clears the pick when it is gone (dead or out of the viewer's sight).
    private void PruneInspection()
    {
        SimSnapshot snap = _source.Current;
        if (_inspectUnit is UnitView u)
        {
            _inspectUnit = null;
            foreach (UnitView v in snap.Units)
                if (v.Id == u.Id && v.Kind == u.Kind) { _inspectUnit = v; break; }
        }

        if (_inspectBuilding is BuildingView b)
        {
            _inspectBuilding = null;
            foreach (BuildingView v in snap.Buildings)
                if (v.Id == b.Id) { _inspectBuilding = v; break; }
        }
    }

    private void DrawSpectator(SpriteBatch sb)
    {
        if (_specPanel is null || _sim is null) return;
        if (_gameOverShown) return;   // S18 UX-LM-06: the final stats table is on screen; the live HUD lines would print through it
        _specPanel.Draw(sb, _s.Pixel, _s.UiScale);
        IReadOnlyList<string>? info = _inspectUnit is UnitView u ? SpectatorInspect.Describe(u, _sim.Sim.Setup.Rules)
            : _inspectBuilding is BuildingView b ? SpectatorInspect.Describe(b, _sim.Sim.Setup.Rules) : null;
        if (info is null) return;
        var scale = _s.UiScale;
        int w = info.Max(line => BitmapFont.Measure(line, scale)) + 16;
        Hud.Panel(sb, _s.Pixel, new Point(_s.Viewport.Width - w - 8, _s.Viewport.Height - Hud.HeightOf(info.Count, scale) - 8), info, scale);
    }

    // ---- Sunrise Device (M3-18) -------------------------------------------------------------------------

    private Rectangle SuperweaponButtonRect(int index)
    {
        var scale = _s.UiScale;
        int w = SuperweaponButtons.ButtonWidth(_superweapon.Buttons[index].Caption, s => BitmapFont.Measure(s, scale));   // A43 GAMEUI-02
        int h = Hud.HeightOf(1, scale) + 6;
        return new Rectangle(MapViewport().Width - w - 8, 8 + index * (h + 4), w, h);
    }

    private void UpdateSuperweaponRegion()
    {
        int n = _superweapon.Buttons.Count;
        _swRegion.Bounds = n == 0 ? Rectangle.Empty : Rectangle.Union(SuperweaponButtonRect(0), SuperweaponButtonRect(n - 1));
    }

    private void ClickSuperweaponButton(InputFrame input)
    {
        for (int i = 0; i < _superweapon.Buttons.Count; i++)
        {
            if (!SuperweaponButtonRect(i).Contains(input.MousePosition)) continue;
            _superweapon.ClickButton(i);
            input.ConsumeLeft();
            return;
        }
    }

    // Armed: a left click on the map fires (the sim's own range check vetoes a bad cell), a right click cancels.
    private void HandleSuperweaponTargeting(InputFrame input)
    {
        if (!_superweapon.IsArmed || _sim is null) return;
        if (input.RightPressed)
        {
            _superweapon.Cancel();
            input.ConsumeRight();
        }
        else if (input.LeftPressed && MapViewport().Bounds.Contains(input.MousePosition))
        {
            byte local = Me;
            CellCoord cell = Camera.CellAt(_camera.WorldFromScreen(input.MousePosition));
            Command? command = _superweapon.ClickMap(local, cell, (b, c) => _sim.Sim.CanFireSuperweapon(local, b, c));
            input.ConsumeLeft();   // never also select or box-drag
            if (command is Command fire) _sim.Host.Issue(fire);
            else RefuseSuperweapon(local, cell);   // A43 GAMEUI-03: targeting stays armed; say why and play the deny sound
        }
    }

    // A43 GAMEUI-03: a refused click names its reason in a short toast and plays the deny sound.
    private void RefuseSuperweapon(byte local, CellCoord cell)
    {
        int range = _superweapon.ArmedRange;
        bool outOfRange = range > 0 && _sim is not null && !_sim.Sim.HasEntranceInRange(local, cell, range);
        _toast.Show(SuperweaponText.Placeholder(outOfRange ? SuperweaponText.OutOfRangeKey : SuperweaponText.CannotFireKey, ""), _nowMs);
        MenuSounds.Play(_s.Audio, MenuSounds.Deny);
    }

    // A43 GAMEUI-03: the legal area of an armed entrance-range superweapon, shaded around the own entrance buildings.
    private void DrawSuperweaponRange(SpriteBatch sb)
    {
        int range = _superweapon.ArmedRange;
        if (range <= 0 || _sim is not { } sim) return;
        SimSnapshot snap = _source.Current;
        IReadOnlyList<EntranceFootprint> origins = SuperweaponRange.OriginsOf(snap.Buildings, Me, t => sim.Rules.Buildings[t].Entrance != TunnelSize.None);
        if (origins.Count == 0) return;

        // Only the cells on screen that lie within range of an origin: the box of the origins grown by the range, clipped to the view.
        int minX = origins.Min(o => o.X) - range, minY = origins.Min(o => o.Y) - range;
        int maxX = origins.Max(o => o.X + o.W - 1) + range, maxY = origins.Max(o => o.Y + o.H - 1) + range;
        Rectangle map = MapViewport().Bounds;
        CellCoord topLeft = Camera.CellAt(_camera.WorldFromScreen(new Point(map.Left, map.Top)));
        CellCoord bottomRight = Camera.CellAt(_camera.WorldFromScreen(new Point(map.Right - 1, map.Bottom - 1)));
        minX = Math.Max(minX, Math.Max(topLeft.X, 0));
        minY = Math.Max(minY, Math.Max(topLeft.Y, 0));
        maxX = Math.Min(maxX, Math.Min(bottomRight.X, snap.MapWidth - 1));
        maxY = Math.Min(maxY, Math.Min(bottomRight.Y, snap.MapHeight - 1));

        Color fill = new(0x60, 0xC0, 0xFF);
        const int edge = 2;
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                if (!SuperweaponRange.Covers(origins, range, new CellCoord(x, y))) continue;
                float left = x * Camera.CellPx, top = y * Camera.CellPx;
                Rectangle r = _camera.ScreenRect(left, top, left + Camera.CellPx, top + Camera.CellPx);
                Shapes.Fill(sb, _s.Pixel, r, Shapes.Alpha(fill, 40));
                // The outline runs along the edge of the legal area only.
                if (!SuperweaponRange.Covers(origins, range, new CellCoord(x - 1, y))) Shapes.Fill(sb, _s.Pixel, new Rectangle(r.X, r.Y, edge, r.Height), Shapes.Alpha(fill, 160));
                if (!SuperweaponRange.Covers(origins, range, new CellCoord(x + 1, y))) Shapes.Fill(sb, _s.Pixel, new Rectangle(r.Right - edge, r.Y, edge, r.Height), Shapes.Alpha(fill, 160));
                if (!SuperweaponRange.Covers(origins, range, new CellCoord(x, y - 1))) Shapes.Fill(sb, _s.Pixel, new Rectangle(r.X, r.Y, r.Width, edge), Shapes.Alpha(fill, 160));
                if (!SuperweaponRange.Covers(origins, range, new CellCoord(x, y + 1))) Shapes.Fill(sb, _s.Pixel, new Rectangle(r.X, r.Bottom - edge, r.Width, edge), Shapes.Alpha(fill, 160));
            }
    }

    private void DrawSuperweapon(SpriteBatch sb, int tick)
    {
        var scale = _s.UiScale;
        for (int i = 0; i < _superweapon.Buttons.Count; i++)
        {
            SuperweaponButton b = _superweapon.Buttons[i];
            Rectangle r = SuperweaponButtonRect(i);
            bool armed = _superweapon.Targeting.Armed == b.Building;
            Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
            Shapes.Fill(sb, _s.Pixel, new Rectangle(r.X, r.Bottom - 5, r.Width * b.ProgressPermille / 1000, 5),
                b.State == SuperweaponState.Ready ? new Color(255, 200, 60) : new Color(120, 120, 120));
            if (b.State == SuperweaponState.Ready && !armed)   // M3-21: a READY button pulses gold
                Shapes.Fill(sb, _s.Pixel, r, new Color(255, 200, 60, (int)SuperweaponButtons.ReadyPulse(tick)));
            Shapes.Outline(sb, _s.Pixel, r, armed ? Color.Red : b.State == SuperweaponState.Ready ? Color.White : new Color(90, 90, 90), 2);
            Color text = b.State == SuperweaponState.Ready ? new Color(0xFF, 0xE0, 0x80) : new Color(0xB0, 0xB0, 0xB0);
            BitmapFont.Draw(sb, _s.Pixel, $"{b.Caption}  {b.Status}", new Vector2(r.X + 8, r.Y + 4), text, scale);
        }

        if (_superweapon.IsArmed) DrawSuperweaponRange(sb);   // A43 GAMEUI-03
        if (_superweapon.IsArmed && MapViewport().Bounds.Contains(_mouse))
        {
            CellCoord cell = Camera.CellAt(_camera.WorldFromScreen(_mouse));
            float left = cell.X * Camera.CellPx, top = cell.Y * Camera.CellPx;
            Shapes.Outline(sb, _s.Pixel, _camera.ScreenRect(left, top, left + Camera.CellPx, top + Camera.CellPx), Color.Red, 2);
            TelegraphRenderer.DrawBlastRadius(sb, _s.Pixel, cell, _superweapon.ArmedBlastRadius, _camera, tick);   // M3-21
        }

        if (_superweapon.MessageText(tick) is { } ready)   // M3-21: short "ready" HUD message (placeholder text key, see SuperweaponText)
        {
            int w = BitmapFont.Measure(ready, scale) + 16;
            Hud.Panel(sb, _s.Pixel, new Point(Math.Max(0, (_s.Viewport.Width - w) / 2), 8), new[] { ready }, scale);
        }

        int flash = _superweapon.Fx.FlashAlpha(tick);
        if (flash > 0) Shapes.Fill(sb, _s.Pixel, new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height), new Color(255, 255, 255, flash));
    }

    // ---- Hatch to Bore Head upgrade (M3-18) --------------------------------------------------------------

    private Rectangle UpgradeButtonRect()
    {
        var scale = _s.UiScale;
        int w = BitmapFont.Measure("UPGRADE BORE HEAD $9999", scale) + 16;
        int h = Hud.HeightOf(1, scale) + 6;
        Viewport map = MapViewport();
        return new Rectangle(map.Width - w - 8, map.Height - h - 8, w, h);
    }

    private void UpdateUpgradeOffer(PlayerHud? hud)
    {
        _upgrade = null;
        if (_sim is null || hud is null || _selectedBuilding.IsNone || _selectedBuildingType < 0)
        {
            _upgradeRegion.Bounds = Rectangle.Empty;
            return;
        }

        var owned = new List<string>();
        foreach (BuildingView b in _source.Current.Buildings)
            if (!b.Ghost && b.Player == Me) owned.Add(_sim.Rules.Buildings[b.TypeIndex].Id);
        _upgrade = BuildingUpgradeOffer.For(_sim.Rules, _selectedBuildingType, hud.Cash, owned);
        _upgradeRegion.Bounds = _upgrade is null ? Rectangle.Empty : UpgradeButtonRect();
    }

    private void DrawUpgradeButton(SpriteBatch sb)
    {
        if (_upgrade is not BuildingUpgradeOffer offer) return;
        var scale = _s.UiScale;
        Rectangle r = UpgradeButtonRect();
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Outline(sb, _s.Pixel, r, offer.Enabled ? Color.White : new Color(90, 90, 90), 2);
        BitmapFont.Draw(sb, _s.Pixel, offer.Caption, new Vector2(r.X + 8, r.Y + 4),
            offer.Enabled ? new Color(0xFF, 0xE0, 0x80) : new Color(0x90, 0x90, 0x90), scale);
        if (!offer.Enabled && r.Contains(_mouse))
        {
            int w = BitmapFont.Measure(offer.Reason, scale) + 16;
            Hud.Panel(sb, _s.Pixel, new Point(Math.Max(0, r.Right - w), r.Y - Hud.HeightOf(1, scale) - 4), new[] { offer.Reason }, scale);
        }
    }

    // ---- Dive / Surface a submarine (M7-14, D-143: Deploy toggles) ----------------------------------------------

    private Rectangle DiveButtonRect()
    {
        var scale = _s.UiScale;
        int w = Math.Max(Math.Max(BitmapFont.Measure(DiveOffer.Caption(false), scale), BitmapFont.Measure(DiveOffer.Caption(true), scale)), BitmapFont.Measure(DiveOffer.MineCaption(99), scale)) + 16;
        int h = Hud.HeightOf(1, scale) + 6;
        Viewport map = MapViewport();
        return new Rectangle(map.Width - w - 8, map.Height - 3 * h - 16, w, h);   // stacked above the pack button
    }

    // The button follows the selection: shown while an own ship with submerges is selected; the caption shows the toggle's next state.
    private void UpdateDiveButton()
    {
        _diveShown = false;
        _diveMines = false;
        if (_sim is null || !_skirmishMode)
        {
            _diveRegion.Bounds = Rectangle.Empty;
            return;
        }

        List<ViewActor> own = _diveScratch;
        _sim.Sim.ViewFor(Me).CopyOwn(own, includeBuildings: false);
        foreach (UnitKey key in _selection.Units)
        {
            if (!_sim.TryGetTypeIndex(key, out int type)) continue;
            if (M3Orders.IsMinelayer(_sim.Rules, key.Kind, type) && !_diveShown)   // S44 M-01
            {
                _diveShown = true; _diveMines = true; _diveSubmerged = false;
                _diveMineStock = _sim.Sim.MineStockOf(key.Id);
                continue;
            }
            if (!M3Orders.IsDiver(_sim.Rules, key.Kind, type)) continue;
            _diveShown = true;
            _diveMines = false;
            _diveSubmerged = false;
            foreach (ViewActor a in own) if (a.Kind == ActorKind.Vehicle && a.Id == key.Id) { _diveSubmerged = a.Submerged; break; }
            break;
        }

        _diveRegion.Bounds = _diveShown ? DiveButtonRect() : Rectangle.Empty;
    }

    private readonly List<ViewActor> _diveScratch = new();

    // One Deploy per selected diver: the sim toggles each ship on its own.
    private void IssueDive()
    {
        foreach (UnitKey key in _selection.Units.ToList())
            if (_sim!.TryGetTypeIndex(key, out int type) && (M3Orders.IsDiver(_sim.Rules, key.Kind, type) || M3Orders.IsMinelayer(_sim.Rules, key.Kind, type)) && _sim.TryGetPosition(key, out LeptonCoord at))
                _sim.Order(CommandKind.Deploy, key, at.ToCell());
    }

    // S44 M-01: own and allied mines, and enemy mines a sonar covers, as small diamonds (own green, enemy red).
    private void DrawMines(SpriteBatch sb)
    {
        if (_sim is null || !_skirmishMode) return;
        Rts.Sim.Mines.MineState m = _sim.Sim.Mines;
        byte me = Me;
        for (int slot = 1; slot < m.Live.Length; slot++)
        {
            if (!m.Live[slot] || !_sim.Sim.MineVisibleTo(me, slot)) continue;
            Rts.Sim.Core.Relation rel = _sim.Sim.RelationOf(me, m.Owner[slot]);
            bool friendly = rel is Rts.Sim.Core.Relation.Self or Rts.Sim.Core.Relation.Ally;
            float cx = (m.CellX[slot] + 0.5f) * Camera.CellPx, cy = (m.CellY[slot] + 0.5f) * Camera.CellPx;
            Color c = friendly ? new Color(80, 220, 120) : new Color(240, 70, 60);
            Shapes.Fill(sb, _s.Pixel, _camera.ScreenRect(cx - 5, cy - 5, cx + 5, cy + 5), c);
            Shapes.Outline(sb, _s.Pixel, _camera.ScreenRect(cx - 5, cy - 5, cx + 5, cy + 5), Color.Black);
        }
    }

    // ---- Drop a Landing Beacon (S44 M-15) ---------------------------------------------------------------------

    private Rectangle BeaconButtonRect()
    {
        var scale = _s.UiScale;
        int w = Math.Max(BitmapFont.Measure(DiveOffer.BeaconCaption(false), scale), BitmapFont.Measure(DiveOffer.BeaconCaption(true), scale)) + 16;
        int h = Hud.HeightOf(1, scale) + 6;
        Viewport map = MapViewport();
        return new Rectangle(map.Width - w - 8, map.Height - 4 * h - 20, w, h);   // stacked above the dive button
    }

    // The button follows the selection: the first selected own unit whose type names a beacon (beacon_drop / beacon_build).
    private void UpdateBeaconButton()
    {
        _beaconShown = false;
        if (_sim is null || !_skirmishMode)
        {
            _beaconRegion.Bounds = Rectangle.Empty;
            _beaconArmed = false;
            return;
        }

        foreach (UnitKey key in _selection.Units)
            if (_sim.TryGetTypeIndex(key, out int type) && M3Orders.CarriesBeacon(_sim.Rules, key.Kind, type)) { _beaconShown = true; _beaconActor = key; break; }
        if (!_beaconShown) _beaconArmed = false;
        _beaconRegion.Bounds = _beaconShown ? BeaconButtonRect() : Rectangle.Empty;
    }

    // Armed: a left click on the map sends the beacon order to every selected unit that can build one (the first pays; a refused one is dropped
    // by the sim), a right click leaves.
    private void HandleBeaconTarget(InputFrame input)
    {
        if (!_beaconArmed || _sim is null) return;
        if (!MapViewport().Bounds.Contains(input.MousePosition) || _beaconRegion.HitTest(input.MousePosition)) return;
        if (input.RightPressed) { _beaconArmed = false; input.ConsumeRight(); return; }
        if (!input.LeftPressed) return;
        CellCoord cell = Camera.CellAt(_camera.WorldFromScreen(input.MousePosition));
        _sim.Order(CommandKind.DropBeacon, _beaconActor, cell);
        _beaconArmed = false;
        input.ConsumeLeft();   // never also select or box-drag
    }

    private void DrawBeaconButton(SpriteBatch sb)
    {
        if (!_beaconShown) return;
        Rectangle r = BeaconButtonRect();
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Outline(sb, _s.Pixel, r, _beaconArmed ? Color.Red : Color.White, 2);
        BitmapFont.Draw(sb, _s.Pixel, DiveOffer.BeaconCaption(_beaconArmed), new Vector2(r.X + 8, r.Y + 4), new Color(0xFF, 0xE0, 0x80), _s.UiScale);
    }

    private void DrawDiveButton(SpriteBatch sb)
    {
        if (!_diveShown) return;
        Rectangle r = DiveButtonRect();
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Outline(sb, _s.Pixel, r, Color.White, 2);
        BitmapFont.Draw(sb, _s.Pixel, _diveMines ? DiveOffer.MineCaption(_diveMineStock) : DiveOffer.Caption(_diveSubmerged), new Vector2(r.X + 8, r.Y + 4), new Color(0xFF, 0xE0, 0x80), _s.UiScale);
    }

    // ---- Pack / unpack a Mother Rig (M6-09) ------------------------------------------------------------

    private Rectangle PackButtonRect()
    {
        var scale = _s.UiScale;
        int w = BitmapFont.Measure(LeftBehindText.Placeholder(LeftBehindText.UnpackKey), scale) + 16;
        int h = Hud.HeightOf(1, scale) + 6;
        Viewport map = MapViewport();
        return new Rectangle(map.Width - w - 8, map.Height - 2 * h - 12, w, h);   // stacked above the upgrade button
    }

    // The button follows the selection: a selected own rig building packs, a selected own packed rig unpacks.
    private void UpdatePackOffer()
    {
        _pack = null;
        _packSubject = EntityId.None;
        if (_sim is null || _orders is null || !_skirmishMode)
        {
            _packRegion.Bounds = Rectangle.Empty;
            return;
        }

        PlayerView view = _sim.Sim.ViewFor(Me);
        if (!_selectedBuilding.IsNone && _selectedBuildingType >= 0)
        {
            int progress = view.PackProgressPermille(new ActorRef(ActorKind.Building, _selectedBuilding));
            _pack = PackOffer.ForBuilding(_sim.Rules, _selectedBuildingType, progress);
            if (_pack is not null) _packSubject = _selectedBuilding;
        }
        else
        {
            foreach (UnitKey key in _selection.Units)
            {
                if (key.Kind != ActorKind.Vehicle) continue;
                int into = view.UnpackTypeOf(key.Id);
                if (into < 0) continue;
                _pack = PackOffer.ForPackedRig(_sim.Rules, into, view.PackProgressPermille(new ActorRef(ActorKind.Vehicle, key.Id)));
                if (_pack is not null) _packSubject = key.Id;
                break;
            }
        }

        _packRegion.Bounds = _pack is null ? Rectangle.Empty : PackButtonRect();
    }

    private void ActivatePack(PackOffer offer)
    {
        if (_sim is null || !offer.Enabled || _packSubject.IsNone) return;
        byte local = Me;
        if (offer.Action == PackAction.Pack)
        {
            _sim.Host.Issue(PackOffer.PackCommand(local, _packSubject));
            return;
        }

        EntityId rig = _packSubject;
        BuildingType into = _sim.Rules.Buildings[offer.UnpackType];
        _sidebar?.CancelMode();
        _unpack = new UnpackPlacement(rig, offer.UnpackType, into.FootprintW, into.FootprintH,
            topLeft => _sim.Sim.ViewFor(local).CanUnpackAt(rig, topLeft));
    }

    // K packs or unpacks (or leaves unpack placement); in placement the footprint follows the cursor, a left click on a valid site
    // sends the rig, a right click leaves.
    private void HandlePackKeyAndPlacement(InputFrame input)
    {
        if (_sim is null || _orders is null) return;
        if (input.ConsumePressed(GameAction.Pack))
        {
            if (_unpack is not null) _unpack = null;
            else if (_pack is { } offer) ActivatePack(offer);
        }

        if (_unpack is not { } placing) return;
        if (_sim.Sim.ViewFor(Me).UnpackTypeOf(placing.Rig) < 0)
        {
            _unpack = null;   // the rig died, or is no longer packed
            return;
        }

        if (!MapViewport().Bounds.Contains(input.MousePosition)) return;
        placing.Hover(Camera.CellAt(_camera.WorldFromScreen(input.MousePosition)));
        if (input.RightPressed)
        {
            _unpack = null;
            input.ConsumeRight();
        }
        else if (input.LeftPressed)
        {
            if (placing.Click(Me) is Command unpack)
            {
                _sim.Host.Issue(unpack);
                _unpack = null;
            }

            input.ConsumeLeft();   // never also select or box-drag
        }
    }

    private void DrawPackButton(SpriteBatch sb)
    {
        if (_pack is not PackOffer offer) return;
        var scale = _s.UiScale;
        Rectangle r = PackButtonRect();
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Outline(sb, _s.Pixel, r, _unpack is not null ? Color.Red : offer.Enabled ? Color.White : new Color(90, 90, 90), 2);
        BitmapFont.Draw(sb, _s.Pixel, offer.Caption, new Vector2(r.X + 8, r.Y + 4),
            offer.Enabled ? new Color(0xFF, 0xE0, 0x80) : new Color(0x90, 0x90, 0x90), scale);
        if (!offer.Enabled && r.Contains(_mouse))
        {
            int w = BitmapFont.Measure(offer.Reason, scale) + 16;
            Hud.Panel(sb, _s.Pixel, new Point(Math.Max(0, r.Right - w), r.Y - Hud.HeightOf(1, scale) - 4), new[] { offer.Reason }, scale);
        }
    }

    // The unpack footprint: green where the sim would accept it, red elsewhere.
    private void DrawUnpackGhost(SpriteBatch sb)
    {
        if (_unpack is not { HasGhost: true } p) return;
        float left = p.TopLeft.X * Camera.CellPx, top = p.TopLeft.Y * Camera.CellPx;
        Rectangle r = _camera.ScreenRect(left, top, left + p.FootprintW * Camera.CellPx, top + p.FootprintH * Camera.CellPx);
        Color c = p.Valid ? new Color(0x5E, 0xD0, 0x5A) : new Color(0xE0, 0x4A, 0x32);
        Shapes.Fill(sb, _s.Pixel, r, Shapes.Alpha(c, 90));
        Shapes.Outline(sb, _s.Pixel, r, c, 2);
    }

    // Pack / unpack progress of the local player's rigs, as a gold bar like the build progress bar.
    private void DrawPackProgress(SpriteBatch sb, SimSnapshot snapshot)
    {
        if (_sim is null || !_skirmishMode) return;
        byte local = Me;
        PlayerView view = _sim.Sim.ViewFor(local);
        foreach (BuildingView b in snapshot.Buildings)
        {
            if (b.Ghost || b.Player != local) continue;
            int permille = view.PackProgressPermille(new ActorRef(ActorKind.Building, b.Id));
            if (permille <= 0) continue;
            float left = b.Cell.X * Camera.CellPx, top = b.Cell.Y * Camera.CellPx;
            DrawProgressBar(sb, _camera.ScreenRect(left + 4, top + 4, left + b.FootprintW * Camera.CellPx - 4, top + 12), permille);
        }

        foreach (RenderUnit u in _renderUnits)
        {
            if (u.View.Player != local || u.View.Kind != UnitKind.Vehicle) continue;
            int permille = view.PackProgressPermille(new ActorRef(ActorKind.Vehicle, u.View.Id));
            if (permille > 0) DrawProgressBar(sb, _camera.ScreenRect(u.World.X - 24, u.World.Y - 38, u.World.X + 24, u.World.Y - 30), permille);
        }
    }

    private void DrawProgressBar(SpriteBatch sb, Rectangle r, int permille)
    {
        Shapes.Fill(sb, _s.Pixel, r, new Color(0, 0, 0, 190));
        Shapes.Fill(sb, _s.Pixel, new Rectangle(r.X, r.Y, PackOffer.BarFill(permille, r.Width), r.Height), new Color(255, 200, 60));
        Shapes.Outline(sb, _s.Pixel, r, new Color(90, 90, 90));
    }

    // ---- Archive (M3-18) ---------------------------------------------------------------------------------

    // Once per new simulation tick: record what the local player can see, and the upgrades researched.
    private void ObserveArchive(PlayerHud? hud)
    {
        if (_archive is null || _sim is null || hud is null) return;
        SimSnapshot snapshot = _source.Current;
        if (snapshot.Tick == _archiveTick) return;
        _archiveTick = snapshot.Tick;
        _archive.Observe(snapshot, _sim.Rules);
        _archive.ObserveResearch(_sim.Rules, hud.Upgrades);
    }

    // ---- buildings: selection for rally points ------------------------------------------------------

    // S56: true when one of your own buildings covers the cell (skirmish only, as SelectBuildingAt).
    private bool OwnBuildingAt(CellCoord cell)
    {
        if (_sim is null || !_skirmishMode) return false;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Ghost || b.Player != Me) continue;
            if (cell.X >= b.Cell.X && cell.X < b.Cell.X + b.FootprintW && cell.Y >= b.Cell.Y && cell.Y < b.Cell.Y + b.FootprintH) return true;
        }

        return false;
    }

    private void SelectBuildingAt(CellCoord cell)
    {
        ClearBuildingSelection();
        if (_sim is null || !_skirmishMode) return;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Ghost || b.Player != Me) continue;
            if (cell.X < b.Cell.X || cell.X >= b.Cell.X + b.FootprintW || cell.Y < b.Cell.Y || cell.Y >= b.Cell.Y + b.FootprintH) continue;
            _selectedBuilding = b.Id;
            _selectedBuildingProduces = _sim.Rules.Buildings[b.TypeIndex].Produces is not null;
            _selectedBuildingType = b.TypeIndex;
            FollowTabOf(b.TypeIndex);
            return;
        }
    }

    // S47 U-13 (cnc#25): selecting a production building opens the sidebar tab it feeds (Settings > Play options > Sidebar follows selection).
    private void FollowTabOf(int buildingType)
    {
        if (!_s.Settings.SidebarFollowsSelection || _sim is null || _sidebar is null) return;
        if (buildingType < 0 || buildingType >= _sim.Rules.Buildings.Count) return;
        if (TabFollow.TabFor(_sim.Rules.Buildings[buildingType].Produces) is not { } tab) return;
        if (tab == SidebarTab.Aircraft && !_sidebar.HasAircraftTab) return;
        _sidebar.SelectTab(tab);
    }

    private void ClearBuildingSelection()
    {
        _marked.Clear();   // A43-QOL-15
        _selectedBuilding = EntityId.None;
        _selectedBuildingProduces = false;
        _selectedBuildingType = -1;
    }

    private void PruneBuildingSelection()
    {
        if (_marked.Count > 0)   // A43-QOL-15: a marked building that is sold or destroyed is unmarked
            _marked.RemoveAll(id => !_source.Current.Buildings.Any(b => !b.Ghost && b.Id == id));
        if (_selectedBuilding.IsNone) return;
        foreach (BuildingView b in _source.Current.Buildings)
            if (!b.Ghost && b.Id == _selectedBuilding) return;
        ClearBuildingSelection();
    }

    private void DrawSelectedBuilding(SpriteBatch sb, SimSnapshot snapshot)
    {
        foreach (EntityId id in _marked)   // A43-QOL-15: marked buildings (gold) wait for the sell key
            foreach (BuildingView m in snapshot.Buildings)
            {
                if (m.Ghost || m.Id != id) continue;
                float ml = m.Cell.X * Camera.CellPx, mt = m.Cell.Y * Camera.CellPx;
                Shapes.Outline(sb, _s.Pixel, _camera.ScreenRect(ml, mt, ml + m.FootprintW * Camera.CellPx, mt + m.FootprintH * Camera.CellPx), new Color(0xF0, 0xB0, 0x40), 2);
            }

        if (_selectedBuilding.IsNone) return;
        foreach (BuildingView b in snapshot.Buildings)
        {
            if (b.Ghost || b.Id != _selectedBuilding) continue;
            float left = b.Cell.X * Camera.CellPx, top = b.Cell.Y * Camera.CellPx;
            Rectangle r = _camera.ScreenRect(left, top, left + b.FootprintW * Camera.CellPx, top + b.FootprintH * Camera.CellPx);
            Shapes.Outline(sb, _s.Pixel, r, Color.White, 2);
            if (_overlays.Ranges && _sim is not null) RangeOverlay.DrawBuilding(sb, _s.Pixel, _camera, _sim.Rules, b);   // M13-15: a selected defence shows its range
            // O4: a selected production building shows its rally flag and a line to it
            if (_sim is not null && _sim.Rules.Buildings[b.TypeIndex].Produces is { } lane
                && _sim.Sim.Production.RallyCell(Me, lane) is { } rally)
            {
                OrderFeedback.DrawRally(sb, _s.Pixel, _camera, new Vector2(left + b.FootprintW * Camera.CellPx / 2f, top + b.FootprintH * Camera.CellPx / 2f), rally);
            }
        }
    }

    // M13-15: for each selected own unit with queued waypoints, a thin line from the unit through them and a small marker on each
    // (green for a move, red for an attack-move). Reads the sim's own queue, so only the local player's selected units ever show one.
    private void DrawQueuedPaths(SpriteBatch sb)
    {
        if (_sim is null || _selection.Count == 0) return;
        foreach (UnitKey unit in _selection.Units)
        {
            var actor = new ActorRef(unit.Kind, unit.Id);
            if (_sim.Sim.WaypointCountOf(actor) == 0 || !_sim.TryGetPosition(unit, out LeptonCoord at)) continue;
            OrderFeedback.DrawWaypointPath(sb, _s.Pixel, _camera, Camera.WorldFromLepton(at), _sim.Sim.WaypointsOf(actor));
        }
    }

    // ---- A43 QoL: pause plan, pings, repair all, sell several --------------------------------------

    // QOL-08: single-player pause already holds every issued command until the first tick after unpause (SimHost.Issue stamps ExecTick = Tick + 1
    // and nothing steps while paused); this only reads that queue so the screen can show it. A LAN game has its own pause and no local queue.
    private void UpdatePausedOrders()
    {
        if (_sim is { Paused: true } && _lan is null && !_spectatorMode) _pausedOrders = PausedOrders.Collect(_sim.Host.Pending, Me);
        else if (_pausedOrders.Count > 0) _pausedOrders = new List<PausedOrder>();
    }

    private void DrawPausedPlan(SpriteBatch sb)
    {
        if (_sim is not { Paused: true } || _lan is not null || _spectatorMode) return;
        Rectangle view = MapViewport().Bounds;
        Shapes.Fill(sb, _s.Pixel, view, new Color(20, 30, 70, 46));   // a cool tint: the game is held, orders are being planned
        var one = new List<(CellCoord Cell, bool AttackMove)>(1) { default };
        foreach (PausedOrder o in _pausedOrders)
        {
            if (!_sim.TryGetPosition(new UnitKey(o.SubjectKind, o.Subject), out LeptonCoord at)) continue;
            CellCoord to = o.Cell;
            if (!o.Target.IsNone)
            {
                if (o.TargetKind is not (ActorKind.Vehicle or ActorKind.Infantry) || !_sim.TryGetPosition(new UnitKey(o.TargetKind, o.Target), out LeptonCoord there)) continue;
                to = there.ToCell();
            }

            one[0] = (to, o.Attack);
            OrderFeedback.DrawWaypointPath(sb, _s.Pixel, _camera, Camera.WorldFromLepton(at), one);
        }
    }

    // QOL-09: Alt + click on the map or the minimap. LAN: a team message that comes back through OnPingReceived; solo: a marker for yourself.
    private void PingAt(CellCoord cell)
    {
        if (_sim is null || _spectatorMode || !_sim.Map.Contains(cell)) return;
        if (_lan is not null) _lan.SendPing(cell);
        else _pings.Add(cell, Me, _nowMs);
    }

    private void OnPingReceived(int player, CellCoord cell)
    {
        if (_sim is null || !_sim.Map.Contains(cell)) return;
        _pings.Add(cell, player, _nowMs);
        if (player != Me) Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitReady, LeptonCoord.CenterOf(cell));
    }

    // world = true: the rings on the map; false: the dots on the minimap (drawn after the sidebar so the panel does not cover them)
    private void DrawPings(SpriteBatch sb, SimSnapshot snapshot, bool world)
    {
        _pings.Prune(_nowMs);
        if (_pings.Pings.Count == 0) return;
        MinimapMath? mini = world || _sidebar is null or { Hidden: true } ? null : MinimapMath.Fit(_sidebar.Layout.Minimap, snapshot.MapWidth, snapshot.MapHeight);
        foreach (MapPing p in _pings.Pings)
        {
            Color c = p.Player == Me ? new Color(0xF0, 0xD0, 0x40) : new Color(0x60, 0xD0, 0xF0);
            float age = PingBoard.Age(p, _nowMs);
            float pulse = (_nowMs - p.StartMs) / 1000f % 1f;
            byte fade = (byte)(255 * (1f - age * 0.5f));
            if (world)
            {
                Vector2 at = _camera.ScreenFromWorld(Camera.CentreOf(p.Cell));
                float r = (14f + 22f * pulse) * Math.Max(1f, _camera.Zoom);
                Shapes.Circle(sb, _s.Pixel, at, r, Shapes.Alpha(c, (byte)(fade * (1f - pulse))), 3, 28);
                Shapes.Circle(sb, _s.Pixel, at, 9f * Math.Max(1f, _camera.Zoom), Shapes.Alpha(c, fade), 3, 20);
                Shapes.Line(sb, _s.Pixel, at + new Vector2(0, -34), at + new Vector2(0, -10), Shapes.Alpha(c, fade), 3);
            }

            if (mini is { Image.IsEmpty: false } m)
            {
                Vector2 mp = m.PointFromCell(new Vector2(p.Cell.X + 0.5f, p.Cell.Y + 0.5f));
                Shapes.Circle(sb, _s.Pixel, mp, 3f + 8f * pulse, Shapes.Alpha(c, (byte)(fade * (1f - pulse))), 2, 24);
                Shapes.Circle(sb, _s.Pixel, mp, 3f, Shapes.Alpha(c, fade), 2, 24);
            }
        }
    }

    private int HealthOfBuilding(EntityId id)
    {
        foreach (BuildingView b in _source.Current.Buildings)
            if (b.Id == id) return b.Health;
        return 0;
    }

    // QOL-15: Shift + click on an own building marks (or unmarks) it for the sell key.
    private readonly TapTracker<EntityId> _buildingTap = new();

    private bool RallyTypeMatches(EntityId id)
    {
        foreach (BuildingView b in _source.Current.Buildings)
            if (b.Id == id) return !b.Ghost && b.Player == Me && b.TypeIndex == _selectedBuildingType;
        return false;
    }

    // S47 cnc#7 for buildings: a double-click on an own building marks every other own building of the same type that is on screen
    // (the marks are the ones Shift + click makes: sell key, structure groups and, now, the rally point).
    private void MarkSameTypeOnScreen()
    {
        if (_sim is null || !_skirmishMode || _spectatorMode || _selectedBuildingType < 0) return;
        Viewport map = MapViewport();
        Vector2 topLeft = _camera.WorldFromScreen(new Point(0, 0));
        Vector2 bottomRight = _camera.WorldFromScreen(new Point(map.Width, map.Height));
        foreach (EntityId id in BuildingMarks.SameTypeOnScreen(_source.Current.Buildings, Me, _selectedBuildingType, _selectedBuilding, topLeft, bottomRight)) _marked.Add(id);
    }

    private void ToggleMark(CellCoord cell)
    {
        if (_sim is null || !_skirmishMode || _spectatorMode) return;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Ghost || b.Player != Me) continue;
            if (cell.X < b.Cell.X || cell.X >= b.Cell.X + b.FootprintW || cell.Y < b.Cell.Y || cell.Y >= b.Cell.Y + b.FootprintH) continue;
            if (!_marked.Remove(b.Id)) _marked.Add(b.Id);
            return;
        }
    }

    private void HandleBulkKeys(InputFrame input, bool typing)
    {
        if (_sim is null || !_skirmishMode || _spectatorMode || typing) return;
        if (_lan is null) _bulk.Observe(_source.Current.Buildings, _sim.Rules, Me, _sim.Tick);
        if (input.ConsumePressed(GameAction.RepairAll))
        {
            // QOL-15: one ordinary Repair command per damaged own building that is not already repairing
            List<BuildingView> targets = _bulk.RepairTargets(_source.Current.Buildings, _sim.Rules, Me);
            foreach (BuildingView b in targets) _sim.Host.Issue(SidebarCommands.Repair(Me, b.Id));
            _bulk.Started(targets);
            _toast.Show(targets.Count == 0 ? QolText.NothingToRepair : QolText.RepairsStarted(targets.Count), _nowMs);
        }

        if (input.ConsumePressed(GameAction.SellMarked))
        {
            var targets = new List<EntityId>(_marked);
            if (!_selectedBuilding.IsNone && !targets.Contains(_selectedBuilding)) targets.Add(_selectedBuilding);
            if (targets.Count == 0)
            {
                _toast.Show(QolText.NothingToSell, _nowMs);
                return;
            }

            // S67 #90: a building the mission keeps (sell = false) is left out; if nothing else is left, say why
            bool refusedAny = false;
            if (_missionGame is { } mg)
            {
                List<EntityId> refused = mg.RefusedSales(targets).ToList();
                refusedAny = refused.Count > 0;
                targets.RemoveAll(refused.Contains);
                if (targets.Count == 0)
                {
                    _toast.Show(SellRefusedText, _nowMs);
                    return;
                }
            }

            targets.Sort((x, y) => x.Index.CompareTo(y.Index));
            if (_sellConfirm.Click(targets[0], _nowMs))   // the same two-press rule as the card's Sell button
            {
                foreach (EntityId id in targets) _sim.Host.Issue(SidebarCommands.Sell(Me, id));
                _marked.Clear();
                if (refusedAny) _toast.Show(SellRefusedText, _nowMs);
            }
            else _toast.Show(QolText.SellPrompt(targets.Count), _nowMs);
        }
    }

    // QOL-10: a thin line from each selected unit to its attack target (red) or move destination (green); Settings > Order lines.
    private void DrawOrderLines(SpriteBatch sb)
    {
        if (_sim is null || !_s.Settings.ShowOrderLines || _spectatorMode || _selection.Count == 0) return;
        foreach (UnitKey unit in _selection.Units)
        {
            var actor = new ActorRef(unit.Kind, unit.Id);
            if (!_sim.TryGetPosition(unit, out LeptonCoord at) || !_sim.Sim.TryOrderPoint(actor, out LeptonCoord to, out bool attack)) continue;
            OrderFeedback.DrawOrderLine(sb, _s.Pixel, _camera, Camera.WorldFromLepton(at), Camera.WorldFromLepton(to), attack);
        }
    }

    // ---- skirmish layout and result -------------------------------------------------------------------

    // The part of the window the map is shown in: all of it, or what the sidebar leaves.
    private Viewport MapViewport()
    {
        Viewport v = _s.Viewport;
        if (_sidebar is null) return v;
        return new Viewport(0, 0, Math.Max(1, _sidebar.Layout.MapView.Width), v.Height);
    }

    // ---- M11-10c selection toolkit: control groups (UI state, not saved), select-all-army, double-tap timing ----
    private readonly ControlGroups _groups = new();
    private readonly TapTracker<int> _groupTap = new();
    private readonly TapTracker<UnitKey> _clickTap = new();
    private long _nowMs;
    private static readonly GameAction[] GroupActions =
    {
        GameAction.Group1, GameAction.Group2, GameAction.Group3, GameAction.Group4, GameAction.Group5,
        GameAction.Group6, GameAction.Group7, GameAction.Group8, GameAction.Group9,
    };

    private static bool ShiftHeld(InputFrame input) => input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift);

    private static bool CtrlHeld(InputFrame input) => input.IsDown(Keys.LeftControl) || input.IsDown(Keys.RightControl);

    // The select-all-army key, then 1..9 (recall; twice quickly centres the view), Ctrl+n (set), Shift+n (add the selection).
    private void HandleSelectionKeys(InputFrame input)
    {
        if (_spectatorMode || _sim is null) return;
        if (input.ConsumePressed(GameAction.SelectAll))
        {
            SimRules rules = _sim.Rules;
            List<UnitKey> army = Selection.Army(_renderUnits, Me, unit => Selection.IsCombatUnit(rules, unit)).ToList();
            if (army.Count == 0) _toast.Show(SelectionFeedbackText.NoArmy(), _nowMs);   // U-02: say so and keep the selection, rather than clearing it silently
            else
            {
                _selection.Replace(army);
                ClearBuildingSelection();
                if (_selection.Count > 0) Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
            }
        }

        if (input.ConsumePressed(GameAction.SelectTypeMapWide) && _selection.Count > 0)   // QOL-02
        {
            SelectMapWide(Selection.SameTypeAnywhere(_renderUnits, Me, _selection.Units[0]).ToList(), input);
        }

        if (input.ConsumePressed(GameAction.SelectVehicles)) SelectMapWide(Selection.Army(_renderUnits, Me, v => v.Kind == UnitKind.Vehicle && IsFighter(v)).ToList(), input);   // QOL-11
        if (input.ConsumePressed(GameAction.SelectInfantry)) SelectMapWide(Selection.Army(_renderUnits, Me, v => v.Kind == UnitKind.Infantry && IsFighter(v)).ToList(), input);   // QOL-11
        if (input.ConsumePressed(GameAction.CycleProductionBuilding)) CycleProduction();   // QOL-05
        if (input.ConsumePressed(GameAction.SelectNextUnit)) StepUnit(ShiftHeld(input));   // S58 U-13
        if (input.ConsumePressed(GameAction.SelectArmyOnScreen))   // S58 U-13
        {
            Viewport view = MapViewport();
            List<UnitKey> inView = Selection.ArmyInside(_renderUnits, _camera.WorldFromScreen(new Point(0, 0)), _camera.WorldFromScreen(new Point(view.Width, view.Height)), Me, IsFighter).ToList();
            if (inView.Count == 0) _toast.Show(UiText.Get(UiText.NoArmyOnScreen), _nowMs);   // say so and keep the selection
            else SelectMapWide(inView, input);   // Shift adds, as for the map-wide selects
        }
        if (input.ConsumePressed(GameAction.CycleSubtype) && _selection.Count > 1) CycleSubtype(ShiftHeld(input));   // S47 cnc#9
        if (input.ConsumePressed(GameAction.AutoTypeGroups))   // QOL-17
        {
            _groups.AutoByType = !_groups.AutoByType;
            _toast.Show(UiText.Format(UiText.AutoTypeGroupsToast, "state", _groups.AutoByType ? "on" : "off"), _nowMs);
        }

        for (int i = 0; i < GroupActions.Length; i++)
        {
            if (!input.ConsumePressed(GroupActions[i])) continue;
            int number = i + 1;
            var structures = new List<EntityId>();   // U-05: the selected building plus the Shift-marked ones
            if (!_selectedBuilding.IsNone) structures.Add(_selectedBuilding);
            foreach (EntityId marked in _marked) if (!structures.Contains(marked)) structures.Add(marked);
            GroupPress press = _groups.Press(number, CtrlHeld(input), ShiftHeld(input), _selection.Units, structures);   // S18 GAMEUI-07: an empty selection keeps the group
            if (press is GroupPress.Set)
            {
                _groupTap.Reset();
                int setCount = _groups.Members(number).Count;   // U-02: the toast says what the group now holds
                if (setCount == 0) setCount = _groups.Structures(number).Count;
                _toast.Show(SelectionFeedbackText.GroupSet(number, setCount), _nowMs);
            }

            if (press is GroupPress.None or GroupPress.Set or GroupPress.Added) continue;
            bool twice = _groupTap.Tap(number, _nowMs);
            if (press == GroupPress.RecallStructures)
            {
                RecallStructures(_groups.Structures(number).ToList(), twice);
                continue;
            }

            IReadOnlyList<UnitKey> members = _groups.Members(number);
            if (_groups.AutoByType) members = Selection.OfTypesOf(members, _renderUnits, Me).ToList();   // QOL-17: every unit of the group's types
            _selection.Replace(Selection.WithoutCarried(members, _renderUnits));   // S19 D-205: carried members stay in the group but are not selected
            ClearBuildingSelection();
            Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
            if (ControlGroups.RecallCentres(_s.Settings.GroupRecallCentres, twice) && GroupCentre(members) is { } centre) CentreCameraOn(centre);   // S58: Settings > Group key centres the view
        }
    }

    // U-05: recalling a structure group selects its first building (production tabs, rally right-click and so on work as for a click) and marks the rest.
    private void RecallStructures(List<EntityId> ids, bool twice)
    {
        if (_sim is null) return;
        BuildingView? first = null;
        foreach (EntityId id in ids)
        {
            foreach (BuildingView b in _source.Current.Buildings)
            {
                if (b.Ghost || b.Id != id || b.Player != Me) continue;
                first ??= b;
                break;
            }
        }

        if (first is not { } f) return;
        _selection.Clear();
        ClearBuildingSelection();
        _selectedBuilding = f.Id;
        _selectedBuildingProduces = _sim.Rules.Buildings[f.TypeIndex].Produces is not null;
        _selectedBuildingType = f.TypeIndex;
        FollowTabOf(f.TypeIndex);
        foreach (EntityId id in ids) if (id != f.Id) _marked.Add(id);
        Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
        if (ControlGroups.RecallCentres(_s.Settings.GroupRecallCentres, twice)) CentreOnSelection();
    }

    // S58 U-13 (classic "next unit"): select the next (Shift: previous) own unit and centre the view on it.
    private void StepUnit(bool backwards)
    {
        if (UnitStepper.Step(_renderUnits, Me, _selection.Units, backwards) is not { } next)
        {
            _toast.Show(UiText.Get(UiText.NoUnitToStep), _nowMs);
            return;
        }

        _selection.Replace(new[] { next });
        ClearBuildingSelection();
        Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
        CentreOnSelection();
    }

    // QOL-03 / QOL-11: a combat unit by the rules (harvesters, builders, engineers and salvagers are not).
    private bool IsFighter(UnitView v) => _sim is not null && Selection.IsCombatUnit(_sim.Rules, v);

    // QOL-02 / QOL-11: a map-wide select replaces the selection, or joins it with Shift; the building selection goes.
    private void SelectMapWide(IReadOnlyList<UnitKey> keys, InputFrame input)
    {
        _selection.Apply(keys, ShiftHeld(input));
        ClearBuildingSelection();
        if (_selection.Count > 0) Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
    }

    private Vector2? GroupCentre(IReadOnlyList<UnitKey> members)
    {
        Vector2 sum = Vector2.Zero;
        int n = 0;
        foreach (RenderUnit unit in _renderUnits)
        {
            if (!members.Contains(UnitKey.Of(unit.View))) continue;
            sum += unit.World;
            n++;
        }

        return n == 0 ? null : sum / n;
    }

    private Rts.Game.Ui.Alerts.AlertController? _alertsBacking;   // M11-10d
    private readonly Rts.Game.Ui.Alerts.SurrenderWatch _surrenders = new();   // S74 (D-456)
    private Rts.Game.Ui.Alerts.AlertController _alerts => _alertsBacking ??= new Rts.Game.Ui.Alerts.AlertController(u => u.Kind == UnitKind.Vehicle && _sim is not null && _sim.Rules.Vehicles[u.TypeIndex].HarvestCapacity > 0,
        p => _sim is not null && _sim.Sim.RelationOf(Me, p) == Rts.Sim.Core.Relation.Enemy);   // S47 cnc#33
    private readonly Vector2?[] _bookmarks = new Vector2?[4];   // M11-02: camera bookmarks F6, F7, F8, F12 (Ctrl+key stores, key recalls)

    // Home centres on the player's base; Ctrl+F6, F7, F8, F12 store the view centre, the same keys recall it.
    private void HandleCameraKeys(InputFrame input)
    {
        if (_sim is null) return;
        if (input.ConsumePressed(GameAction.CentreBase)) CentreCameraOnOwnBase(ShiftHeld(input));   // S57 cnc#2 (follow-up): Shift + Home steps back
        if (input.ConsumePressed(GameAction.CentreOnSelection)) CentreOnSelection();   // QOL-05
        JumpToEdgeKeys(input);   // S56 cnc#4
        if (input.ConsumePressed(GameAction.EdgeScrollToggle))   // S58 U-13
            _toast.Show(UiText.Format(UiText.EdgeScrollToast, "state", _edgeSwitch.Toggle() ? "on" : "off"), _nowMs);
        if (input.ConsumePressed(GameAction.CameraFollow))   // S56
            _toast.Show(UiText.Get(_follow.Toggle() ? UiText.FollowOn : UiText.FollowOff), _nowMs);
        if (input.ConsumePressed(GameAction.CameraBack) && _cameraBack.Back() is { } backTo)   // S56 modern C2
        {
            _glideTarget = null;
            _camera.MoveTo(backTo);
        }

        if (input.ConsumePressed(GameAction.ZoomIn)) ZoomByKey(1);    // S47 cnc#3: the wheel's job for a touchpad, about the middle of the map view
        if (input.ConsumePressed(GameAction.ZoomOut)) ZoomByKey(-1);
        if (input.ConsumePressed(GameAction.ZoomReset))   // S57 cnc#3 (follow-up): Alt + Z, back to Settings > Play options > Start zoom
            _camera.SetZoomPercent(_s.Settings.StartZoomPercent, (_sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height)).Center);
        if (input.ConsumePressed(GameAction.LastAlert) && _alerts.JumpTarget(_source.Current.Tick) is { } alertAt) CentreCameraOn(alertAt);   // M11-10d
        bool ctrl = input.IsDown(Keys.LeftControl) || input.IsDown(Keys.RightControl);
        GameAction[] keys = { GameAction.Bookmark1, GameAction.Bookmark2, GameAction.Bookmark3, GameAction.Bookmark4 };
        for (int i = 0; i < keys.Length; i++)
        {
            if (!input.ConsumePressed(keys[i])) continue;
            Viewport map = MapViewport();
            if (ctrl) _bookmarks[i] = _camera.WorldFromScreen(new Point(map.Width / 2, map.Height / 2));
            else if (_bookmarks[i] is { } at) CentreCameraOn(at);
        }
    }

    // S56: Settings > Play options > Double-click speed applies to every double-click and double-tap in play.
    private void ApplyDoubleClickSpeed()
    {
        long window = _s.Settings.DoubleClickMs;
        _buildingTap.Window = window;
        _groupTap.Window = window;
        _clickTap.Window = window;
    }

    // S56 cnc#4: Alt + an arrow key puts the view flush with that edge of the map.
    private void JumpToEdgeKeys(InputFrame input)
    {
        int dx = 0, dy = 0;
        if (input.ConsumePressed(GameAction.JumpEdgeLeft)) dx = -1;
        if (input.ConsumePressed(GameAction.JumpEdgeRight)) dx = 1;
        if (input.ConsumePressed(GameAction.JumpEdgeUp)) dy = -1;
        if (input.ConsumePressed(GameAction.JumpEdgeDown)) dy = 1;
        if (dx == 0 && dy == 0) return;
        Viewport map = MapViewport();
        SimSnapshot snap = _source.Current;
        Vector2 from = _camera.Position;
        _camera.MoveTo(CameraEdgeJump.Jump(from, dx, dy, snap.MapWidth, snap.MapHeight, new Vector2(map.Width, map.Height) / _camera.Zoom));
        _cameraBack.Jumped(from, _camera.Position);
    }

    // QOL-05: the centre of the selected units, or of the selected building when no unit is selected.
    private readonly SubtypeCycle _subtypes = new();
    private readonly BankReminder _bankReminder = new();   // S57 modern F3

    private void CycleSubtype(bool backwards)
    {
        var types = new Dictionary<UnitKey, (UnitKind, int)>();
        foreach (RenderUnit u in _renderUnits) types[UnitKey.Of(u.View)] = (u.View.Kind, u.View.TypeIndex);
        IReadOnlyList<UnitKey>? next = _subtypes.Next(_selection.Units, k => types.TryGetValue(k, out (UnitKind, int) t) ? t : null, backwards);
        if (next is null) return;
        _selection.Replace(next);
        Audio.AudioBootstrap.Director?.Notify(Audio.AudioEventKind.UnitSelect);
    }

    private void ZoomByKey(int steps)
    {
        Rectangle view = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
        _camera.ZoomBy(steps, view.Center);
    }

    private void CentreOnSelection()
    {
        if (_sim is null) return;
        if (_selection.Count > 0)
        {
            if (GroupCentre(_selection.Units) is { } c) CentreCameraOn(c);
            return;
        }

        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Id != _selectedBuilding) continue;
            CentreCameraOn(new Vector2((b.Cell.X + b.FootprintW / 2f) * Camera.CellPx, (b.Cell.Y + b.FootprintH / 2f) * Camera.CellPx));
            return;
        }
    }

    private int _lastBase = -1;

    private void CentreCameraOnOwnBase(bool back = false)
    {
        if (_sim is null) return;
        Vector2? centre = null;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Player != Me) continue;
            centre = new Vector2((b.Cell.X + b.FootprintW / 2f) * Camera.CellPx, (b.Cell.Y + b.FootprintH / 2f) * Camera.CellPx);
            break;
        }

        // S47 cnc#2: with more than one Construction Yard, Home steps from base to base.
        var yards = new List<Vector2>();
        int yardType = _sim.Rules.ResolveStartKit(_sim.Sim.Setup.FactionOf(Me)).Conyard;
        if (yardType >= 0)
            foreach (BuildingView b in _source.Current.Buildings)
                if (b.Player == Me && !b.Ghost && b.TypeIndex == yardType)
                    yards.Add(new Vector2((b.Cell.X + b.FootprintW / 2f) * Camera.CellPx, (b.Cell.Y + b.FootprintH / 2f) * Camera.CellPx));
        Rectangle view = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
        int at = back ? BaseCycle.Previous(yards, _camera.WorldFromScreen(view.Center), _lastBase) : BaseCycle.Next(yards, _camera.WorldFromScreen(view.Center), _lastBase);
        _lastBase = at;
        if (at >= 0) centre = yards[at];

        centre ??= Camera.CentreOf(_sim.Map.StartPositions[Me]);
        CentreCameraOn(centre.Value);
    }

    // ---- M9-07 / M9-08 / M9-10: the LAN match ----

    // The lockstep steps the sim on the game time; the network is pumped every frame, also while a menu is open over the match.
    private void PumpLan() => _lan!.Update(_s.NetMicros());   // M9-14: the clock the lobby polled the transport on, not the game time

    // The overlay's buttons (Drop, Resume, the desync and host-left choices). True when this screen is leaving.
    private bool HandleLanOverlay(InputFrame input)
    {
        Rectangle mapView = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
        if (_lanOverlay!.Update(input, _lan!, mapView, _s.UiScale) is not { } action) return false;
        switch (action.Kind)
        {
            case LanOverlayActionKind.Drop: _lan!.Drop(action.Peer); break;
            case LanOverlayActionKind.Resume: _lan!.RequestResume(); break;
            case LanOverlayActionKind.Resync: _lan!.ResyncFromHost(); break;
            case LanOverlayActionKind.Continue: _lan!.ContinueAfterDesync(); break;
            case LanOverlayActionKind.EndMatch:
            case LanOverlayActionKind.BackToMenu:
                GameFlow.QuitToMenu(_s);
                return true;
            case LanOverlayActionKind.ContinueAgainstAi:
                ContinueAgainstAi();
                return true;
        }
        return false;
    }

    // C-04-04 (design 24 §3.9): the co-op host's Retry after a loss: the same mission with the same setup for both peers; both go to the briefing.
    private void RetryCoop()
    {
        LanMatchSetup setup;
        try { setup = _lan!.Retry(); }
        catch (InvalidOperationException) { return; }
        GameFlow.Restart(_s, () => Rts.Game.Lan.CoopFlow.BriefingFor(_s, setup));
    }

    // C-04-04: a guest whose co-op mission was lost and whose host chose Retry goes back to the briefing. True when this screen is being replaced.
    private bool TakeCoopRetry()
    {
        if (_lan is not { RetryOffer: not null } lan) return false;
        if (lan.AcceptRetry() is not { } setup) return false;
        _s.Screens.Post(() => ReplaceSelf(Rts.Game.Lan.CoopFlow.BriefingFor(_s, setup)));
        return true;
    }

    // Q-M9-j: an ordinary skirmish save of the last stepped tick, the other sides played by AIs, loaded as a normal skirmish.
    private void ContinueAgainstAi()
    {
        LoadedGame loaded;
        try
        {
            string path = _lan!.WriteContinueSave(new SaveCatalog(_s.SaveRoot ?? SaveCatalog.DefaultRoot));
            loaded = GameLoader.Load(path, _s.RulesDir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException || ScreenGuard.IsDataError(e))
        {
            _s.Screens.Push(new LanCover(new NoticeScreen(_s, LanText.ContinueAgainstAi, LanText.ContinueFailed.Replace("{reason}", e.Message))));
            return;
        }
        _s.Screens.Post(() =>
        {
            try { ReplaceSelf(CreateFromSave(_s, loaded, null)); }
            catch (Exception e) when (ScreenGuard.IsDataError(e))
            {
                _s.Screens.ReplaceAll(new MainMenuScreen(_s));
                _s.Screens.Push(new NoticeScreen(_s, "Cannot load", ScreenGuard.Describe(e)));
            }
        });
    }

    // A resync replaced the session's simulation: rebuild this screen around it (the session, its replay and its transport live on).
    private void OnLanSourceReplaced()
    {
        if (_lan is null || _lanHandoff) return;
        _lanHandoff = true;
        LanSession session = _lan;
        _s.Screens.Post(() => ReplaceSelf(CreateLan(_s, session)));
    }

    // Pops the screens over this one and this one, then pushes the next.
    private void ReplaceSelf(IScreen next)
    {
        while (_s.Screens.Count > 0 && _s.Screens.Screens.Contains(this) && !ReferenceEquals(_s.Screens.Top, this)) _s.Screens.Pop();
        if (ReferenceEquals(_s.Screens.Top, this)) _s.Screens.Pop();
        _s.Screens.Push(next);
    }

    // The spectator speed keys do nothing in LAN (speed is fixed at 1x).
    private static void ConsumeSpectatorSpeedKeys(InputFrame input)
    {
        input.ConsumePressed(GameAction.SpecSpeed1);
        input.ConsumePressed(GameAction.SpecSpeed2);
        input.ConsumePressed(GameAction.SpecSpeed4);
        input.ConsumePressed(GameAction.SpecSpeed8);
    }

    // Where the LAN chat list sits: bottom left of the map, where the commander chat sits in a skirmish.
    private Point LanChatAnchor() => new(8, _s.Viewport.Height - Hud.HeightOf(1, _s.UiScale) - 12);

    /// <summary>Centres the map view on a world point, clamped to the map (the same move as the start view).</summary>
    private void CentreCameraOn(Vector2 centre, bool jump = true)
    {
        Vector2 before = _camera.Position;
        int mapWidth = _s.Viewport.Width - SidebarLayout.WidthFor(_s.Viewport.Width, _s.UiFactor);
        Vector2 size = new Vector2(Math.Max(1, mapWidth), _s.Viewport.Height) / _camera.Zoom;
        Vector2 target = centre - size / 2f;
        _camera.PanScreen((target - _camera.WorldFromScreen(Point.Zero)) * _camera.Zoom);
        _camera.Clamp(_source.Current.MapWidth, _source.Current.MapHeight, new Viewport(0, 0, Math.Max(1, mapWidth), _s.Viewport.Height));
        if (!jump) return;   // S56: following the selection is not a jump (no history, no glide)
        if (_source.Current.Tick > 20) _cameraBack.Jumped(before, _camera.Position);   // S56 modern C2
        if (_s.Settings.SmoothCamera && _source.Current.Tick > 20 && before != _camera.Position)   // S56 modern C3: glide there instead of snapping
        {
            _glideTarget = _camera.Position;
            _camera.MoveTo(before);
        }
        else _glideTarget = null;
    }

    private readonly CameraFollow _follow = new();   // S56
    private readonly CameraBack _cameraBack = new();   // S56 modern C2
    private Vector2? _glideTarget;   // S56: where a smooth camera jump is heading

    // M10-19: a finished skirmish against the AI counts toward the profile records (not spectating, not a mission, not the sandbox).
    private void RecordSkirmishResult()
    {
        if (_sim is null || !_skirmishMode || _spectatorMode || Skirmish is null || _mission is not null) return;
        byte local = Me;
        bool won = GameOverHeadline() == "Victory";
        MatchTimeline? timeline = _sampler.Timeline;
        int column = timeline?.ColumnOf(local) ?? -1;
        int army = column >= 0 ? timeline!.PeakArmy(column) : 0;
        // the local player's faction: player 0's in a new skirmish, the peer's own in a game continued from a LAN match
        Faction faction = local < Skirmish.PlayerCount ? Skirmish.Slots[Skirmish.PlayerSlots[local]].Faction : Skirmish.PlayerFaction;
        Profile.ProfileRecorder.RecordSkirmish(Profile.ProfileRecorder.PathFor(_s), faction, Skirmish.AiTier, won, _sim.Sim.Tick, army);
    }

    private string GameOverHeadline()
    {
        if (_sim is null) return GameOverScreen.Headline(false, -1, 0);
        if (_spectatorMode) return GameOverScreen.SpectatorHeadline(_sim.Sim.WinningTeam);
        if (_missionGame is { } mg) return GameOverScreen.Headline(!mg.LocalWon, mg.LocalWon ? 0 : -1, 0);   // S18 MIS-01
        if (_lan is { IsMission: true } lanMission) return GameOverScreen.Headline(!lanMission.LocalWon, lanMission.LocalWon ? 0 : -1, 0);   // C-04-03
        byte local = Me;
        return GameOverScreen.Headline(_sim.Sim.HudFor(local).Defeated, _sim.Sim.WinningTeam, _sim.Sim.Setup.TeamOf(local));
    }

    private Rectangle? DragRectangle()
    {
        if (!_dragging || _dragStart is not Point start) return null;
        int left = Math.Min(start.X, _mouse.X);
        int top = Math.Min(start.Y, _mouse.Y);
        int right = Math.Max(start.X, _mouse.X);
        int bottom = Math.Max(start.Y, _mouse.Y);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    private List<string> HudLines(SimSnapshot snapshot)
    {
        var lines = new List<string>();
        bool debugMode = GameKeys.DebugKeysAllowed(_skirmishMode);
        if (_s.Settings.ShowDiagnostics)
            lines.Add($"tick {snapshot.Tick}  hash {snapshot.StateHash:x16}  fps {_s.Fps}  zoom {_camera.ZoomLabel}");
        if (_skirmishMode && !_spectatorMode && _sim is not null)
            lines.Add(EconomyReadout.Line(_income.IncomePerMinute(Me), _harvestersWorking, _harvestersTotal));   // QOL-04
        if (_sim is not null && _s.Settings.ShowMatchClock) lines.Add(MatchClock.Format(snapshot.Tick));   // QOL-18: elapsed game time
        if (_sim is not null && !_spectatorMode && _s.Settings.ShowKillLine) lines.Add(KillLine.Format(_sim.Sim.StatsOf(Me)));   // S58 U-13: Settings > More play options > Kills line
        if (_sim is not null && !_spectatorMode && _skirmishMode && _sim.Sim.NoRebuildSecondsLeft(Me) is > 0 and int clock)
            lines.Add(UiText.Format(UiText.NoRebuildCountdown, "time", MatchClock.Format(clock * Rts.Sim.Core.SimConstants.TicksPerSecond)));   // PT-47 (D-426)
        if (_sim is { Paused: true }) lines.Add(debugMode ? "PAUSED (. = step)" : "PAUSED");
        if (_sim is { Paused: true } && _pausedOrders.Count > 0) lines.Add(QolText.OrdersHeld(_pausedOrders.Count));   // A43-QOL-08
        else if (SpeedAllowed && _sim is { } speedSim && speedSim.SpeedPercent != GameSpeed.Normal)
            lines.Add(UiText.Format(UiText.SpeedHud, "speed", GameSpeed.Label(speedSim.SpeedPercent)));   // M13-15

        if (_orders is { DeployArmed: true }) lines.Add($"DEPLOY: right-click the cell to dig at ({KeyNames.Of(GameKeys.Active.Get(GameAction.Deploy))} cancels)");
        if (_unpack is not null) lines.Add(LeftBehindText.Placeholder(LeftBehindText.UnpackPlacementKey));

        if (_sim is not null && _orders is not null && !_skirmishMode) // unit counts of both sides would show the fogged enemy
        {
            int p0 = _sim.AliveUnits(0).Count;
            int p1 = _sim.AliveUnits(1).Count;
            string viewer = _sim.Viewer < 0 ? "omniscient" : _sim.Viewer.ToString();
            string order = _orders.AttackMoveArmed ? "  ATTACK-MOVE" : "";
            lines.Add($"p0 {p0} p1 {p1}  selected {_selection.Count}  [{_overlays.Describe()}]  viewer {viewer}{order}");
        }

        return lines;
    }

    // QOL-06: the unit or building under the mouse, once the mouse has rested on it for the dwell time. Only the viewer's own snapshot is
    // read (fog already applied), so an enemy shows only while it is visible and a building only as its last-seen image otherwise.
    private void UpdateHover(InputFrame input)
    {
        _hoverLines = null;
        SimSnapshot snap = _source.Current;
        bool shown = _sim is not null && snap.Viewer >= 0 && !_spectatorMode && !_gameOverShown && !_hudHidden && !_dragging
            && _console is not { IsOpen: true } && MapViewport().Bounds.Contains(_mouse)
            && !(_card is { Visible: true } && _card.HitTest(_mouse)) && !_hudRegion.HitTest(_mouse);
        if (!shown) { _hoverKey = null; return; }
        var hit = HoverAt(snap, _camera.WorldFromScreen(_mouse));
        if (hit is not { } h) { _hoverKey = null; return; }
        if (h.Key != _hoverKey) { _hoverKey = h.Key; _hoverSinceMs = _nowMs; }
        if (_s.Settings.HoverDelayMs > 0 && _nowMs - _hoverSinceMs >= _s.Settings.HoverDelayMs) _hoverLines = h.Lines;   // S56: Settings > Play options > Hover info delay
    }

    private (HoverKey Key, List<string> Lines)? HoverAt(SimSnapshot snap, Vector2 world)
    {
        const float PickWorldPx = 24f;   // 3/8 of a cell
        SimRules r = _sim!.Rules;
        UnitView? bestUnit = null;
        float best = PickWorldPx * PickWorldPx;
        foreach (UnitView u in snap.Units)
        {
            float d = Vector2.DistanceSquared(Camera.WorldFromLepton(u.Position), world);
            if (d <= best) { best = d; bestUnit = u; }
        }

        if (bestUnit is UnitView unit)
        {
            bool vehicle = unit.Kind == UnitKind.Vehicle;
            if ((uint)unit.TypeIndex >= (uint)(vehicle ? r.Vehicles.Count : r.Infantry.Count)) return null;
            string id = vehicle ? r.Vehicles[unit.TypeIndex].Id : r.Infantry[unit.TypeIndex].Id;
            int max = vehicle ? r.Vehicles[unit.TypeIndex].MaxHealth : r.Infantry[unit.TypeIndex].MaxHealth;
            var kind = vehicle ? ActorKind.Vehicle : ActorKind.Infantry;
            return (new HoverKey(kind, unit.Id, false),
                HoverInfo.Lines(CameoNames.Display(id), HoverInfo.OwnerLine(unit.Player, Me), unit.Health, max, lastSeen: false));
        }

        float cell = Camera.CellPx;
        foreach (BuildingView b in snap.Buildings)
        {
            float left = b.Cell.X * cell, top = b.Cell.Y * cell;
            if (world.X < left || world.Y < top || world.X >= left + b.FootprintW * cell || world.Y >= top + b.FootprintH * cell) continue;
            if ((uint)b.TypeIndex >= (uint)r.Buildings.Count) continue;
            BuildingType t = r.Buildings[b.TypeIndex];
            return (new HoverKey(ActorKind.Building, b.Id, b.Ghost),
                HoverInfo.Lines(CameoNames.Display(t.Id), HoverInfo.OwnerLine(b.Player, Me), b.Health, t.MaxHealth, lastSeen: b.Ghost));
        }

        return null;
    }

    // S56 modern I1: the weapon range of the enemy defence under the mouse (Settings > Play options).
    private void DrawHoverRange(SpriteBatch sb)
    {
        if (_hoverKey is not { } key || _sim is null) return;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Id != key.Id) continue;
            bool enemy = _sim.Sim.RelationOf(Me, b.Player) == Rts.Sim.Core.Relation.Enemy;
            if (HoverRange.Wanted(_s.Settings.HoverEnemyRange, key.Kind == ActorKind.Building, b.Ghost, enemy))
                RangeOverlay.DrawBuilding(sb, _s.Pixel, _camera, _sim.Rules, b);
            return;
        }
    }

    private void DrawHoverInfo(SpriteBatch sb)
    {
        if (_hoverLines is not { Count: > 0 } lines) return;
        var scale = _s.UiScale;
        int width = lines.Max(line => BitmapFont.Measure(line, scale)) + 16;
        Rectangle map = MapViewport().Bounds;
        int x = Math.Min(_mouse.X + 18, map.Right - width - 4);
        int y = Math.Min(_mouse.Y + 18, map.Bottom - Hud.HeightOf(lines.Count, scale) - 4);
        Hud.Panel(sb, _s.Pixel, new Point(Math.Max(map.X, x), Math.Max(map.Y, y)), lines, scale);
    }

    // The HUD panels are UI regions: clicks on them never reach the map.
    private void UpdateHudRegions()
    {
        var scale = _s.UiScale;
        List<string> lines = HudLines(_source.Current);
        _hudRegion.Bounds = lines.Count == 0 || _hudHidden ? Rectangle.Empty : PanelRect(new Point(8, 8), lines, scale);
        if (_specPanel is not null)
        {
            _specPanel.Origin = new Point(8, 8 + Hud.HeightOf(lines.Count, scale) + 4);
            _specRegion.Bounds = _specPanel.Bounds(scale);
        }
        if (_mission is not null) _mission.MapViewWidth = MapViewport().Width;   // M11-05
        _mission?.UpdateRegion(lines.Count, scale);
    }

    private static Rectangle PanelRect(Point origin, IReadOnlyList<string> lines, UiUnit scale) =>
        new(origin.X, origin.Y, lines.Max(line => BitmapFont.Measure(line, scale)) + 16, Hud.HeightOf(lines.Count, scale));

    /// <summary>
    /// Top-left: PAUSED, and with Settings > Show diagnostics tick, state hash, frames per second and zoom. In the sandbox a second
    /// line: alive units per player, selection, overlays, fog viewer. There are no key hints (F1 opens the controls list).
    /// </summary>
    private void DrawHud(SpriteBatch sb, SimSnapshot snapshot)
    {
        var scale = _s.UiScale;
        List<string> hud = HudLines(snapshot);
        Hud.Panel(sb, _s.Pixel, new Point(8, 8), hud, scale);
        if (_alertHistoryOpen && _sim is not null && !_spectatorMode) _alerts.DrawHistory(sb, _s.Pixel, new Point(8, 8 + Hud.HeightOf(hud.Count, scale) + 8), scale);   // S58 U-13

        // S18 UXG-03: the dialogue and ticker sit above the selection card, never under it. S18 UXG-10: the game-over table owns the screen.
        int missionBottom = _card is { Visible: true } card ? card.Layout.ClearBottom(_s.Viewport.Height - 8, 4) : _s.Viewport.Height - 8;
        if (_sim is not null && !_gameOverShown) _mission?.Draw(sb, _s.Pixel, scale, hud.Count, missionBottom, snapshot.Tick, _s.Settings.ShowDiagnostics);
        if (_sim is not null && !_spectatorMode && !_gameOverShown)   // M11-10d: alert stack, clear of the objective bar and the buttons
        {
            Rectangle mapView = _sidebar?.Layout.MapView ?? new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height);
            Rectangle banner = _mission is null ? Rectangle.Empty : new Rectangle(_mission.ObjectivesRegion.Bounds.X, _mission.ObjectivesRegion.Bounds.Y, _mission.ObjectivesRegion.Bounds.Width, _mission.ObjectivesRegion.Bounds.Height + 48);
            _alerts.DrawStack(sb, _s.Pixel, mapView, scale, snapshot.Tick, new[] { banner, _hudRegion.Bounds, _swRegion.Bounds, _upgradeRegion.Bounds, _packRegion.Bounds, _diveRegion.Bounds, _beaconRegion.Bounds, _idleHarvesterRegion.Bounds, _idleFactoryRegion.Bounds, _idleArmyRegion.Bounds, _specRegion.Bounds });
        }
    }
}
