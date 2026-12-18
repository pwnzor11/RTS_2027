// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Data;
using Rts.Game.Controls;
using Rts.Game.Input;
using Rts.Game.Render;
using Rts.Game.Sandbox;
using Rts.Game.Sprites;
using Rts.Game.Ui.Fonts;
using Rts.Game.Ui.Skin;
using Rts.Game.Veterancy;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// The classic right-hand sidebar (D-066): credits and power bar, Sell and Repair modes, five tabs (Q W E R, and T for the M3
/// Upgrades tab: a left click researches an available upgrade, a right click cancels a queued one), a grid of cameo
/// buttons for every unlocked type of the tab (greyed with the reason on hover when it cannot be queued), the minimap, and the
/// placement ghost. It only reads the sim (<see cref="PlayerHud"/>, <c>CanPlaceReady</c>) and issues commands through
/// <see cref="SimHost"/>; no rule is duplicated here. While the cursor is over the panel it consumes the mouse, so clicks never
/// reach the map. Left click on a cameo queues (or, for a finished structure, starts placement); right click cancels the
/// front-most queued item of that type.
/// </summary>
public sealed class SidebarPanel : IUiRegion, IDisposable
{
    private static readonly Color PanelFill = new(0x16, 0x18, 0x14, 255);
    private static readonly Color Border = new(0x6A, 0x72, 0x60);
    private static readonly Color DefaultText = new(0xE2, 0xE4, 0xD8);
    private static readonly Color DefaultDim = new(0x8A, 0x8C, 0x80);
    private static readonly Color Gold = new(0xD8, 0xC8, 0x8A);
    private static readonly Color ButtonFill = new(0x2A, 0x2E, 0x26);
    private static readonly Color ButtonHover = new(0x44, 0x56, 0x3E);
    private static readonly Color ActiveFill = new(0x58, 0x6E, 0x50);
    private static readonly Color GoodGreen = new(0x5E, 0xD0, 0x5A);
    private static readonly Color BadRed = new(0xE0, 0x4A, 0x32);
    private static readonly Color AmberText = new(0xE8, 0xA8, 0x30);
    private static readonly Color TileFill = new(0x24, 0x2A, 0x22);
    private static readonly Color Veil = new(0, 0, 0, 150);

    private readonly SimSnapshotSource _source;
    private readonly byte _player;
    private readonly Selection _selection;
    private readonly CameoProvider? _cameos;
    private readonly Minimap _minimap;
    private readonly List<BuildOption> _visible = new();
    private IReadOnlyList<TierRow> _rows = Array.Empty<TierRow>();   // M4-09: _visible grouped under tier headings
    private bool _hasAircraft;
    private IReadOnlyList<UpgradeEntry> _upgrades = Array.Empty<UpgradeEntry>();
    private SidebarLayout _layout = SidebarLayout.Compute(1280, 720, 1f);
    private PlayerHud _hud;
    private float _ui = 1f;
    private SidebarTab _tab = SidebarTab.Structures;
    private int _scrollRow;
    private int _shownCredits = -1;
    private bool _minimapDrag;
    private int _shipmentEta = -1, _shipmentPayload, _shipmentDecay;   // M7-14
    private bool _shipmentShown;
    private bool _supplyShown;   // SUP-4: the supply counter row is laid out and drawn
    private int _placementType = -1;
    private CellCoord _ghostTopLeft;
    private bool _ghostValid;
    private bool _hasGhost;
    private CellProblem[] _ghostCells = Array.Empty<CellProblem>();   // M11-10f: why each footprint cell is refused
    private string? _ghostReason;
    // A43-QOL-14: drag-line placement and "place the last structure again"
    private CellCoord? _lineStart;                                    // Shift + left press while placing
    private readonly List<CellCoord> _linePreview = new();            // the capped row under the cursor
    private readonly List<bool> _linePreviewValid = new();
    private readonly Queue<CellCoord> _lineRest = new();              // cells waiting for the next finished structure
    private int _lineType = -1;
    private int _lineWaitTick;
    private int _lastPlacedType = -1;
    private List<string>? _tooltip;
    private Point _mouse;
    private MouseCursor? _cursor;
    private Vector2 _cameraTopLeft;
    private Vector2 _viewSizeWorld;
    private Color _houseColour;
    private SkinKit? _skin;

    private Color TextColour => _skin?.Text(DefaultText) ?? DefaultText;   // S24: skin text colours
    private Color DimText => _skin?.Dim(DefaultDim) ?? DefaultDim;

    /// <summary>S24: the local faction's UI skin, or null for the procedural look.</summary>
    public SkinKit? Skin { get => _skin; set => _skin = value; }

    /// <summary>Creates the sidebar for the local player.</summary>
    /// <param name="source">The sim source (commands go through its host; the sim answers placement questions).</param>
    /// <param name="player">The local player's slot.</param>
    /// <param name="selection">The unit selection (minimap right click orders it).</param>
    /// <param name="cameos">Sprite cameos, or null for placeholders only.</param>
    /// <param name="houseColour">The local player's colour, used to tint cameos.</param>
    public SidebarPanel(SimSnapshotSource source, byte player, Selection selection, CameoProvider? cameos, Color houseColour)
    {
        _source = source;
        _player = player;
        _selection = selection;
        _cameos = cameos;
        _houseColour = houseColour;
        _minimap = new Minimap(source.Map, source.Sim, player);
        _hud = source.Sim.HudFor(player);
    }

    /// <summary>M11-10e: a fully transparent OS cursor, set by the game screen. While it is set and the mouse is over the bare map
    /// (no mode), the OS cursor is hidden and the game screen draws a software cursor instead.</summary>
    public MouseCursor? HiddenCursor { get; set; }

    /// <summary>M11-10g: one-line descriptions by rules id (the archive subtitle), or null.</summary>
    public Func<string, string?>? Blurbs { get; set; }

    /// <summary>True when the software cursor should be drawn: the mouse is over the map and no sidebar mode owns the cursor.</summary>
    public bool WantsSoftwareCursor => HiddenCursor is not null && Mode == SidebarMode.None
        && _layout.MapView.Contains(_mouse) && !_layout.Panel.Contains(_mouse);

    /// <summary>Gives the OS cursor back (the game screen is not on top, for example under the pause menu).</summary>
    public void ShowOsCursor()
    {
        if (_cursor is null || _cursor == MouseCursor.Arrow) return;
        _cursor = null;
        UpdateCursor();
    }

    /// <summary>What the next click on the map does.</summary>
    public SidebarMode Mode { get; private set; }

    /// <summary>True while the left button drags the view on the minimap (the edge scroll then stays off).</summary>
    public bool MinimapDragging => _minimapDrag;

    /// <summary>The selected tab.</summary>
    public SidebarTab Tab => _tab;

    /// <summary>S56: draw a marker on a tab where a finished structure waits to be placed (Settings > Play options > Ready marker on tabs).</summary>
    public bool ShowReadyMarks { get; set; } = true;

    /// <summary>S57 modern P7: draw a red marker on a tab whose production is stalled (Settings > Play options > Stalled marker on tabs).</summary>
    public bool ShowStalledMarks { get; set; } = true;

    /// <summary>S58 U-13: draw the time left on the cameo being built (Settings > More play options > Time left on cameos).</summary>
    public bool ShowTimeLeft { get; set; } = true;

    /// <summary>S59 U-13: Settings > More play options > Big sidebar cameos (the layout is worked out each frame, so a change shows at once).</summary>
    public bool BigCameos { get; set; }

    /// <summary>S57 QOL-06 (follow-up): the sidebar tooltip delay in milliseconds (0 = instant, -1 = never; Settings > Play options > Sidebar tooltip delay).</summary>
    public int TooltipDelayMs { get; set; }

    private readonly TipDelay _tipDelay = new();

    /// <summary>True while the Aircraft tab is shown (the player can build aircraft).</summary>
    public bool HasAircraftTab => _hasAircraft;

    /// <summary>The layout computed by the last <see cref="Update"/>.</summary>
    public SidebarLayout Layout => _layout;

    /// <summary>S66 U-13: the sidebar is hidden (Settings > More play options > Hide the sidebar): the map uses the full width and nothing of the sidebar is drawn or clicked.</summary>
    public bool Hidden { get; set; }

    /// <inheritdoc />
    public bool HitTest(Point screen) => _layout.Panel.Contains(screen);

    /// <summary>Selects a tab (scroll resets).</summary>
    public void SelectTab(SidebarTab tab)
    {
        if (tab == _tab) return;
        _tab = tab;
        _scrollRow = 0;
    }

    /// <summary>Leaves placement, sell and repair mode. Returns true if a mode was active.</summary>
    public bool CancelMode()
    {
        bool was = Mode != SidebarMode.None || _lineRest.Count > 0;
        Mode = SidebarMode.None;
        _placementType = -1;
        _hasGhost = false;
        _lineStart = null;
        _lineRest.Clear();
        _linePreview.Clear();
        _linePreviewValid.Clear();
        return was;
    }

