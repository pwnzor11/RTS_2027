// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Data;
using Rts.Data.Stamps;
using Rts.Game.Input;
using Rts.Game.Menu;
using Rts.Game.Render;
using Rts.Game.Ui;
using Rts.Game.Ui.Fonts;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Game.Screens.Editor;

/// <summary>
/// The map editor (design 08 §5). Left: tools and options. Centre: the map (WASD / arrows / middle-drag to pan, wheel to zoom, left to
/// paint, right to erase). Right: the validation panel (click an issue to centre the camera on it). Top: New, Open, Save, Undo, Redo,
/// Validate, Play, Back. All editing logic is in <see cref="EditorSession"/>; this class only reads input and draws.
/// </summary>
public sealed class MapEditorScreen : IScreen
{
    private static readonly int[] Zooms = [3, 4, 6, 8, 12, 16, 24, 32];
    private static readonly Color Bg = new(0x0E, 0x10, 0x0C);
    private static readonly Color PanelFill = new(0x16, 0x18, 0x14);
    private static readonly Color Border = new(0x6A, 0x72, 0x60);
    private static readonly Color Text = new(0xE2, 0xE4, 0xD8);
    private static readonly Color Dim = new(0x8A, 0x90, 0x80);
    private static readonly Color BtnFill = new(0x2A, 0x2E, 0x26);
    private static readonly Color BtnHover = new(0x58, 0x6E, 0x50);
    private static readonly Color BtnActive = new(0x38, 0x4A, 0x38);
    private static readonly Color ErrorColour = new(0xF0, 0x70, 0x60);
    private static readonly Color WarnColour = new(0xE8, 0xC8, 0x60);

    private readonly GameServices _s;
    private readonly Action<string> _play;
    private readonly string _userDir;
    private readonly string _dataDir;
    private readonly IReadOnlyList<FeatureType> _featureTypes;
    private readonly Func<MapData, MapMeta?, TerrainTable?, IReadOnlyList<MapIssue>>? _validator;
    private EditorSession _session;
    private ValidationReport _report = ValidationReport.From(Array.Empty<MapIssue>());
    private bool _revalidate;   // a new blank map shows no errors until the first edit (S18 UX-LM-14); Open sets it
    private bool _saveToData;
    private int _zoom = 3;
    private Point _origin;
    private bool _framed;
    private Texture2D? _tex;
    private bool _texDirty = true;
    private TerrainPalette? _palette;
    private readonly EditorSprites _sprites = new();   // the game view's decals and props, drawn over the land colours (S31)
    private bool _stroking;
    private bool _erasingWithRight;
    private int _issueScroll;
    private int _selectedIssue = -1;
    private List<EditorButton> _buttons = new();
    private List<EditorLabel> _labels = new();
    private Point _mouse;
    private bool _confirmQuit;
    private bool _showDecor = true;   // H toggles the props and decals in the editor view, like the game's decor toggle

    /// <summary>Creates the editor on a blank 64 x 64 Rust Belt map.</summary>
    /// <param name="services">Shared services.</param>
    /// <param name="play">Runs with the saved map's path when the player picks "Play this map"; null shows a notice instead.</param>
    /// <param name="userDir">User maps folder (tests override); null = <see cref="MapFolders.UserDir"/>.</param>
    /// <param name="validator">Validator override (tests); null = <see cref="MapValidator.Validate"/>.</param>
    public MapEditorScreen(GameServices services, Action<string>? play = null, string? userDir = null,
        Func<MapData, MapMeta?, TerrainTable?, IReadOnlyList<MapIssue>>? validator = null)
    {
        _s = services;
        _userDir = userDir ?? MapFolders.UserDir;
        _dataDir = MapFolders.DataDir(services.RulesDir);
        _featureTypes = FeatureType.FromRules(services.RulesDir);
        _validator = validator;
        _play = play ?? DefaultPlay;
        _session = new EditorSession(NewMapScreen.Build(0, 64), _featureTypes);
    }

    /// <summary>The validation panel's current report (for tests).</summary>
    public ValidationReport Report => _report;

    /// <summary>The editing session (for tests).</summary>
    public EditorSession Session => _session;

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => true;

    /// <inheritdoc />
    public void Enter() { }

    /// <inheritdoc />
    public void Exit() { _tex?.Dispose(); _tex = null; _sprites.Dispose(); }

    // ---- update ------------------------------------------------------------------------------------------------

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        var scale = _s.UiScale;
        EditorLayout layout = EditorLayout.Compute(_s.Viewport.Width, _s.Viewport.Height, scale);
        _mouse = input.MousePosition;
        if (!_framed) { Frame(layout); _framed = true; }