    /// <summary>
    /// Handles one frame of input: tab keys, the panel, the minimap, and (in a mode) clicks on the map. Call before the map handles
    /// the mouse; consumed buttons are not seen by it. Esc is left to the caller (use <see cref="CancelMode"/>).
    /// </summary>
    /// <param name="input">This frame's input.</param>
    /// <param name="camera">The camera (the minimap moves it; the ghost reads it).</param>
    /// <param name="windowWidth">Window width in pixels.</param>
    /// <param name="windowHeight">Window height in pixels.</param>
    /// <param name="uiScale">The effective UI scale (<see cref="UiScale.Resolve"/>).</param>
    public void Update(InputFrame input, Camera camera, int windowWidth, int windowHeight, float uiScale = 0f)
    {
        _ui = uiScale > 0f ? uiScale : UiScale.Resolve(windowWidth, windowHeight, UiScale.DefaultPercent).Scale;
        _hud = _source.Sim.HudFor(_player);
        _hasAircraft = HasAircraft(_hud);
        if (!_hasAircraft && _tab == SidebarTab.Aircraft) SelectTab(SidebarTab.Structures);
        _supplyShown = SupplyReadout.Shown(_source.Rules.Supply.Enabled, _hud.Supply);   // SUP-4
        Rts.Sim.View.PlayerView pv = _source.Sim.ViewFor(_player);   // M7-14: shipment timer, own state only
        _shipmentEta = pv.ShipmentEtaTicks; _shipmentPayload = pv.NextShipmentPayload; _shipmentDecay = pv.ShipmentDecayStep;
        _shipmentShown = ShipmentReadout.Shown(_shipmentEta, _shipmentPayload);
        _layout = SidebarLayout.Compute(windowWidth, windowHeight, _ui, SidebarTabs.CountFor(_hasAircraft), _supplyShown, _shipmentShown, _source.Map.Width, _source.Map.Height, UiScale.TextFactor, BigCameos);
        if (Hidden) _layout = _layout.Hidden(windowWidth, windowHeight);   // S66 U-13: the map takes the whole window
        _mouse = input.MousePosition;
        _tooltip = null;
        HoveredArchiveId = null;   // QOL-19
        if (_shownCredits < 0) _shownCredits = _hud.Cash + _hud.Stored;
        else _shownCredits = SidebarMetrics.CreditStep(_shownCredits, _hud.Cash + _hud.Stored);

        Vector2 topLeft = camera.WorldFromScreen(Point.Zero);
        _cameraTopLeft = topLeft;
        _viewSizeWorld = new Vector2(_layout.MapView.Width, _layout.MapView.Height) / camera.Zoom;

        if (Mode == SidebarMode.Placement && ReadyOf(_placementType) != _placementType) EndPlacementKeepingLine();
        FollowLine();   // A43-QOL-14
        BuildVisibleList();
        foreach (Command again in _repeat.Due(_player, _hud, _source.Sim.Tick)) _source.Host.Issue(again);   // M13-15: repeat production

        if (input.ConsumePressed(GameAction.TabStructures)) SelectTab(SidebarTab.Structures);
        if (input.ConsumePressed(GameAction.TabDefences)) SelectTab(SidebarTab.Defences);
        if (input.ConsumePressed(GameAction.TabInfantry)) SelectTab(SidebarTab.Infantry);
        if (input.ConsumePressed(GameAction.TabVehicles)) SelectTab(SidebarTab.Vehicles);
        if (input.ConsumePressed(GameAction.TabUpgrades)) SelectTab(SidebarTab.Upgrades);
        if (input.ConsumePressed(GameAction.TabNext)) SelectTab(TabStep.Move(_tab, _hasAircraft, 1));   // S58 U-13
        if (input.ConsumePressed(GameAction.TabPrevious)) SelectTab(TabStep.Move(_tab, _hasAircraft, -1));   // S58 U-13
        if (input.ConsumePressed(GameAction.PlaceLast)) PlaceLast();   // A43-QOL-14
        if (input.ConsumePressed(GameAction.SellMode)) SetMode(ModeKeys.Toggle(Mode, SidebarMode.Sell));   // S57 cnc#19
        if (input.ConsumePressed(GameAction.RepairMode)) SetMode(ModeKeys.Toggle(Mode, SidebarMode.Repair));   // S57 cnc#19
        if (_hasAircraft && input.ConsumePressed(GameAction.TabAircraft)) SelectTab(SidebarTab.Aircraft);
        HandleCameoKeys(input);   // M13-15

        if (_minimapDrag)
        {
            if (input.LeftDown)
            {
                MoveCameraToMinimap(camera, _mouse);
                input.ConsumeLeft();
            }
            else _minimapDrag = false;
        }

        if (_layout.Panel.Contains(_mouse))
        {
            _hasGhost = false;
            if (_lineStart is not null && !input.LeftDown)   // A43-QOL-14: a line released over the panel is dropped
            {
                _lineStart = null;
                _linePreview.Clear();
                _linePreviewValid.Clear();
            }

            UpdatePanel(input, camera);
            input.ConsumeMouse();
        }
        else if (Mode != SidebarMode.None)
        {
            UpdateMapMode(input, camera);
        }

        UpdateCursor();
    }

    /// <summary>Draws the placement ghost and the sell or repair highlight on the map (call before <see cref="Draw"/>).</summary>
    public void DrawMapOverlay(SpriteBatch batch, Texture2D pixel, Camera camera, SimSnapshot snapshot, SceneRenderer? scene = null)
    {
        if (Mode == SidebarMode.Placement && _hasGhost && _placementType >= 0)
        {
            DrawBeachhead(batch, pixel, camera);   // M7-14
            BuildingType bt = _source.Rules.Buildings[_placementType];
            float left = _ghostTopLeft.X * Camera.CellPx, top = _ghostTopLeft.Y * Camera.CellPx;
            Rectangle r = camera.ScreenRect(left, top, left + bt.FootprintW * Camera.CellPx, top + bt.FootprintH * Camera.CellPx);
            DrawBuildRadius(batch, pixel, camera);   // M11-10f
            RangeOverlay.DrawPlacement(batch, pixel, camera, _source.Rules, _placementType, _ghostTopLeft.X, _ghostTopLeft.Y);   // S47 cnc#28: how far the defence you place will shoot
            scene?.DrawBuildingGhost(batch, pixel, _source.Rules, _placementType, _ghostTopLeft, camera, snapshot.Tick, _player);
            Color c = _ghostValid ? GoodGreen : BadRed;
            for (int gy = 0; gy < bt.FootprintH; gy++)
                for (int gx = 0; gx < bt.FootprintW; gx++)
                {
                    bool bad = !_ghostValid && (gy * bt.FootprintW + gx < _ghostCells.Length && _ghostCells[gy * bt.FootprintW + gx] != CellProblem.None
                        || _ghostCells.All(cp => cp == CellProblem.None));   // refused only by the radius, a seal or the beachhead: every cell red
                    float cl = (_ghostTopLeft.X + gx) * Camera.CellPx, ct = (_ghostTopLeft.Y + gy) * Camera.CellPx;
                    Shapes.Fill(batch, pixel, camera.ScreenRect(cl, ct, cl + Camera.CellPx, ct + Camera.CellPx),
                        Shapes.Alpha(bad ? BadRed : GoodGreen, 80));
                }

            Shapes.Outline(batch, pixel, r, c, 2);
            for (int li = 0; li < _linePreview.Count; li++)   // A43-QOL-14: the row a Shift + drag would place
            {
                float cl = _linePreview[li].X * Camera.CellPx, ct = _linePreview[li].Y * Camera.CellPx;
                Rectangle lr = camera.ScreenRect(cl, ct, cl + bt.FootprintW * Camera.CellPx, ct + bt.FootprintH * Camera.CellPx);
                Shapes.Fill(batch, pixel, lr, Shapes.Alpha(_linePreviewValid[li] ? GoodGreen : BadRed, 80));
                Shapes.Outline(batch, pixel, lr, _linePreviewValid[li] ? GoodGreen : BadRed, 2);
            }

            if (_ghostReason is not null)
            {
                int w = BitmapFont.Measure(_ghostReason, _ui, FontWeight.Bold);
                var at = new Vector2(Math.Clamp(r.X, 0, Math.Max(0, _layout.MapView.Right - w - 8)), Math.Max(0, r.Y - BitmapFont.LineHeight(_ui, FontWeight.Bold) - 6));
                Shapes.Fill(batch, pixel, new Rectangle((int)at.X - 3, (int)at.Y - 1, w + 6, BitmapFont.LineHeight(_ui, FontWeight.Bold) + 2), new Color(0, 0, 0, 200));
                Text(batch, pixel, _ghostReason, at, BadRed, _ui, FontWeight.Bold);
            }
        }
        else if ((Mode == SidebarMode.Sell || Mode == SidebarMode.Repair) && !_layout.Panel.Contains(_mouse))
        {
            BuildingView? b = OwnBuildingAt(snapshot, Camera.CellAt(camera.WorldFromScreen(_mouse)));
            if (b is BuildingView hit)
            {
                float left = hit.Cell.X * Camera.CellPx, top = hit.Cell.Y * Camera.CellPx;
                Rectangle r = camera.ScreenRect(left, top, left + hit.FootprintW * Camera.CellPx, top + hit.FootprintH * Camera.CellPx);
                Shapes.Outline(batch, pixel, r, Mode == SidebarMode.Sell ? BadRed : Gold, 3);
            }

            string label = Mode == SidebarMode.Sell ? "SELL" : "REPAIR";
            Text(batch, pixel, label, new Vector2(_mouse.X + 16, _mouse.Y + 16), Mode == SidebarMode.Sell ? BadRed : Gold, _ui, FontWeight.Bold);
        }
    }

    // M11-10f: the sim's verdict, plus a cause for each footprint cell and one line of words. The verdict (_ghostValid) is never overridden.
    private void ExplainGhost(BuildingType bt)
    {
        int w = bt.FootprintW, h = bt.FootprintH;
        if (_ghostCells.Length != w * h) _ghostCells = new CellProblem[w * h];
        Rts.Sim.World.PlacementResult result = _source.Sim.CanPlace(_player, _placementType, _ghostTopLeft);
        var mask = bt.WaterBuilding && bt.WaterMask.Count == w * h;
        var map = _source.Sim.Map;
        for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < w; dx++)
            {
                var c = new CellCoord(_ghostTopLeft.X + dx, _ghostTopLeft.Y + dy);
                if (!_source.Map.Contains(c)) { _ghostCells[dy * w + dx] = CellProblem.Terrain; continue; }
                bool wantWater = bt.WaterBuilding && (!mask || bt.WaterMask[dy * w + dx]);
                _ghostCells[dy * w + dx] = PlacementCheck.CellAt(map, _source.Rules.Terrain, wantWater, c, UnitOnCell(c));   // S18 UXG-06
            }

        _ghostReason = _ghostValid ? null : PlacementCheck.Reason(result, _ghostValid, PlacementCheck.Worst(_ghostCells), bt.WaterBuilding && !mask);   // D-205: "Must touch the shore"
    }

    private bool UnitOnCell(CellCoord c)
    {
        foreach (UnitView u in _source.Current.Units)
        {
            if (u.Position.ToCell() != c) continue;
            if (u.Kind == UnitKind.Vehicle && (uint)u.TypeIndex < (uint)_source.Rules.Vehicles.Count
                && _source.Rules.Vehicles[u.TypeIndex].Locomotion == Locomotion.Air) continue;
            return true;
        }

        return false;
    }

    // M11-10f: while placing, outline where building is allowed: each own building's footprint grown by the build radius.
    private void DrawBuildRadius(SpriteBatch batch, Texture2D pixel, Camera camera)
    {
        int radius = _source.Rules.Economy.BuildRadius;
        foreach (BuildingView b in _source.Current.Buildings)
        {
            if (b.Ghost || b.Player != _player) continue;
            if ((uint)b.TypeIndex < (uint)_source.Rules.Buildings.Count && (_source.Rules.Buildings[b.TypeIndex].Wall || _source.Rules.Buildings[b.TypeIndex].Gate)) continue;
            float l = (b.Cell.X - radius) * Camera.CellPx, t = (b.Cell.Y - radius) * Camera.CellPx;
            Rectangle r = camera.ScreenRect(l, t, l + (b.FootprintW + 2 * radius) * Camera.CellPx, t + (b.FootprintH + 2 * radius) * Camera.CellPx);
            Shapes.DashedOutline(batch, pixel, r, Shapes.Alpha(GoodGreen, 150), 2, 10, 8);
        }
    }

    // M7-14: while placing, tint the visible cells of the player's beachhead zone (Expedition only; the mask is empty for others).
    private void DrawBeachhead(SpriteBatch batch, Texture2D pixel, Camera camera)
    {
        Rts.Sim.View.PlayerView pv = _source.Sim.ViewFor(_player);
        if (pv.BeachheadMask.IsEmpty) return;
        int mw = _source.Map.Width, mh = _source.Map.Height;
        Vector2 a = camera.WorldFromScreen(new Point(_layout.MapView.Left, _layout.MapView.Top));
        Vector2 b = camera.WorldFromScreen(new Point(_layout.MapView.Right, _layout.MapView.Bottom));
        int x0 = Math.Max(0, (int)MathF.Floor(a.X / Camera.CellPx)), y0 = Math.Max(0, (int)MathF.Floor(a.Y / Camera.CellPx));
        int x1 = Math.Min(mw - 1, (int)MathF.Floor(b.X / Camera.CellPx)), y1 = Math.Min(mh - 1, (int)MathF.Floor(b.Y / Camera.CellPx));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (!BeachheadOverlay.Contains(pv.BeachheadMask, mw, x, y)) continue;
                Shapes.Fill(batch, pixel, camera.ScreenRect(x * Camera.CellPx, y * Camera.CellPx, (x + 1) * Camera.CellPx, (y + 1) * Camera.CellPx),
                    Shapes.Alpha(BeachheadOverlay.Tint, BeachheadOverlay.TintAlpha));
            }
    }

    /// <summary>Draws the panel, the minimap and the tooltip.</summary>
    public void Draw(SpriteBatch batch, Texture2D pixel, SimSnapshot snapshot)
    {
        SidebarLayout l = _layout;
        if (_skin is null || !_skin.TryBack(batch, l.Panel))
        {
            Shapes.Fill(batch, pixel, l.Panel, PanelFill);
            Shapes.Outline(batch, pixel, l.Panel, Border);
        }

        DrawCredits(batch, pixel, l);
        if (_supplyShown) DrawSupply(batch, pixel, l);
        if (_shipmentShown) DrawShipment(batch, pixel, l);
        DrawPowerBar(batch, pixel, l, snapshot.Tick);
        DrawButton(batch, pixel, l.SellButton, "SELL", Mode == SidebarMode.Sell);
        DrawButton(batch, pixel, l.RepairButton, "REPAIR", Mode == SidebarMode.Repair);
        // S67 PT-107: either every tab shows its key letter or none does, so the row reads evenly.
        bool withKeys = true;
        for (int i = 0; i < l.Tabs.Count; i++)
        {
            var tab = (SidebarTab)i;
            if (BitmapFont.Measure(SidebarTabs.KeyName(tab) + " " + SidebarTabs.Caption(tab), _ui, FontWeight.Regular) > l.Tabs[i].Width - 4) withKeys = false;
        }

        for (int i = 0; i < l.Tabs.Count; i++)
        {
            var tab = (SidebarTab)i;
            string caption = withKeys ? SidebarTabs.KeyName(tab) + " " + SidebarTabs.Caption(tab) : SidebarTabs.Caption(tab);
            DrawButton(batch, pixel, l.Tabs[i], caption, tab == _tab, _ui, isTab: true);
        }

        if (ShowReadyMarks && TabMarks.Lit(snapshot.Tick))   // S56 cnc#33: a finished structure waits on another tab
        {
            int dot = Math.Max(4, (int)(6 * _ui));
            foreach (SidebarTab tab in TabMarks.Ready(_hud, _tab))
            {
                if ((int)tab >= l.Tabs.Count) continue;
                Rectangle t = l.Tabs[(int)tab];
                Shapes.Fill(batch, pixel, new Rectangle(t.Right - dot - 2, t.Y + 2, dot, dot), new Color(255, 214, 64));
            }
        }

        if (ShowStalledMarks && TabMarks.Lit(snapshot.Tick))   // S57 modern P7: a queue on another tab is stuck
        {
            int dot = Math.Max(4, (int)(6 * _ui));
            foreach (SidebarTab tab in TabMarks.Stalled(_hud, _tab))
            {
                if ((int)tab >= l.Tabs.Count) continue;
                Rectangle t = l.Tabs[(int)tab];
                Shapes.Fill(batch, pixel, new Rectangle(t.X + 2, t.Y + 2, dot, dot), new Color(232, 74, 46));
            }
        }

        DrawGrid(batch, pixel, l);
        if (LeftBehindText.ShowUnpackHint(_hud, snapshot, _player)) DrawUnpackHint(batch, pixel, l);   // M6-09
        _minimap.Draw(batch, pixel, l.Minimap, snapshot, _cameraTopLeft, _viewSizeWorld);
        _skin?.TrySlice(batch, "minimap_frame", l.Minimap);   // S24: drawn over the minimap's own outline
        DrawTooltip(batch, pixel);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _minimap.Dispose();
        ResetCursor();
    }

    // M6-09: a Left Behind player starts with one packed rig and nothing to build; say so in the empty grid.
    private void DrawUnpackHint(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        string text = LeftBehindText.Placeholder(LeftBehindText.UnpackHintKey);
        float scale = _ui;
        int y = l.Grid.Y + TierGrouping.ContentBottom(PlacedRows()) + (int)(_ui * 6);   // S18 UXG-08: below the locked tier previews, not over them
        foreach (string line in Rts.Game.Menu.TextWrap.Wrap(text, Math.Max(8, l.Grid.Width - 8), s => BitmapFont.Measure(s, scale, FontWeight.Regular)))
        {
            Text(batch, pixel, line, new Vector2(l.Grid.X + 4, y), Gold, scale, FontWeight.Regular);
            y += BitmapFont.LineHeight(scale, FontWeight.Regular) + 2;
        }
    }

    // ---- input ----------------------------------------------------------------------------------

    private void UpdatePanel(InputFrame input, Camera camera)
    {
        SidebarLayout l = _layout;
        bool left = input.LeftPressed, right = input.RightPressed, middle = input.MiddlePressed;

        if (l.Credits.Contains(_mouse)) _tooltip = new List<string> { "Credits", $"Cash {_hud.Cash}   Stored {_hud.Stored}", $"Storage {_hud.StorageCap}" };
        if (_supplyShown && l.SupplyRow.Contains(_mouse)) _tooltip = new List<string> { UiText.Get(UiText.SupplyLabel), $"Used {_hud.Supply.Used}   Cap {_hud.Supply.Cap}" };
        if (l.PowerBar.Contains(_mouse)) _tooltip = new List<string> { "Power", $"Output {_hud.PowerOut}   Use {_hud.PowerUse}", _hud.PowerUse > _hud.PowerOut ? "Low power: production is slower" : "Power is fine" };

        if (l.SellButton.Contains(_mouse))
        {
            _tooltip = new List<string> { "Sell mode", "Click one of your buildings to sell it", "Right click or Esc to leave" };
            if (left) SetMode(Mode == SidebarMode.Sell ? SidebarMode.None : SidebarMode.Sell);
        }
        else if (l.RepairButton.Contains(_mouse))
        {
            _tooltip = new List<string> { "Repair mode", "Click one of your buildings to toggle repair", "Right click or Esc to leave" };
            if (left) SetMode(Mode == SidebarMode.Repair ? SidebarMode.None : SidebarMode.Repair);
        }

        int tabHit = l.TabAt(_mouse);
        if (tabHit >= 0)
        {
            var tab = (SidebarTab)tabHit;
            _tooltip = new List<string> { $"{SidebarTabs.Title(tab)}  ({SidebarTabs.KeyName(tab)})" };
            if (left) SelectTab(tab);
        }

        if (l.Grid.Contains(_mouse))
        {
            int wheel = input.WheelDelta;
            if (wheel != 0) ScrollGrid(wheel > 0 ? -1 : 1);
            int slot = _tab == SidebarTab.Upgrades ? l.SlotAt(_mouse) : -1;
            TierEntry? tierHit = _tab == SidebarTab.Upgrades ? null : TierEntryAt(_mouse);
            if (_tab == SidebarTab.Upgrades)
            {
                if (slot >= 0 && UpgradeAtSlot(slot) is UpgradeEntry entry)
                {
                    _tooltip = UpgradeTooltip(entry);
                    if (left && UpgradeList.LeftClick(_player, _hud, entry) is Command research) _source.Host.Issue(research);
                    else if (right && UpgradeList.RightClick(_player, _hud, entry) is Command cancel) _source.Host.Issue(cancel);
                }
            }
            else if (tierHit is TierEntry entry)
            {
                if (entry.Locked)
                {
                    _tooltip = CameoTooltip.Head(_source.Rules, entry.Option.Category, entry.Option.TypeIndex, entry.Option.Cost, Blurbs);
                    _tooltip.Add(TierGrouping.NeedsText(entry, IdOf(entry.Option)));
                    HoveredArchiveId = IdOf(entry.Option);   // QOL-19
                }
                else
                {
                    BuildOption option = entry.Option;
                    _tooltip = TooltipFor(option);
                    HoveredArchiveId = IdOf(option);   // QOL-19
                    if (left && input.IsAltDown() && RepeatProduction.CanLoop(option.Category)) _repeat.Toggle(option.Category, option.TypeIndex);   // M13-15
                    else if (left) LeftClickCameo(option, input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift));
                    else if (right) RightClickCameo(option);
                    else if (middle) foreach (Command cancelCmd in SidebarCommands.CancelAll(_player, _hud, option)) _source.Host.Issue(cancelCmd);   // S57 cnc#22
                }
            }
        }

        MinimapMath m = MinimapMath.Fit(l.Minimap, _source.Map.Width, _source.Map.Height);
        if (m.Contains(_mouse))
        {
            if (left && input.IsAltDown())
            {
                MinimapPinged?.Invoke(m.OrderCell(_mouse));   // A43-QOL-09: Alt + click pings instead of moving the view
            }
            else if (left)
            {
                _minimapDrag = true;
                MoveCameraToMinimap(camera, _mouse);
            }
            else if (right) OrderSelectionTo(m.OrderCell(_mouse));
        }
        else if (right && Mode != SidebarMode.None && l.Grid.Contains(_mouse) == false)
        {
            CancelMode();
        }
    }

    // ---- A43-QOL-14: drag-line placement and "place last again" ------------------------------------

    private int QueuedOf(int buildingType)
    {
        if (buildingType < 0 || buildingType >= _source.Rules.Buildings.Count) return 0;
        int n = 0;
        if (QueueOf(_source.Rules.Buildings[buildingType].Category) is QueueView q)
            foreach (QueueItemView item in q.Items)
                if (item.TypeIndex == buildingType) n++;
        return n;
    }

    private void UpdateLinePreview(CellCoord start, BuildingType bt)
    {
        int allowed = PlacementLine.Allowed(ReadyOf(_placementType) == _placementType, QueuedOf(_placementType));
        _linePreview.Clear();
        _linePreviewValid.Clear();
        foreach (CellCoord c in PlacementLine.Cap(PlacementLine.TopLefts(start, _ghostTopLeft, bt.FootprintW, bt.FootprintH), allowed))
        {
            _linePreview.Add(c);
            _linePreviewValid.Add(_source.Sim.CanPlaceReady(_player, _placementType, c));
        }
    }

    // The button went up: the first cell is placed now (the finished structure is waiting), the others go to _lineRest and are placed one by
    // one as the queued structures finish. Every placement is an ordinary Place command that the sim validates.
    private void CommitLine(BuildingType bt)
    {
        UpdateLinePreview(_lineStart!.Value, bt);
        int type = _placementType;
        CancelMode();
        _lineType = type;
        _lastPlacedType = type;
        for (int i = 0; i < _linePreview.Count; i++)
        {
            if (i == 0)
            {
                if (_linePreviewValid[0]) _source.Host.Issue(SidebarCommands.Place(_player, type, _linePreview[0]));
                _lineWaitTick = _source.Sim.Tick + 2;
            }
            else _lineRest.Enqueue(_linePreview[i]);
        }

        _linePreview.Clear();
        _linePreviewValid.Clear();
    }

    // Placement ended by itself (the finished structure was placed): the rest of a line stays.
    private void EndPlacementKeepingLine()
    {
        Mode = SidebarMode.None;
        _placementType = -1;
        _hasGhost = false;
        _lineStart = null;
    }

    private void FollowLine()
    {
        if (_lineRest.Count == 0 || Mode == SidebarMode.Placement) return;
        if (_source.Sim.Tick < _lineWaitTick) return;
        if (ReadyOf(_lineType) != _lineType)
        {
            if (QueuedOf(_lineType) == 0) _lineRest.Clear();   // nothing left that could be placed
            return;
        }

        CellCoord next = _lineRest.Dequeue();
        _lineWaitTick = _source.Sim.Tick + 2;
        if (_source.Sim.CanPlaceReady(_player, _lineType, next)) _source.Host.Issue(SidebarCommands.Place(_player, _lineType, next));
    }

    /// <summary>
    /// A43-QOL-14: the "place last structure again" key. Takes the structure or defence placed last: a finished one enters placement mode,
    /// otherwise one more is queued by the ordinary cameo rule (refused when blocked). Returns false when nothing was placed yet.
    /// </summary>
    public bool PlaceLast()
    {
        if (_lastPlacedType < 0 || _lastPlacedType >= _source.Rules.Buildings.Count) return false;
        ProductionCategory category = _source.Rules.Buildings[_lastPlacedType].Category;
        foreach (BuildOption o in _hud.Options)
        {
            if (o.Category != category || o.TypeIndex != _lastPlacedType) continue;
            CancelMode();
            LeftClickCameo(o, false);
            return true;
        }

        Refused?.Invoke();
        return false;
    }

    private void UpdateMapMode(InputFrame input, Camera camera)
    {
        CellCoord cell = Camera.CellAt(camera.WorldFromScreen(_mouse));
        if (Mode == SidebarMode.Placement && _placementType >= 0)
        {
            BuildingType bt = _source.Rules.Buildings[_placementType];
            _ghostTopLeft = SidebarCommands.TopLeftFor(cell, bt.FootprintW, bt.FootprintH);
            _ghostValid = _source.Sim.CanPlaceReady(_player, _placementType, _ghostTopLeft);
            ExplainGhost(bt);
            // M7-07: CanPlace also refuses a footprint outside an Expedition player's beachhead zone, so the ghost turns red there.
            _hasGhost = true;
            if (_lineStart is CellCoord lineStart)
            {
                UpdateLinePreview(lineStart, bt);
                if (!input.LeftDown)
                {
                    CommitLine(bt);
                    _lineStart = null;
                }
                else input.ConsumeLeft();
            }
            else if (input.LeftPressed)
            {
                bool shift = input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift);
                if (_ghostValid && shift)
                {
                    _lineStart = _ghostTopLeft;   // A43-QOL-14: Shift + drag lays a row; a Shift + click without a drag is one structure
                    UpdateLinePreview(_ghostTopLeft, bt);
                }
                else if (_ghostValid)
                {
                    _source.Host.Issue(SidebarCommands.Place(_player, _placementType, _ghostTopLeft));
                    _lastPlacedType = _placementType;
                    CancelMode();
                }

                input.ConsumeLeft();
            }
        }
        else if (input.LeftPressed)
        {
            if (OwnBuildingAt(_source.Current, cell) is BuildingView hit)
            {
                if (Mode == SidebarMode.Sell && SellPermitted?.Invoke(hit.Id) == false)
                    SellRefused?.Invoke();   // S67 #90: a building the mission keeps is not sold; the game screen says so
                else
                {
                    _source.Host.Issue(Mode == SidebarMode.Sell
                        ? SidebarCommands.Sell(_player, hit.Id)
                        : SidebarCommands.Repair(_player, hit.Id));
                    if (Mode == SidebarMode.Repair) RepairToggled?.Invoke(hit);   // A43-QOL-15
                }
            }

            input.ConsumeLeft();
        }

        if (input.RightPressed)
        {
            CancelMode();
            input.ConsumeRight();
        }
    }

    /// <summary>M13-15: the cameo hotkey actions in grid order (row by row, left to right).</summary>
    public static readonly GameAction[] CameoActions =
    {
        GameAction.CameoSlot1, GameAction.CameoSlot2, GameAction.CameoSlot3, GameAction.CameoSlot4, GameAction.CameoSlot5, GameAction.CameoSlot6,
        GameAction.CameoSlot7, GameAction.CameoSlot8, GameAction.CameoSlot9, GameAction.CameoSlot10, GameAction.CameoSlot11, GameAction.CameoSlot12,
    };

    // M13-15: the cameo hotkeys act like a left click on the cameo at that grid position of the active tab (Shift queues five).
    private void HandleCameoKeys(InputFrame input)
    {
        if (Mode == SidebarMode.Sell || Mode == SidebarMode.Repair) return;
        bool shift = input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift);
        for (int i = 0; i < CameoHotkeys.Count; i++)
        {
            if (!input.ConsumePressed(CameoHotkeys.Actions[i])) continue;
            ActivateCameoSlot(i, shift);
        }
    }

    /// <summary>Does what a left click on the cameo at hotkey position <paramref name="index"/> (0..11) of the active tab does. False when the position is empty or locked.</summary>
    public bool ActivateCameoSlot(int index, bool shift)
    {
        bool done = ActivateSlot(index, shift);
        if (!done) Refused?.Invoke();   // GAMEUI-07: an empty or locked position refuses the hotkey
        return done;
    }

    /// <summary>GAMEUI-07: raised when a cameo click or hotkey is refused (a blocked option, an empty or locked position). The game plays the refuse sound.</summary>
    public event Action? Refused;

    /// <summary>A43-QOL-09: raised on Alt + left click on the minimap, with the map cell. The game screen shows (and, in LAN, sends) the ping.</summary>
    public event Action<CellCoord>? MinimapPinged;

    /// <summary>A43-QOL-15: raised when repair mode toggles a building's repair, so repair-all knows about it.</summary>
    public event Action<BuildingView>? RepairToggled;

    /// <summary>S67 #90: asked before a sell-mode click is sent. False = the mission keeps this building; the click is not sent.</summary>
    public Func<EntityId, bool>? SellPermitted { get; set; }

    /// <summary>S67 #90: raised when a sell-mode click is refused by <see cref="SellPermitted"/>. The game screen shows the hint.</summary>
    public event Action? SellRefused;

    private bool ActivateSlot(int index, bool shift)
    {
        if (_tab == SidebarTab.Upgrades)
        {
            int slot = (index / CameoHotkeys.Columns) * _layout.Columns + index % CameoHotkeys.Columns;
            if (index % CameoHotkeys.Columns >= _layout.Columns || UpgradeAtSlot(slot) is not UpgradeEntry entry) return false;
            if (UpgradeList.LeftClick(_player, _hud, entry) is Command research) _source.Host.Issue(research);
            return true;
        }

        var onScreen = new List<TierRow>();
        foreach (TierGrouping.PlacedRow placed in PlacedRows()) onScreen.Add(_rows[placed.Row]);
        if (CameoHotkeys.EntryAt(onScreen, index) is not TierEntry hit || hit.Locked) return false;
        LeftClickCameo(hit.Option, shift);
        return true;
    }

    private readonly RepeatProduction _repeat = new();

    /// <summary>M13-15: the cameo loops (Alt+click), for the marker, the tooltip and tests.</summary>
    public RepeatProduction Repeat => _repeat;

    private void LeftClickCameo(BuildOption option, bool shift)
    {
        switch (SidebarCommands.LeftClick(_hud, option))
        {
            case CameoClick.Build:
                // M11-10g: Shift+click queues five units; the sim refuses what does not fit (full queue, no cash, supply cap).
                if (SidebarCommands.Build(_player, option) is Command build)
                    for (int n = SidebarCommands.QueueCount(option.Category, shift); n > 0; n--) _source.Host.Issue(build);
                break;
            case CameoClick.Resume:
                _source.Host.Issue(SidebarCommands.Hold(_player, option.Category, false));
                break;
            case CameoClick.EnterPlacement:
                Mode = SidebarMode.Placement;
                _placementType = option.TypeIndex;
                break;
            case CameoClick.None:
                Refused?.Invoke();   // GAMEUI-07: a blocked cameo (no cash, supply cap, missing prerequisite, full queue)
                break;
        }
    }

    private void RightClickCameo(BuildOption option)
    {
        if (Mode == SidebarMode.Placement) CancelMode();
        Command? click = SidebarCommands.RightClick(_player, _hud, option);
        if (click is not { Kind: CommandKind.Hold }) _repeat.Stop(option.Category, option.TypeIndex);   // M13-15: a cancel ends the loop (a hold keeps it)
        if (click is Command issue) _source.Host.Issue(issue);   // S15: hold, then cancel
    }

    private void SetMode(SidebarMode mode)
    {
        CancelMode();
        Mode = mode;
    }

    private void ScrollGrid(int rows)
    {
        int total = TotalRows;
        int max = _tab == SidebarTab.Upgrades
            ? Math.Max(0, total - _layout.Rows)
            : TierGrouping.MaxFirstRow(_rows, _layout.Grid.Height, _layout.CameoSize.Y, HeadingHeight(), _layout.Gap);
        _scrollRow = Math.Clamp(_scrollRow + rows, 0, max);
    }

    private void MoveCameraToMinimap(Camera camera, Point mouse)
    {
        MinimapMath m = MinimapMath.Fit(_layout.Minimap, _source.Map.Width, _source.Map.Height);
        Vector2 target = m.CameraTopLeftFor(mouse, _viewSizeWorld);
        camera.PanScreen((target - camera.WorldFromScreen(Point.Zero)) * camera.Zoom);
    }

    /// <summary>The cameos the current tab offers (for tests).</summary>
    public IReadOnlyList<BuildOption> VisibleOptions => _visible;

    /// <summary>S18 GAMEUI-05: the order controller a minimap right-click goes through, so an armed attack-move is honoured. Null = plain Move.</summary>
    public Rts.Game.Controls.OrderController? Orders { get; set; }

    private void OrderSelectionTo(CellCoord cell)
    {
        if (Orders is not null)
        {
            Orders.MinimapOrder(cell);
            return;
        }

        foreach (UnitKey unit in _selection.Units.ToList()) _source.Order(CommandKind.Move, unit, cell);
    }

    // ---- data -----------------------------------------------------------------------------------

    private int ItemCount => _tab == SidebarTab.Upgrades ? _upgrades.Count : _visible.Count;

    private static bool HasAircraft(PlayerHud hud)
    {
        foreach (BuildOption o in hud.Options)
            if (o.Category == ProductionCategory.Aircraft) return true;
        return false;
    }

    // Grid rows: upgrades are a flat grid; every other tab is tier-grouped rows (headings take a whole row).
    private int TotalRows => _tab == SidebarTab.Upgrades
        ? (_upgrades.Count + _layout.Columns - 1) / Math.Max(1, _layout.Columns)
        : _rows.Count;

    private UpgradeEntry? UpgradeAtSlot(int slot)
    {
        int index = _scrollRow * _layout.Columns + slot;
        return index >= 0 && index < _upgrades.Count ? _upgrades[index] : null;
    }

    private List<string> UpgradeTooltip(UpgradeEntry e)
    {
        var lines = new List<string> { CameoNames.Display(e.Id), $"Cost {e.Cost}" };
        if (TodayText.Upgrade(e.Id) is { } today) lines.AddRange(today);   // S19: only what it really does
        else if ((uint)e.Index < (uint)_source.Rules.Upgrades.Count)
            lines.AddRange(UpgradeEffectText.Lines(_source.Rules, _source.Rules.Upgrades[e.Index]));   // M4-09: what it really does
        lines.Add(e.State switch
        {
            UpgradeState.Owned => "Researched",
            UpgradeState.Researching => UpgradeList.IsHeld(_hud, e.Index) ? "On hold   Left: resume   Right: cancel" : "Researching   Right: hold / cancel",
            _ => "Left click: research",
        });
        return lines;
    }

    private void BuildVisibleList()
    {
        _visible.Clear();
        _upgrades = _tab == SidebarTab.Upgrades ? UpgradeList.Entries(_hud, _source.Rules.Upgrades) : Array.Empty<UpgradeEntry>();
        ProductionCategory category = SidebarTabs.CategoryOf(_tab);
        foreach (BuildOption o in _tab == SidebarTab.Upgrades ? Array.Empty<BuildOption>() : _hud.Options)
        {
            if (o.Category != category || IsHidden(o)) continue;
            _visible.Add(o);
        }

        // S18 UXG-01: an item the lane still holds stays on the sidebar even when its prerequisite is gone, so it can be placed or cancelled.
        if (_tab != SidebarTab.Upgrades)
            foreach (BuildOption o in SidebarQueueOptions.Missing(_hud, _source.Rules, category, _visible).ToList())
                if (!IsHidden(o)) _visible.Add(o);

        int tier = _source.Sim.TierOf(_player);
        _rows = _tab == SidebarTab.Upgrades
            ? Array.Empty<TierRow>()
            : TierGrouping.Rows(TierGrouping.Entries(_source.Rules, _hud.Faction, tier, category, _visible), _layout.Columns);

        ScrollGrid(0);
    }

    // The starting Construction Yard has no prerequisites and no cost; it is not something to build (see SkirmishStart).
    private bool IsHidden(BuildOption o) =>
        o.Category == ProductionCategory.Structure && IdOf(o) == SkirmishStart.StartBuildingId;

    private int HeadingHeight() => BitmapFont.LineHeight(_ui, FontWeight.Bold) + Math.Max(6, (int)MathF.Round(_ui * 6));

    private IReadOnlyList<TierGrouping.PlacedRow> PlacedRows() =>
        TierGrouping.Place(_rows, _scrollRow, _layout.Grid.Height, _layout.CameoSize.Y, HeadingHeight(), _layout.Gap);

    // The rectangle of a cameo of a placed row (columns left to right).
    private Rectangle TierCell(SidebarLayout l, TierGrouping.PlacedRow p, int col) =>
        new(l.Grid.X + col * (l.CameoSize.X + l.Gap), l.Grid.Y + p.Y, l.CameoSize.X, p.Height);

    /// <summary>The screen rectangle of cameo <paramref name="col"/> in grid row <paramref name="row"/> (heading rows count), or empty when not visible.</summary>
    public Rectangle TierCellRect(int row, int col)
    {
        foreach (TierGrouping.PlacedRow p in PlacedRows())
            if (p.Row == row) return TierCell(_layout, p, col);
        return Rectangle.Empty;
    }

    private TierEntry? TierEntryAt(Point at)
    {
        SidebarLayout l = _layout;
        foreach (TierGrouping.PlacedRow p in PlacedRows())
        {
            TierRow row = _rows[p.Row];
            if (row.Heading) continue;
            for (int c = 0; c < row.Cells.Count; c++)
                if (TierCell(l, p, c).Contains(at)) return row.Cells[c];
        }

        return null;
    }

    /// <summary>QOL-19: the rules id of the cameo under the mouse this frame (its Archive entry id), or null when none is hovered.</summary>
    public string? HoveredArchiveId { get; private set; }

    private string IdOf(BuildOption o)
    {
        SimRules rules = _source.Rules;
        return o.Category switch
        {
            ProductionCategory.Infantry => rules.Infantry[o.TypeIndex].Id,
            ProductionCategory.Vehicle or ProductionCategory.Aircraft => rules.Vehicles[o.TypeIndex].Id,
            _ => rules.Buildings[o.TypeIndex].Id,
        };
    }

    private int ReadyOf(int buildingType)
    {
        if (buildingType < 0 || buildingType >= _source.Rules.Buildings.Count) return -1;
        return SidebarCommands.ReadyType(_hud, _source.Rules.Buildings[buildingType].Category);
    }

    private QueueView? QueueOf(ProductionCategory category)
    {
        foreach (QueueView q in _hud.Queues)
            if (q.Category == category) return q;
        return null;
    }

    private BuildingView? OwnBuildingAt(SimSnapshot snapshot, CellCoord cell)
    {
        foreach (BuildingView b in snapshot.Buildings)
        {
            if (b.Ghost || b.Player != _player) continue;
            if (cell.X >= b.Cell.X && cell.X < b.Cell.X + b.FootprintW && cell.Y >= b.Cell.Y && cell.Y < b.Cell.Y + b.FootprintH) return b;
        }

        return null;
    }

    // SUP-4: the display name of this player's faction supply building, for the cap tooltip.
    private string? SupplyBuildingName() => SupplyBuildingLookup.NameOf(_source.Rules, _hud.Faction);

    // M7-14: a ship in the vehicle lane that no own factory can launch from (the sim queues it and it waits; see ShipyardReach).
    private bool ShipWithoutShipyard(BuildOption o)
    {
        if (o.Category != ProductionCategory.Vehicle) return false;
        Rts.Sim.View.PlayerView pv = _source.Sim.ViewFor(_player);
        var own = new List<Rts.Sim.View.ViewActor>();
        pv.CopyOwn(own);
        return ShipyardReach.NeedsShipyard(_source.Rules, o.TypeIndex, own, c => pv.IsPassable(c, Locomotion.Naval));
    }

    private List<string> TooltipFor(BuildOption o)
    {
        List<string> lines = CameoTooltip.Head(_source.Rules, o.Category, o.TypeIndex, o.Cost, Blurbs);
        bool ready = SidebarCommands.LeftClick(_hud, o) == CameoClick.EnterPlacement;
        if (RepeatProduction.CanLoop(o.Category))
            lines.Add(UiText.Format(_repeat.IsOn(o.Category, o.TypeIndex) ? UiText.RepeatOnHint : UiText.RepeatHint, "key", "Alt"));   // M13-15
        lines.Add(KeyNames.Of(GameKeys.Active.Get(GameAction.CameoArchive)) + ": open its Archive entry");   // QOL-19
        if (ready) lines.Add("Ready: click to place");
        else if (o.Blocked != QueueBlockReason.None) lines.Add(BlockReasonText.Of(o.Blocked, SupplyBuildingName()));
        else if (ShipWithoutShipyard(o)) lines.Add(BlockReasonText.NeedsShipyardOnWater);   // M7-14: the ship would wait at the dock
        else lines.Add(CameoTooltip.ClickHint(o.Category));
        return lines;
    }

    // ---- drawing --------------------------------------------------------------------------------

    private void DrawCredits(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        if (_skin is null || !_skin.TrySlice(batch, "panel", l.Credits))
        {
            Shapes.Fill(batch, pixel, l.Credits, ButtonFill);
            Shapes.Outline(batch, pixel, l.Credits, Border);
        }

        string text = "$ " + _shownCredits;
        int w = BitmapFont.Measure(text, _ui, FontWeight.Bold), h = BitmapFont.LineHeight(_ui, FontWeight.Bold);
        Text(batch, pixel, text, new Vector2(l.Credits.Right - w - 4 * _ui, l.Credits.Y + (l.Credits.Height - h) / 2f), Gold, _ui, FontWeight.Bold);
    }

    private void DrawSupply(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        Rectangle r = l.SupplyRow;
        if (r.Height <= 0) return;
        Shapes.Fill(batch, pixel, r, ButtonFill);
        Shapes.Outline(batch, pixel, r, Border);
        string text = UiText.Get(UiText.SupplyLabel) + " " + SupplyReadout.Text(_hud.Supply);
        Color colour = SupplyReadout.ToneOf(_hud.Supply.Used, _hud.Supply.Cap) switch
        {
            SupplyTone.Red => BadRed,
            SupplyTone.Amber => AmberText,
            _ => TextColour,
        };
        int w = BitmapFont.Measure(text, _ui, FontWeight.Regular), h = BitmapFont.LineHeight(_ui, FontWeight.Regular);
        Text(batch, pixel, text, new Vector2(r.Right - w - 4 * _ui, r.Y + (r.Height - h) / 2f), colour, _ui, FontWeight.Regular);
    }

    private void DrawShipment(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        Rectangle r = l.ShipmentRow;
        if (r.Height <= 0) return;
        Shapes.Fill(batch, pixel, r, ButtonFill);
        Shapes.Outline(batch, pixel, r, Border);
        string text = ShipmentReadout.Text(_shipmentEta, _shipmentPayload);
        Color colour = ShipmentReadout.Decayed(_shipmentDecay) ? AmberText : TextColour;
        int w = BitmapFont.Measure(text, _ui, FontWeight.Regular), h = BitmapFont.LineHeight(_ui, FontWeight.Regular);
        Text(batch, pixel, text, new Vector2(r.Right - w - 4 * _ui, r.Y + (r.Height - h) / 2f), colour, _ui, FontWeight.Regular);
    }

    // SUP-4: the lane head is paused because it does not fit under the cap (the sim pauses the lane without a Stalled flag).
    private bool SupplyWaits(ProductionCategory category, int typeIndex) =>
        SupplyReadout.HeadWaitsForSupply(_source.Rules.Supply.Enabled, _hud.Supply.Used, _hud.Supply.Cap,
            _source.Sim.SupplyOfType(category, typeIndex));

    private void DrawWaitingForSupply(SpriteBatch batch, Texture2D pixel, Rectangle r, float scale)
    {
        string text = UiText.Get(UiText.SupplyWaiting);
        List<string> lines = Rts.Game.Menu.TextWrap.Wrap(text, Math.Max(8, r.Width - 6), s => BitmapFont.Measure(s, scale, FontWeight.Regular));
        int lh = BitmapFont.LineHeight(scale, FontWeight.Regular);
        int y = r.Y + (r.Height - lines.Count * lh) / 2;
        foreach (string line in lines)
        {
            int w = BitmapFont.Measure(line, scale, FontWeight.Regular);
            Text(batch, pixel, line, new Vector2(r.X + (r.Width - w) / 2f, y), Gold, scale, FontWeight.Regular);
            y += lh;
        }
    }

    // H6: "POWER out / use", red while use exceeds output.
    private void DrawPowerReadout(SpriteBatch batch, Texture2D pixel, Rectangle row, bool low)
    {
        if (row.Height <= 2) return;
        float scale = _ui;
        string text = "POWER " + SidebarMetrics.PowerText(_hud.PowerOut, _hud.PowerUse);
        scale = SidebarMetrics.FitScale(sc => BitmapFont.Measure(text, sc, FontWeight.Regular), row.Width - 2, scale);
        int h = BitmapFont.LineHeight(scale, FontWeight.Regular);
        Text(batch, pixel, text, new Vector2(row.X + 1, row.Y + (row.Height - h) / 2f), low ? BadRed : TextColour, scale, FontWeight.Regular);
    }

    private void DrawPowerBar(SpriteBatch batch, Texture2D pixel, SidebarLayout l, int tick)
    {
        Rectangle r = l.PowerBar;
        if (r.Height <= 2) return;
        Shapes.Fill(batch, pixel, r, new Color(0x0C, 0x0E, 0x0A));
        (int fill, int use, bool low) = SidebarMetrics.PowerBar(_hud.PowerOut, _hud.PowerUse, r.Height - 2);
        Color c = low ? BadRed : GoodGreen;
        DrawPowerReadout(batch, pixel, l.PowerRow, low);   // H6
        if (!SidebarMetrics.PowerBarLit(low, tick)) c = new Color(0x3A, 0x10, 0x0E);   // H6: the bar blinks while low
        if (fill > 0) Shapes.Fill(batch, pixel, new Rectangle(r.X + 1, r.Bottom - 1 - fill, r.Width - 2, fill), c);
        int markY = r.Bottom - 1 - use;
        Shapes.Fill(batch, pixel, new Rectangle(r.X, Math.Clamp(markY, r.Y, r.Bottom - 1), r.Width, 2), Color.White);
        Shapes.Outline(batch, pixel, r, Border);
    }

    private void DrawButton(SpriteBatch batch, Texture2D pixel, Rectangle r, string label, bool active, float scale = -1f, bool isTab = false)
    {
        if (scale <= 0f) scale = _ui;
        bool hover = r.Contains(_mouse);
        bool down = hover && Microsoft.Xna.Framework.Input.Mouse.GetState().LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed;
        SkinButtonState state = down ? SkinButtonState.Pressed : hover ? SkinButtonState.Hover : SkinButtonState.Normal;
        if (_skin is null || !_skin.TryButton(batch, r, state, isTab, active))
        {
            Shapes.Fill(batch, pixel, r, active ? ActiveFill : hover ? ButtonHover : ButtonFill);
            Shapes.Outline(batch, pixel, r, active ? Gold : Border);
        }

        (string fitted, float fs) = FitLabel(label, r.Width - 4, scale);
        int w = BitmapFont.Measure(fitted, fs, FontWeight.Regular), h = BitmapFont.LineHeight(fs, FontWeight.Regular);
        Text(batch, pixel, fitted, new Vector2(r.X + (r.Width - w) / 2f, r.Y + (r.Height - h) / 2f), active ? Color.White : TextColour, fs, FontWeight.Regular);
    }

    private void DrawUpgradeGrid(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        float small = _ui;
        int lh = BitmapFont.LineHeight(small, FontWeight.Regular);
        for (int slot = 0; slot < l.VisibleSlots; slot++)
        {
            Rectangle r = l.Cameo(slot);
            if (UpgradeAtSlot(slot) is not UpgradeEntry e)
            {
                Shapes.Outline(batch, pixel, r, new Color(0x26, 0x2A, 0x22));
                continue;
            }

            Shapes.Fill(batch, pixel, r, TileFill);
            var inner = new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), Math.Max(1, r.Height - 4));
            if (_cameos is null || !_cameos.TryDraw(batch, e.Id, inner, _houseColour))
            {
                Shapes.Fill(batch, pixel, inner, new Color(0x32, 0x3A, 0x2E));
                Shapes.Outline(batch, pixel, inner, new Color(0x4A, 0x54, 0x44));
                CentredText(batch, pixel, PlaceholderArt.ShortName(e.Id), inner, TextColour, _ui, FontWeight.Bold);
            }

            (string name, float nameScale) = FitLabel(CameoNames.Display(e.Id), r.Width - 4, small);
            Shapes.Fill(batch, pixel, new Rectangle(r.X + 1, r.Bottom - lh - 2, r.Width - 2, lh + 1), new Color(0, 0, 0, 170));
            Text(batch, pixel, name, new Vector2(r.X + 3, r.Bottom - lh - 2 + (lh - BitmapFont.LineHeight(nameScale, FontWeight.Regular)) / 2f), e.State == UpgradeState.Owned ? DimText : TextColour, nameScale, FontWeight.Regular);

            switch (e.State)
            {
                case UpgradeState.Researching:
                    int done = r.Height * e.ProgressPermille / 1000;
                    Shapes.Fill(batch, pixel, new Rectangle(r.X, r.Y, r.Width, r.Height - done), new Color(0, 0, 0, 120));
                    Shapes.Fill(batch, pixel, new Rectangle(r.X, r.Bottom - 2, r.Width * e.ProgressPermille / 1000, 2), GoodGreen);
                    Shapes.Outline(batch, pixel, r, Gold);
                    if (UpgradeList.IsHeld(_hud, e.Index)) StateStrip(batch, pixel, r, "ON HOLD", Gold, small);   // S15
                    break;
                case UpgradeState.Owned:
                    Shapes.Fill(batch, pixel, r, Veil);
                    CentredText(batch, pixel, "OWNED", r, GoodGreen, small, FontWeight.Bold);
                    Shapes.Outline(batch, pixel, r, Border);
                    break;
                default:
                    Shapes.Outline(batch, pixel, r, r.Contains(_mouse) ? Gold : Border);
                    break;
            }
        }
    }

    private void DrawGrid(SpriteBatch batch, Texture2D pixel, SidebarLayout l)
    {
        if (_tab == SidebarTab.Upgrades)
        {
            DrawUpgradeGrid(batch, pixel, l);
            return;
        }

        QueueView? queue = QueueOf(SidebarTabs.CategoryOf(_tab));
        float small = _ui;
        int cameoRow = -1;   // M13-15: counts the cameo rows on screen for the hotkey hints
        foreach (TierGrouping.PlacedRow placed in PlacedRows())
        {
            TierRow heading = _rows[placed.Row];
            if (!heading.Heading) cameoRow++;
            if (heading.Heading)
            {
                var span = new Rectangle(l.Grid.X, l.Grid.Y + placed.Y, l.Grid.Width, placed.Height);
                Shapes.Fill(batch, pixel, new Rectangle(span.X, span.Bottom - Math.Max(2, (int)MathF.Round(_ui * 2)), span.Width, Math.Max(2, (int)MathF.Round(_ui * 2))), heading.Locked ? Border : Gold);
                (string text, float hs) = FitLabel(TierGrouping.HeadingText(heading), span.Width - 4, _ui, FontWeight.Bold);
                int th = BitmapFont.LineHeight(hs, FontWeight.Bold);
                Text(batch, pixel, text, new Vector2(span.X + 2, span.Bottom - th - Math.Max(4, (int)MathF.Round(_ui * 4))), heading.Locked ? DimText : Gold, hs, FontWeight.Bold);
                continue;
            }

            for (int col = 0; col < l.Columns; col++)
            {
            Rectangle r = TierCell(l, placed, col);
            if (col >= heading.Cells.Count)
            {
                Shapes.Outline(batch, pixel, r, new Color(0x26, 0x2A, 0x22));
                continue;
            }

            TierEntry tierEntry = heading.Cells[col];
            BuildOption o = tierEntry.Option;
            string id = IdOf(o);
            bool ready = SidebarCommands.LeftClick(_hud, o) == CameoClick.EnterPlacement;
            bool blocked = (o.Blocked != QueueBlockReason.None && !ready) || tierEntry.Locked;
            Shapes.Fill(batch, pixel, r, TileFill);
            var inner = new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), Math.Max(1, r.Height - 4));
            if (_cameos is null || !_cameos.TryDraw(batch, id, inner, _houseColour))
            {
                Shapes.Fill(batch, pixel, inner, new Color(0x32, 0x3A, 0x2E));
                Shapes.Outline(batch, pixel, inner, new Color(0x4A, 0x54, 0x44));
                if (!tierEntry.Locked) CentredText(batch, pixel, PlaceholderArt.ShortName(id), inner, TextColour, _ui, FontWeight.Bold);   // P6: a locked cameo shows LOCKED once, not a ghost under it
            }

            // Name strip along the bottom.
            (string name, float nameScale) = FitLabel(CameoNames.Display(id), r.Width - 4, small);
            int lh = BitmapFont.LineHeight(small, FontWeight.Regular);
            Shapes.Fill(batch, pixel, new Rectangle(r.X + 1, r.Bottom - lh - 2, r.Width - 2, lh + 1), new Color(0, 0, 0, 170));
            Text(batch, pixel, name, new Vector2(r.X + 3, r.Bottom - lh - 2 + (lh - BitmapFont.LineHeight(nameScale, FontWeight.Regular)) / 2f), blocked ? DimText : TextColour, nameScale, FontWeight.Regular);

            // Progress of the front item of this type: the unfinished part is veiled from the top.
            int count = 0;
            bool held = false;
            if (queue is QueueView q)
            {
                for (int i = 0; i < q.Items.Count; i++)
                {
                    if (q.Items[i].TypeIndex != o.TypeIndex) continue;
                    count++;
                    if (i != 0) continue;
                    int done = r.Height * q.Items[0].ProgressPermille / 1000;
                    Shapes.Fill(batch, pixel, new Rectangle(r.X, r.Y, r.Width, r.Height - done), new Color(0, 0, 0, 120));
                    bool waitingForSupply = SupplyWaits(q.Category, q.Items[0].TypeIndex);   // SUP-4
                    Shapes.Fill(batch, pixel, new Rectangle(r.X, r.Bottom - Math.Max(2, (int)MathF.Round(_ui * 2)), r.Width * q.Items[0].ProgressPermille / 1000, Math.Max(2, (int)MathF.Round(_ui * 2))), q.Items[0].Stalled || waitingForSupply ? Gold : GoodGreen);
                    if (q.Items[0].Held) held = true;   // S15: the ON HOLD band is drawn with the other state bands below
                    else if (waitingForSupply) DrawWaitingForSupply(batch, pixel, r, small);
                    else if (q.Items[0].Stalled)
                        CentredText(batch, pixel, "WAIT", new Rectangle(r.X, r.Y, r.Width, Math.Max(1, r.Height - lh - 2)), Gold, small);
                    if (ShowTimeLeft && !q.Items[0].Held && !waitingForSupply && !q.Items[0].Stalled)   // S58 U-13: the time left, bottom left above the name strip
                    {
                        string left = TimeLeft.Text(TimeLeft.Seconds(q.Items[0].ProgressPermille, TimeLeft.TotalTicks(_source.Rules, o.Category, o.TypeIndex, o.Cost)));
                        int tw = BitmapFont.Measure(left, small, FontWeight.Bold) + 6;
                        var tr = new Rectangle(r.X + 1, r.Bottom - lh * 2 - 5, tw, lh + 2);
                        Shapes.Fill(batch, pixel, tr, new Color(0, 0, 0, 200));
                        Text(batch, pixel, left, new Vector2(tr.X + 3, tr.Y + 1), GoodGreen, small, FontWeight.Bold);
                    }
                }
            }

            if (blocked && count == 0) Shapes.Fill(batch, pixel, r, Veil);
            var above = new Rectangle(r.X, r.Y, r.Width, Math.Max(1, r.Height - lh - 2));   // the state words sit above the name strip, never over it
            if (held) StateStrip(batch, pixel, r, "ON HOLD", Gold, small);   // S15: C&C-style production hold
            if (tierEntry.Locked) StateStrip(batch, pixel, r, "LOCKED", DimText, small);   // P6; M11-10h: a top band, the art stays visible
            if (ready)
            {
                Shapes.Outline(batch, pixel, r, GoodGreen, 2);
                StateStrip(batch, pixel, r, "READY", GoodGreen, _ui);   // P6: sized to the cameo
            }
            else Shapes.Outline(batch, pixel, r, r.Contains(_mouse) ? Gold : Border);

            if (CameoHotkeys.IndexOf(cameoRow, col) is int hotkey and >= 0 && !tierEntry.Locked)   // M13-15: the key in the top left corner
            {
                string hint = CameoHotkeys.KeyName(hotkey).Replace("Num ", "", StringComparison.Ordinal);
                int hw = BitmapFont.Measure(hint, small, FontWeight.Regular) + 4;
                Shapes.Fill(batch, pixel, new Rectangle(r.X + 1, r.Y + 1, hw, lh + 2), new Color(0, 0, 0, 150));
                Text(batch, pixel, hint, new Vector2(r.X + 3, r.Y + 2), DimText, small, FontWeight.Regular);
            }

            if (_repeat.IsOn(o.Category, o.TypeIndex))   // M13-15: the loop marker, bottom right above the name strip
            {
                string loop = UiText.Get(UiText.RepeatMarker);
                int lw = BitmapFont.Measure(loop, small, FontWeight.Bold) + 6;
                var lr = new Rectangle(r.Right - lw - 1, r.Bottom - lh * 2 - 5, lw, lh + 2);
                Shapes.Fill(batch, pixel, lr, new Color(0, 0, 0, 200));
                Text(batch, pixel, loop, new Vector2(lr.X + 3, lr.Y + 1), GoodGreen, small, FontWeight.Bold);
            }

            if (count > 0)
            {
                string badge = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                int bw = BitmapFont.Measure(badge, small, FontWeight.Bold) + 6;
                var br = new Rectangle(r.Right - bw - 1, r.Y + 1, bw, lh + 2);
                Shapes.Fill(batch, pixel, br, new Color(0, 0, 0, 200));
                Text(batch, pixel, badge, new Vector2(br.X + 3, br.Y + 1), Gold, small, FontWeight.Bold);
            }
            }
        }
    }

    private void DrawTooltip(SpriteBatch batch, Texture2D pixel)
    {
        if (_tooltip is null || _tooltip.Count == 0)
        {
            _tipDelay.Visible(null, Environment.TickCount64, TooltipDelayMs);
            return;
        }

        if (!_tipDelay.Visible(_tooltip[0], Environment.TickCount64, TooltipDelayMs)) return;   // S57 QOL-06 (follow-up)
        float scale = _ui;
        int lh = BitmapFont.LineHeight(scale, FontWeight.Regular);
        int w = _tooltip.Max(line => BitmapFont.Measure(line, scale, FontWeight.Regular)) + 12;
        int h = lh * _tooltip.Count + 8;
        // Left of the whole sidebar (over the map edge), so it never covers the cameo grid; inside the window.
        int x = Math.Max(0, Math.Min(_mouse.X - w - 12, _layout.Panel.X - w - 4)), y = Math.Clamp(_mouse.Y - h / 2, 0, Math.Max(0, _layout.Panel.Height - h));
        var box = new Rectangle(x, y, w, h);
        Shapes.Fill(batch, pixel, box, new Color(0, 0, 0, 230));
        Shapes.Outline(batch, pixel, box, Border);
        for (int i = 0; i < _tooltip.Count; i++)
            Text(batch, pixel, _tooltip[i], new Vector2(box.X + 6, box.Y + 4 + i * lh), i == 0 ? Gold : TextColour, scale, FontWeight.Regular);
    }

    private static string Fit(string text, int maxWidth, float scale, FontWeight weight = FontWeight.Regular)
    {
        if (BitmapFont.Measure(text, scale, weight) <= maxWidth) return text;
        for (int n = text.Length - 1; n > 0; n--)
        {
            string cut = text[..n].TrimEnd() + "\u2026";   // last resort: cut with an ellipsis
            if (BitmapFont.Measure(cut, scale, weight) <= maxWidth) return cut;
        }

        return "";
    }

    // A label that must fit one line: the largest scale from `scale` down to 75 % of it that fits, then (when even that is too wide) cut
    // to fit. Nothing is ever drawn past maxWidth. Text size and UI scale both reach the label through `scale` and the font factor.
    private static (string Text, float Scale) FitLabel(string text, int maxWidth, float scale, FontWeight weight = FontWeight.Regular)
    {
        float s = scale, floor = scale * 0.6f;   // shrink to smaller atlas sizes first; Fit adds the ellipsis only after that
        
        while (s > floor && BitmapFont.Measure(text, s, weight) > maxWidth) s -= scale * 0.05f;
        s = Math.Max(s, floor);
        return (Fit(text, maxWidth, s, weight), s);
    }

    private static void Text(SpriteBatch batch, Texture2D pixel, string text, Vector2 at, Color colour, float scale, FontWeight weight) =>
        BitmapFont.Draw(batch, pixel, text, at, colour, scale, weight);

    // A bold state word on a dark band along the top of a cameo (the name strip is at the bottom), so the art between stays visible.
    private static void StateStrip(SpriteBatch batch, Texture2D pixel, Rectangle r, string text, Color colour, float scale)
    {
        int h = BitmapFont.LineHeight(scale, FontWeight.Bold) + 2;
        var band = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, Math.Min(h, Math.Max(1, r.Height / 3)));
        Shapes.Fill(batch, pixel, band, new Color(0, 0, 0, 190));
        FittedCentredText(batch, pixel, text, band, colour, scale);
    }

    // P6: bold label drawn once, scaled down until it fits the cameo with 2 px to spare each side.
    private static void FittedCentredText(SpriteBatch batch, Texture2D pixel, string text, Rectangle r, Color colour, float scale)
    {
        float fit = SidebarMetrics.FitScale(sc => BitmapFont.Measure(text, sc, FontWeight.Bold), r.Width - 4, scale);
        CentredText(batch, pixel, text, r, colour, fit, FontWeight.Bold);
    }

    private static void CentredText(SpriteBatch batch, Texture2D pixel, string text, Rectangle r, Color colour, float scale,
        FontWeight weight = FontWeight.Regular)
    {
        int w = BitmapFont.Measure(text, scale, weight), h = BitmapFont.LineHeight(scale, weight);
        BitmapFont.Draw(batch, pixel, text, new Vector2(r.X + (r.Width - w) / 2f, r.Y + (r.Height - h) / 2f), colour, scale, weight);
    }

    // ---- cursor ---------------------------------------------------------------------------------

    private void UpdateCursor()
    {
        MouseCursor wanted = Mode switch
        {
            SidebarMode.Sell => MouseCursor.Crosshair,
            SidebarMode.Repair => MouseCursor.Hand,
            _ => WantsSoftwareCursor ? HiddenCursor! : MouseCursor.Arrow,   // M11-10e
        };
        if (_cursor == wanted) return;
        _cursor = wanted;
        try
        {
            Mouse.SetCursor(wanted);
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException)
        {
            // No windowing backend (tests, headless): the label next to the cursor still shows the mode.
        }
    }

    private void ResetCursor()
    {
        if (_cursor is null || _cursor == MouseCursor.Arrow) return;   // (the hidden cursor is a different object, so it is reset too)
        try
        {
            Mouse.SetCursor(MouseCursor.Arrow);
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException)
        {
        }
    }
}