        BuildWidgets(layout, scale);
        HandleKeys(input, layout, (float)t.ElapsedGameTime.TotalSeconds);
        HandleButtons(input, layout);
        HandleIssues(input, layout, scale);
        HandleMap(input, layout);

        if (_revalidate && !_stroking) { _report = ValidationReport.Run(_session.Document, null, _validator); _revalidate = false; }
        input.ConsumeKeyboard();
    }

    private void Frame(EditorLayout layout)
    {
        _zoom = 3;
        EditorDocument d = _session.Document;
        while (_zoom < Zooms.Length - 1 && Zooms[_zoom + 1] * d.Width <= layout.MapView.Width && Zooms[_zoom + 1] * d.Height <= layout.MapView.Height) _zoom++;
        _origin = EditorLayout.OriginToCentre(layout.MapView, d.Width / 2, d.Height / 2, Zooms[_zoom]);
    }

    private void HandleKeys(InputFrame input, EditorLayout layout, float dt)
    {
        bool ctrl = input.IsDown(Keys.LeftControl) || input.IsDown(Keys.RightControl);
        bool shift = input.IsDown(Keys.LeftShift) || input.IsDown(Keys.RightShift);
        if (ctrl && input.Pressed(Keys.Z)) { if (shift) Redo(); else Undo(); }
        else if (ctrl && input.Pressed(Keys.Y)) Redo();
        else if (ctrl && input.Pressed(Keys.S)) Save(false);
        else if (!ctrl)
        {
            Keys[] toolKeys = [Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9];
            for (int i = 0; i < toolKeys.Length; i++) if (input.Pressed(toolKeys[i])) _session.Tool = (EditorTool)i;
            if (input.Pressed(Keys.OemOpenBrackets)) _session.BrushSize = BrushShape.Sizes[Math.Max(0, Array.IndexOf(BrushShape.Sizes, _session.BrushSize) - 1)];
            if (input.Pressed(Keys.OemCloseBrackets)) _session.BrushSize = BrushShape.Sizes[Math.Min(BrushShape.Sizes.Length - 1, Array.IndexOf(BrushShape.Sizes, _session.BrushSize) + 1)];
            if (input.Pressed(Keys.F5)) _revalidate = true;
            if (input.Pressed(Keys.T)) _session.Tool = EditorTool.Stamp;
            if (_session.Tool == EditorTool.Stamp)
            {
                if (input.Pressed(Keys.R)) _session.StampRotation++;
                if (input.Pressed(Keys.M)) _session.StampMirror = !_session.StampMirror;
            }
            if (input.Pressed(Keys.H)) { _showDecor = !_showDecor; _texDirty = true; }
        }

        int pan = (int)(600 * dt);
        if (!ctrl)
        {
            if (input.IsDown(Keys.A) || input.IsDown(Keys.Left)) _origin.X += pan;
            if (input.IsDown(Keys.D) || input.IsDown(Keys.Right)) _origin.X -= pan;
            if (input.IsDown(Keys.W) || input.IsDown(Keys.Up)) _origin.Y += pan;
            if (input.IsDown(Keys.S) || input.IsDown(Keys.Down)) _origin.Y -= pan;
        }

        if (input.Pressed(Keys.Escape))
        {
            if (!_session.Dirty || _confirmQuit) _s.Screens.Pop();
            else { _confirmQuit = true; Say("Unsaved changes: press Esc again to leave"); }
        }
    }

    private void Say(string text) => _statusOverride = text;
    private string _statusOverride = "";

    private void HandleButtons(InputFrame input, EditorLayout layout)
    {
        if (!input.LeftPressed) return;
        foreach (EditorButton b in _buttons)
        {
            if (!b.Rect.Contains(_mouse)) continue;
            if (b.Enabled) { b.Click(); _confirmQuit = false; }
            input.ConsumeLeft();
            return;
        }
        if (layout.TopBar.Contains(_mouse) || layout.Tools.Contains(_mouse)) input.ConsumeLeft();
    }

    private void HandleIssues(InputFrame input, EditorLayout layout, UiUnit scale)
    {
        if (!layout.Issues.Contains(_mouse)) return;
        if (input.WheelDelta != 0) { _issueScroll = Math.Clamp(_issueScroll - Math.Sign(input.WheelDelta), 0, Math.Max(0, _report.Rows.Count - 1)); input.ConsumeWheel(); }
        if (input.LeftPressed)
        {
            foreach (var (row, rect, _) in IssueRows(layout, scale))
            {
                if (!rect.Contains(_mouse)) continue;
                _selectedIssue = row;
                if (_report.Rows[row].Cell is { } c) CentreOn(c.X, c.Y, layout);
                break;
            }
            input.ConsumeLeft();
        }
    }

    private void CentreOn(int x, int y, EditorLayout layout) => _origin = EditorLayout.OriginToCentre(layout.MapView, x, y, Zooms[_zoom]);

    private void HandleMap(InputFrame input, EditorLayout layout)
    {
        bool over = layout.MapView.Contains(_mouse);
        int cell = Zooms[_zoom];
        if (over && input.WheelDelta != 0)
        {
            var before = EditorLayout.CellAt(_mouse, _origin, cell);
            _zoom = Math.Clamp(_zoom + Math.Sign(input.WheelDelta), 0, Zooms.Length - 1);
            cell = Zooms[_zoom];
            _origin = new Point(_mouse.X - before.X * cell - cell / 2, _mouse.Y - before.Y * cell - cell / 2);
            input.ConsumeWheel();
        }
        if (over && input.MiddleDragging) { _origin += input.MouseDelta; input.ConsumeMiddle(); }

        var (cx, cy) = EditorLayout.CellAt(_mouse, _origin, cell);
        if (_stroking)
        {
            bool held = _erasingWithRight ? input.RightDown : input.LeftDown;
            if (held && over) _session.ApplyAt(cx, cy);
            if (!held)
            {
                _stroking = false;
                if (_erasingWithRight) _session.Tool = _toolBeforeErase;
                if (_session.EndStroke()) { _revalidate = true; _texDirty = true; }
                else _texDirty = true;
            }
            else _texDirty = true;
            return;
        }

        if (!over) return;
        if (input.LeftPressed) BeginStroke(false, cx, cy, input);
        else if (input.RightPressed) BeginStroke(true, cx, cy, input);
    }

    private EditorTool _toolBeforeErase;

    private void BeginStroke(bool erase, int cx, int cy, InputFrame input)
    {
        _erasingWithRight = erase;
        _toolBeforeErase = _session.Tool;
        if (erase) _session.Tool = EditorTool.Eraser;
        _stroking = true;
        _confirmQuit = false;
        _statusOverride = "";
        _session.BeginStroke();
        _session.ApplyAt(cx, cy);
        if (erase) input.ConsumeRight(); else input.ConsumeLeft();
    }

    // ---- widgets -----------------------------------------------------------------------------------------------

    private void BuildWidgets(EditorLayout layout, UiUnit scale)
    {
        var top = new FlowLayout(layout.TopBar, scale);
        top.Add("New", false, NewMap);
        top.Add("Open", false, OpenMap);
        top.Add("Save", false, () => Save(false));
        top.Add(_saveToData ? "to: data" : "to: user", false, () => _saveToData = !_saveToData);
        top.Add("Name", false, RenameMap);
        top.Add("Undo", false, Undo, _session.History.UndoCount > 0);
        top.Add("Redo", false, Redo, _session.History.RedoCount > 0);
        top.Add("Validate", false, () => _revalidate = true);
        top.Add("Play this map", false, () => Save(true));
        top.Add("Back", false, () => { if (!_session.Dirty || _confirmQuit) _s.Screens.Pop(); else { _confirmQuit = true; Say("Unsaved changes: click Back again to leave"); } });

        var tools = new FlowLayout(layout.Tools, scale);
        string[] toolNames = ["Land", "Height", "Resource", "Feature", "Start", "Eraser", "Fill", "Props", "Decal", "Stamp"];
        tools.Label("Tool (1-9, T = stamp)   H: show / hide props and decals");
        for (int i = 0; i < toolNames.Length; i++)
        {
            var tool = (EditorTool)i;
            tools.Add(toolNames[i], _session.Tool == tool, () => _session.Tool = tool);
        }
        tools.NewLine();
        switch (_session.Tool)
        {
            case EditorTool.Land:
            case EditorTool.Fill:
                tools.Label("Land type");
                foreach (LandType l in Enum.GetValues<LandType>()) { LandType lt = l; tools.Add(l.ToString(), _session.Land == lt, () => _session.Land = lt); }
                break;
            case EditorTool.Height:
                tools.Label("Height");
                for (int h = 0; h <= 3; h++) { int hv = h; tools.Add(h.ToString(), _session.HeightLevel == hv, () => _session.HeightLevel = hv); }
                break;
            case EditorTool.Resource:
                tools.Label("Resource");
                tools.Add("Ashfall", _session.Resource == OverlayKind.Ashfall, () => _session.Resource = OverlayKind.Ashfall);
                tools.Add("Pitchblende", _session.Resource == OverlayKind.Pitchblende, () => _session.Resource = OverlayKind.Pitchblende);
                tools.NewLine();
                tools.Add("-", false, () => _session.ResourceDensity--);
                tools.Add($"Density {_session.ResourceDensity}", false, () => { });
                tools.Add("+", false, () => _session.ResourceDensity++);
                break;
            case EditorTool.Feature:
                tools.Label("Feature");
                foreach (FeatureType f in _session.FeatureTypes) { FeatureType ft = f; tools.Add($"{f.Id[4..]} {f.Width}x{f.Height}", _session.Feature == ft, () => _session.Feature = ft); }
                break;
            case EditorTool.Props:
                tools.Label("Prop");
                foreach (OverlayKind k in PropKinds) { OverlayKind pk = k; tools.Add(pk.ToString(), _session.Prop == pk, () => _session.Prop = pk); }
                tools.NewLine();
                tools.Label("Size");
                string[] sizeNames = ["Small", "Medium", "Large"];
                for (int v = 0; v < sizeNames.Length; v++) { int pv = v; tools.Add(sizeNames[v], _session.PropVariant == pv, () => _session.PropVariant = pv); }
                break;
            case EditorTool.Decal:
                tools.Label("Decal (biome " + (string.IsNullOrEmpty(_session.Document.Biome) ? "rust_belt" : _session.Document.Biome) + ")");
                tools.Add("None (erase)", _session.DecalKind == 0, () => _session.DecalKind = 0);
                IReadOnlyList<DecalRule> decals = DecorFor(_session.Document).Decals;
                for (int d = 0; d < decals.Count && d < 255; d++) { byte id = (byte)(d + 1); tools.Add(decals[d].Name, _session.DecalKind == id, () => _session.DecalKind = id); }
                break;
            case EditorTool.Stamp:
                tools.Label("Stamp (R rotate, M mirror)");
                foreach (Stamp st in _session.StampsForBiome()) { Stamp sv = st; tools.Add(st.Name, _session.Stamp == sv, () => _session.Stamp = sv); }
                tools.NewLine();
                tools.Add($"Turn {_session.StampRotation * 90}", false, () => _session.StampRotation++);
                tools.Add("Mirror", _session.StampMirror, () => _session.StampMirror = !_session.StampMirror);
                tools.Add("All symmetric images", _session.StampSymmetric, () => _session.StampSymmetric = !_session.StampSymmetric,
                    _session.Document.Symmetry != MapSymmetry.None);
                break;
            case EditorTool.Start:
                tools.Label("Start slot");
                for (int n = 1; n <= EditorDocument.MaxStarts; n++) { int sv = n; tools.Add(n.ToString(), _session.StartSlot == sv, () => _session.StartSlot = sv); }
                break;
        }
        tools.NewLine();
        tools.Label("Brush ([ ])");
        foreach (int size in BrushShape.Sizes) { int sz = size; tools.Add(size.ToString(), _session.BrushSize == sz, () => _session.BrushSize = sz); }
        tools.NewLine();
        tools.Label("Symmetry");
        string[] symNames = SymmetryLabels;
        for (int i = 0; i < symNames.Length; i++)
        {
            var sym = (MapSymmetry)i;
            tools.Add(symNames[i], _session.Document.Symmetry == sym, () => { if (_session.SetSymmetry(sym)) _revalidate = true; else Say(_session.Status); },
                BrushShape.SymmetryFits(sym, _session.Document.Width, _session.Document.Height));
        }

        _buttons = top.Buttons.Concat(tools.Buttons).ToList();
        _labels = tools.Labels;
    }

    /// <summary>The symmetry button captions, in <see cref="MapSymmetry"/> order. S67 PT-102: short enough for the 62-pixel tool column at 1280x720.</summary>
    public static readonly string[] SymmetryLabels = ["None", "Rot2", "Rot4", "Mirror X", "Mirror Y", "Diagonal"];

    private static readonly OverlayKind[] PropKinds = [OverlayKind.Tree, OverlayKind.Wreck, OverlayKind.Block, OverlayKind.Pylon, OverlayKind.Snag];

    /// <summary>The current biome's decal table (empty when the theater file has no decor section).</summary>
    private DecorTable DecorFor(EditorDocument d)
    {
        if (_palette is null)
        {
            try { _palette = TerrainPalette.ForMap(d.ToMapData(), d.ToMeta()); }
            catch (Exception e) when (e is IOException or InvalidDataException or FormatException) { return DecorTable.Empty; }
        }
        return _palette.Decor;
    }

    // ---- actions -----------------------------------------------------------------------------------------------

    private void Undo() { if (_session.Undo()) { _revalidate = true; _texDirty = true; } }

    private void Redo() { if (_session.Redo()) { _revalidate = true; _texDirty = true; } }

    private void NewMap() => _s.Screens.Push(new NewMapScreen(_s, doc =>
    {
        _session = new EditorSession(doc, _featureTypes);
        _palette = null;
        _framed = false;
        _texDirty = true;
        _revalidate = false;
        _report = ValidationReport.From(Array.Empty<MapIssue>());
        _selectedIssue = -1;
        _currentPath = null;
        Say("New map " + doc.Name);
    }));

    /// <summary>The name a typed map name is stored under: the same safe form the map's file name takes (S67 PT-109).</summary>
    public static string StoredMapName(string typed) => MapFolders.FileStem(typed);

    private void RenameMap() => _s.Screens.Push(new TextPromptScreen(_s, "Map name", _session.Document.Name, typed =>
    {
        string name = StoredMapName(typed);
        _session.Document.Name = name;
        _session.MarkChanged();
        Say("Named " + name);
    }));

    private string? _currentPath;

    private void OpenMap()
    {
        IReadOnlyList<MapFileEntry> files = MapFolders.List(_userDir, _dataDir);
        var rows = files.Select(f => new ListRow($"{f.Name}  [{(f.IsUser ? "user" : "data")}]", f.Path, () => Open(f), () => MapPreviewCache.For(_s.RulesDir, new MapChoice(f.Path, null)))).ToList();
        _s.Screens.Push(new ListScreen(_s, "Open map", rows, "No maps found", $"{_userDir}  |  {_dataDir}"));
    }

    private void Open(MapFileEntry entry)
    {
        try
        {
            var (map, meta) = MapFile.LoadWithMeta(entry.Path);
            _s.Screens.Pop();
            _session = new EditorSession(EditorDocument.From(map, meta), _featureTypes);
            _currentPath = entry.Path;
            _palette = null;
            _saveToData = !entry.IsUser;
            _framed = false;
            _texDirty = true;
            _revalidate = true;
            _selectedIssue = -1;
            Say("Opened " + entry.Name);
        }
        catch (MapFileException e)
        {
            _s.Screens.Push(new NoticeScreen(_s, "Cannot open", e.Message));
        }
    }

    private void Save(bool thenPlay)
    {
        _report = ValidationReport.Run(_session.Document, null, _validator);
        _revalidate = false;
        if (!_report.CanSave) { Say($"Fix {_report.ErrorCount} error(s) before saving"); return; }
        string path = MapFolders.PathFor(_saveToData ? _dataDir : _userDir, _session.Document.Name);
        try
        {
            MapFile.Save(_session.Document.ToMapData(), _session.Document.ToMeta(), path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _s.Screens.Push(new NoticeScreen(_s, "Cannot save", e.Message));
            return;
        }
        _currentPath = path;
        _session.MarkSaved();
        Say("Saved " + path);
        if (thenPlay) _play(path);
    }

    private void DefaultPlay(string path) =>
        _s.Screens.Push(new NoticeScreen(_s, "Play this map", "Saved to " + path + "\nThe skirmish setup lists user maps once the new setup screen lands (M4-11); pick it there."));

    // ---- drawing -----------------------------------------------------------------------------------------------

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        var scale = _s.UiScale;
        EditorLayout layout = EditorLayout.Compute(_s.Viewport.Width, _s.Viewport.Height, scale);
        Texture2D px = _s.Pixel;
        Shapes.Fill(sb, px, new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height), Bg);
        DrawMap(sb, layout, scale);

        foreach (Rectangle r in new[] { layout.TopBar, layout.Tools, layout.Issues, layout.StatusBar })
        {
            Shapes.Fill(sb, px, r, PanelFill);
            Shapes.Outline(sb, px, r, Border);
        }
        foreach (EditorLabel l in _labels) BitmapFont.Draw(sb, px, l.Text, l.Position.ToVector2(), Dim, scale);
        foreach (EditorButton b in _buttons)
        {
            Color fill = !b.Enabled ? BtnFill : b.Active ? BtnActive : b.Rect.Contains(_mouse) ? BtnHover : BtnFill;
            Shapes.Fill(sb, px, b.Rect, fill);
            if (b.Active) Shapes.Outline(sb, px, b.Rect, Border);
            BitmapFont.Draw(sb, px, b.Text, new Vector2(b.Rect.X + scale * 3, b.Rect.Y + scale * 1), b.Enabled ? Text : Dim, scale);
        }
        DrawIssues(sb, layout, scale);

        EditorDocument d = _session.Document;
        string status = _statusOverride.Length > 0 ? _statusOverride : _session.Status;
        var (hx, hy) = EditorLayout.CellAt(_mouse, _origin, Zooms[_zoom]);
        string pos = d.Contains(hx, hy) ? $"({hx}, {hy}) {d.Land[d.IndexOf(hx, hy)]}" : "";
        string line = $"{d.Name}{(_session.Dirty ? "*" : "")}  {d.Width}x{d.Height}  {pos}  {status}";
        line = TextWrap.Ellipsize(line, layout.StatusBar.Width - scale * 4, t => BitmapFont.Measure(t, scale));   // never cut off by the window edge
        BitmapFont.Draw(sb, px, line, new Vector2(layout.StatusBar.X + scale * 2, layout.StatusBar.Y + scale * 1), Text, scale);
    }

    private void DrawIssues(SpriteBatch sb, EditorLayout layout, UiUnit scale)
    {
        Texture2D px = _s.Pixel;
        Rectangle r = layout.Issues;
        int lineH = BitmapFont.LineHeight(scale, FontWeight.Regular);
        // S73 PT-102: the header wraps like the rows under it instead of being cut with "...".
        IReadOnlyList<string> header = ValidationHeaderLines(_report.Summary, r.Width - scale * 4, scale);
        for (int k = 0; k < header.Count; k++)
            BitmapFont.Draw(sb, px, header[k], new Vector2(r.X + scale * 2, r.Y + scale * 2 + k * lineH), _report.ErrorCount > 0 ? ErrorColour : Text, scale);
        foreach (var (i, rect, lines) in IssueRows(layout, scale))
        {
            ValidationRow row = _report.Rows[i];
            if (i == _selectedIssue) Shapes.Fill(sb, px, rect, BtnActive);
            else if (rect.Contains(_mouse)) Shapes.Fill(sb, px, rect, BtnHover);
            Color colour = row.Severity == MapIssueSeverity.Error ? ErrorColour : WarnColour;
            // S67 PT-102: the message wraps onto as many lines as it needs instead of being cut with an ellipsis.
            for (int k = 0; k < lines.Count; k++)
                BitmapFont.Draw(sb, px, lines[k], new Vector2(r.X + scale * 2, rect.Y + scale + k * lineH), colour, scale);
        }
    }

    /// <summary>Most wrapped lines one validation message takes.</summary>
    private const int MaxIssueLines = 6;

    /// <summary>Most wrapped lines the validation header takes (S73 PT-102).</summary>
    public const int MaxHeaderLines = 2;

    /// <summary>
    /// S73 PT-102: the validation header ("Validation: ...") as the lines it is drawn on, wrapped to <paramref name="room"/>; at most
    /// <see cref="MaxHeaderLines"/>, the last one cut with "..." when the text is longer.
    /// </summary>
    public static IReadOnlyList<string> ValidationHeaderLines(string summary, int room, UiUnit scale)
    {
        IReadOnlyList<string> wrapped = TextWrap.Wrap("Validation: " + summary, room, t => BitmapFont.Measure(t, scale));
        if (wrapped.Count <= MaxHeaderLines) return wrapped;
        var rows = wrapped.Take(MaxHeaderLines - 1).ToList();
        rows.Add(TextWrap.Ellipsize(string.Join(" ", wrapped.Skip(MaxHeaderLines - 1)), room, t => BitmapFont.Measure(t, scale)));
        return rows;
    }

    /// <summary>S73 PT-102: the height of the header block with <paramref name="lineCount"/> lines; one line keeps the old height.</summary>
    private static int HeaderBlockHeight(int lineCount, UiUnit scale) =>
        Math.Max(EditorLayout.HeaderHeight(scale), 2 * scale + lineCount * BitmapFont.LineHeight(scale, FontWeight.Regular) + scale);

    /// <summary>
    /// The validation rows that fit under the header, from the scroll position. A row is as tall as its wrapped message;
    /// drawing and clicks both use this so they agree.
    /// </summary>
    private List<(int Index, Rectangle Rect, IReadOnlyList<string> Lines)> IssueRows(EditorLayout layout, UiUnit scale)
    {
        var result = new List<(int Index, Rectangle Rect, IReadOnlyList<string> Lines)>();
        Rectangle r = layout.Issues;
        int room = r.Width - scale * 4;
        int rowH = EditorLayout.RowHeight(scale), lineH = BitmapFont.LineHeight(scale, FontWeight.Regular);
        int y = r.Y + HeaderBlockHeight(ValidationHeaderLines(_report.Summary, room, scale).Count, scale);
        for (int i = _issueScroll; i < _report.Rows.Count; i++)
        {
            IReadOnlyList<string> lines = TextWrap.Wrap(_report.Rows[i].Text, room, m => BitmapFont.Measure(m, scale)).Take(MaxIssueLines).ToList();
            int height = rowH + (lines.Count - 1) * lineH;
            if (y + height > r.Bottom) break;
            result.Add((i, new Rectangle(r.X + 1, y, r.Width - 2, height), lines));
            y += height;
        }
        return result;
    }


    private void DrawMap(SpriteBatch sb, EditorLayout layout, UiUnit scale)
    {
        EditorDocument d = _session.Document;
        int cell = Zooms[_zoom];
        Texture2D px = _s.Pixel;
        EnsureTexture(d);
        if (_tex is not null) sb.Draw(_tex, new Rectangle(_origin.X, _origin.Y, d.Width * cell, d.Height * cell), Color.White);
        _sprites.Draw(sb, _origin, cell, _showDecor, _showDecor);   // the same decals and sprites as the game view (S31)

        if (cell >= 12)
        {
            Color grid = new(0, 0, 0, 40);
            for (int x = 0; x <= d.Width; x++) Shapes.Fill(sb, px, new Rectangle(_origin.X + x * cell, _origin.Y, 1, d.Height * cell), grid);
            for (int y = 0; y <= d.Height; y++) Shapes.Fill(sb, px, new Rectangle(_origin.X, _origin.Y + y * cell, d.Width * cell, 1), grid);
        }

        Color axis = new(255, 255, 255, 90);
        Rectangle mapRect = new(_origin.X, _origin.Y, d.Width * cell, d.Height * cell);
        if (d.Symmetry is MapSymmetry.MirrorX or MapSymmetry.Rot4)
            Shapes.Fill(sb, px, new Rectangle(mapRect.Center.X, mapRect.Y, 1, mapRect.Height), axis);
        if (d.Symmetry is MapSymmetry.MirrorY or MapSymmetry.Rot4)
            Shapes.Fill(sb, px, new Rectangle(mapRect.X, mapRect.Center.Y, mapRect.Width, 1), axis);

        foreach (MapFeature f in d.Features)
        {
            FeatureType? ft = _session.FeatureTypes.FirstOrDefault(v => v.Id == f.Type);
            var fr = new Rectangle(_origin.X + f.Cell.X * cell, _origin.Y + f.Cell.Y * cell, (ft?.Width ?? 1) * cell, (ft?.Height ?? 1) * cell);
            Shapes.Fill(sb, px, fr, new Color(0x90, 0x70, 0x40, 170));
            Shapes.Outline(sb, px, fr, new Color(0xF0, 0xD0, 0x80));
        }
        for (int i = 0; i < d.Starts.Count; i++)
        {
            CellCoord c = d.Starts[i];
            var sr = new Rectangle(_origin.X + c.X * cell - cell, _origin.Y + c.Y * cell - cell, cell * 3, cell * 3);
            Shapes.Outline(sb, px, sr, new Color(0x60, 0xE0, 0x80), 2);
            BitmapFont.Draw(sb, px, (i + 1).ToString(), new Vector2(sr.X + cell, sr.Y + cell), Color.White, Math.Max(1, scale.Whole));
        }
        if (_selectedIssue >= 0 && _selectedIssue < _report.Rows.Count && _report.Rows[_selectedIssue].Cell is { } ic)
            Shapes.Outline(sb, px, new Rectangle(_origin.X + ic.X * cell - cell, _origin.Y + ic.Y * cell - cell, cell * 3, cell * 3), ErrorColour, 2);

        if (layout.MapView.Contains(_mouse))
        {
            var (hx, hy) = EditorLayout.CellAt(_mouse, _origin, cell);
            if (d.Contains(hx, hy))
            {
                Color hover = new(255, 255, 255, 70);
                if (_session.Tool is EditorTool.Feature)
                    Shapes.Outline(sb, px, new Rectangle(_origin.X + hx * cell, _origin.Y + hy * cell, _session.Feature.Width * cell, _session.Feature.Height * cell), Color.White, 2);
                else if (_session.Tool is EditorTool.Stamp)
                {
                    (int sw, int sh) = _session.StampFootprint;
                    var rect = new Rectangle(_origin.X + hx * cell, _origin.Y + hy * cell, sw * cell, sh * cell);
                    Shapes.Outline(sb, px, rect, Color.White, 2);
                    var sym = BrushShape.SymmetryFits(d.Symmetry, d.Width, d.Height) ? d.Symmetry : MapSymmetry.None;
                    if (_session.StampSymmetric && sym != MapSymmetry.None && sw > 0)
                    {
                        var a = MapSymmetries.Images(sym, d.Width, d.Height, hx, hy);
                        var b = MapSymmetries.Images(sym, d.Width, d.Height, hx + sw - 1, hy + sh - 1);
                        for (int k = 1; k < a.Length; k++)
                            Shapes.Outline(sb, px, new Rectangle(_origin.X + Math.Min(a[k].X, b[k].X) * cell, _origin.Y + Math.Min(a[k].Y, b[k].Y) * cell,
                                (Math.Abs(a[k].X - b[k].X) + 1) * cell, (Math.Abs(a[k].Y - b[k].Y) + 1) * cell), new Color(255, 255, 255, 140), 1);
                    }
                }
                else if (_session.Tool is EditorTool.Start)
                    Shapes.Outline(sb, px, new Rectangle(_origin.X + (hx - 1) * cell, _origin.Y + (hy - 1) * cell, cell * 3, cell * 3), Color.White, 2);
                else
                    foreach (var (bx, by) in BrushShape.Stroke(_session.Tool == EditorTool.Fill ? MapSymmetry.None : d.Symmetry, d.Width, d.Height, hx, hy, _session.Tool == EditorTool.Fill ? 1 : _session.BrushSize))
                        Shapes.Fill(sb, px, new Rectangle(_origin.X + bx * cell, _origin.Y + by * cell, cell, cell), hover);
            }
        }
    }

    private void EnsureTexture(EditorDocument d)
    {
        if (_tex is null || _tex.Width != d.Width || _tex.Height != d.Height)
        {
            _tex?.Dispose();
            _tex = new Texture2D(_s.Graphics, d.Width, d.Height);
            _palette = null;
            _texDirty = true;
        }
        if (!_texDirty) return;
        _texDirty = false;
        if (_palette is null)
        {
            try { _palette = TerrainPalette.ForMap(d.ToMapData(), d.ToMeta()); }
            catch (Exception e) when (e is IOException or InvalidDataException or FormatException) { _palette = null; }
        }
        try { _sprites.Rebuild(_s.Graphics, d.ToMapData()); }   // decals and props are planned from the map, like the game view (S31)
        catch (Exception e) when (e is IOException or InvalidDataException or FormatException) { _sprites.Dispose(); }
        var data = new Color[d.Width * d.Height];
        for (int i = 0; i < data.Length; i++)
        {
            Color c = LandColour(d.Land[i]);
            int lift = d.HeightLevel[i] * 14;
            c = new Color(Math.Min(255, c.R + lift), Math.Min(255, c.G + lift), Math.Min(255, c.B + lift));
            if (d.Overlay[i] == OverlayKind.Ashfall) c = Color.Lerp(c, new Color(0xE0, 0xC0, 0x40), 0.35f + d.Density[i] * 0.04f);
            else if (d.Overlay[i] == OverlayKind.Pitchblende) c = Color.Lerp(c, new Color(0x50, 0xB0, 0xE0), 0.35f + d.Density[i] * 0.04f);
            else if (d.Overlay[i] == OverlayKind.Wall) c = new Color(0x90, 0x90, 0x90);
            data[i] = c;
        }
        _tex.SetData(data);
    }

    private Color LandColour(LandType land)
    {
        if (_palette is { } p)
        {
            TerrainPalette.Rgb b = p.ShadesFor(land).Base;
            return new Color(b.R, b.G, b.B);
        }
        return land switch
        {
            LandType.Clear => new Color(0x7A, 0x6A, 0x50), LandType.Road => new Color(0x6A, 0x68, 0x64), LandType.Rough => new Color(0x5A, 0x50, 0x3C),
            LandType.Ash => new Color(0x8A, 0x86, 0x80), LandType.Water => new Color(0x28, 0x50, 0x78), LandType.Rock => new Color(0x44, 0x42, 0x40),
            LandType.Cliff => new Color(0x30, 0x2C, 0x28), LandType.Coast => new Color(0xB4, 0xA6, 0x78), _ => new Color(0x48, 0x78, 0x90),
        };
    }
}
